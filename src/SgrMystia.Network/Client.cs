using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

using Common.UI;

namespace SgrMystia.Network;

public sealed class Client : IDisposable
{
    private sealed class Session
    {
        internal Connection? Wire;
        internal readonly Channel<Frame> Incoming = Channel.CreateBounded<Frame>(Protocol.QueueCapacity);
        internal readonly TaskCompletionSource<int> Connected = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly Dictionary<long, TaskCompletionSource<Control>> Pending = [];
        internal readonly HashSet<string> Notices = [];
        internal NetworkError? End;
        internal bool EndNotified;
        internal long Latency;
        internal readonly ClientQueueActivity Queues = new();

        internal bool Send(Frame frame)
        {
            Queues.Record(frame.Kind, sending: true);
            return Wire!.Send(frame);
        }
    }
    private readonly object gate = new();
    private Session? session;
    private Snapshot state = new();
    private int uid;
    private long nextRequest;
    private int dispatching;
    public Versions Versions { get; }
    public TimeSpan OperationTimeout { get; set; } = TimeSpan.FromSeconds(5);
    public TimeSpan ConnectionTimeout { get; set; } = TimeSpan.FromSeconds(15);
    public int Uid { get { lock (gate) return uid; } }
    internal int PendingFrames { get { lock (gate) return session?.Incoming.Reader.Count ?? 0; } }
    public bool IsConnected { get { lock (gate) return uid != 0 && session?.End == null; } }
    /// <summary>到服务器的单程延迟估算（毫秒），尚未测得或断开时为 0。</summary>
    public long Latency { get { lock (gate) return session is { End: null } current ? current.Latency : 0; } }
    public Snapshot State { get { lock (gate) return state.Copy(); } }
    public event Action? StateChanged;
    public event Action? RosterChanged;
    /// <summary>已安装的本地或远端运动，回调参数不包含可变的资源表。</summary>
    public event Action<int, Motion>? MotionChanged;
    public event Action<ReceivedMessage>? MessageReceived;
    public event Action<NetworkError>? ChatRejected;
    public event Action<ServerNotice>? NoticeReceived;
    public event Action<NetworkError>? ConnectionEnded;
    public event Action<Exception>? CallbackError;
    public Client(Versions? versions = null) => Versions = versions ?? Versions.Current;

    public Task ConnectAsync(IPEndPoint endpoint, Player player, CancellationToken cancellationToken = default) => ConnectCore(endpoint, player, "", cancellationToken);

    internal async Task ConnectCore(IPEndPoint endpoint, Player player, string key, CancellationToken token)
    {
        Protocol.Validate(player, true);
        var hello = Protocol.Hello(Versions, player, key);
        var current = new Session();
        lock (gate)
        {
            if (session != null && !session.EndNotified) throw new InvalidOperationException("Dispatch previous connection end first");
            session = current; state = new(); uid = 0;
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(OperationTimeout);
        var tcp = new TcpClient(endpoint.AddressFamily);
        try
        {
            await tcp.ConnectAsync(endpoint.Address, endpoint.Port, deadline.Token).ConfigureAwait(false);
            lock (gate)
            {
                if (current.End != null) throw new NetworkException(current.End);
                current.Wire = new(tcp, ConnectionTimeout, frame =>
                {
                    if (frame.Kind == Kind.Ping)
                    {
                        current.Send(new(Kind.Ping, BitConverter.GetBytes(Stopwatch.GetTimestamp())));
                        return;
                    }
                    if (frame.Kind == Kind.Pong)
                    {
                        if (frame.Body.Length != sizeof(long)) throw new InvalidDataException("Invalid Pong timestamp");
                        long elapsed = Stopwatch.GetTimestamp() - BitConverter.ToInt64(frame.Body);
                        lock (gate) current.Latency = Math.Max(0, elapsed * 500 / Stopwatch.Frequency);
                        return;
                    }
                    current.Queues.Record(frame.Kind, sending: false);
                    if (!current.Incoming.Writer.TryWrite(frame))
                        current.Wire!.Close(new() { Code = NetworkErrorCode.ReceiveQueueFull, QueueActivity = current.Queues.Capture() });
                }, reason =>
                {
                    if (reason.Code == NetworkErrorCode.SendQueueFull)
                        reason = reason with { QueueActivity = current.Queues.Capture() };
                    lock (gate) current.End ??= reason;
                });
                current.Send(new(Kind.Hello, hello));
                current.Wire.Start();
            }
            await current.Connected.Task.WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch
        {
            tcp.Dispose();
            lock (gate) End(current, NetworkErrorCode.ConnectFailed);
            throw;
        }
    }

    public Task SetJoinableAsync(bool allowed, CancellationToken token = default) => Change(Command.Joinable, allowed ? 1 : 0, token);
    public Task SetRoomPlayerLimitAsync(int maxPlayers, CancellationToken token = default) => Change(Command.Limit, maxPlayers, token);
    public Task KickAsync(int uid, CancellationToken token = default) => Change(Command.Kick, uid, token);
    private async Task Change(Command command, int value, CancellationToken token)
    {
        Session current;
        Task<Control> response;
        lock (gate)
        {
            current = Require();
            var room = state.Room ?? throw new InvalidOperationException("No room");
            response = Request(current, new() { Command = command, Request = checked(++nextRequest), Value = value, Room = room.Id, Membership = MyMembership() });
        }
        try
        {
            var result = await response.WaitAsync(OperationTimeout, token).ConfigureAwait(false);
            if (result.Error.Code != NetworkErrorCode.None) throw new NetworkException(result.Error);
        }
        catch (Exception e) when (e is TimeoutException or OperationCanceledException)
        { lock (gate) End(current, NetworkErrorCode.ManagementUnconfirmed); throw; }
    }

    private Task<Control> Request(Session current, Control command)
    {
        var pending = new TaskCompletionSource<Control>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (current.End != null) { pending.SetException(new NetworkException(current.End)); return pending.Task; }
        if (current.Pending.Count >= Protocol.QueueCapacity)
        {
            var reason = new NetworkError { Code = NetworkErrorCode.TooManyRequests, QueueActivity = current.Queues.Capture() };
            End(current, reason);
            pending.SetException(new NetworkException(reason));
            return pending.Task;
        }
        current.Pending.Add(command.Request, pending);
        if (!current.Send(new(Kind.Command, Protocol.Pack(command)))) End(current, NetworkErrorCode.SendFailed);
        return pending.Task;
    }

    public void SendMotion(Motion motion)
    {
        Protocol.Validate(motion);
        lock (gate)
        {
            var current = Require();
            var scene = state.Players.First(p => p.Uid == uid).Scene;
            if (scene != Scene.DayScene && (scene != Scene.WorkScene || state.Room == null)) return;
            current.Send(new(scene == Scene.DayScene ? Kind.Motion : Kind.RoomMotion, Protocol.Pack(motion), Room: state.Room?.Id ?? 0, Membership: MyMembership()));
            state = state.WithMotion(uid, motion, out _);
            Invoke(() => MotionChanged?.Invoke(uid, motion));
        }
    }
    public void SetProfile(string name, Skin skin, Scene scene, GameStage stage, PlayerProgress progress = default)
    {
        var profile = new Player { Name = name, Skin = skin, Scene = scene, Stage = stage, Progress = progress };
        Protocol.Validate(profile, false);
        lock (gate)
        {
            Require().Send(new(Kind.Profile, PlayerProgress.Profile(profile)));
            UpdatePlayer(uid, p => p with { Name = name, Skin = skin, Scene = scene, Stage = stage, Progress = progress,
                Map = p.Scene == scene ? p.Map : MapLabel.Unknown,
                Motion = p.Scene == scene ? p.Motion : new(), HasMotion = p.Scene == scene && p.HasMotion });
            FilterMotion();
        }
    }

    public void Send(ushort type, byte[] body, Route route, int target = 0)
    {
        lock (gate)
            Require().Send(new(Kind.Data, body, Type: type, Route: route, Target: target,
                Room: state.Room?.Id ?? 0, Membership: MyMembership()));
    }

    public bool IsCurrent(MessageContext context)
    {
        lock (gate)
            return session?.End == null && uid != 0 && context != null && (context.Room == 0
                || (state.Room?.Id == context.Room && MyMembership() == context.RecipientMembership
                    && state.Room.Members.Any(p => p.Uid == context.Sender && p.Membership == context.SenderMembership)));
    }

    public int DispatchPending(int limit = 128)
    {
        if (Interlocked.Exchange(ref dispatching, 1) != 0) throw new InvalidOperationException("Dispatch is not reentrant");
        int count = 0;
        try
        {
            lock (gate)
            {
                var current = session;
                if (current == null) return 0;
                while (count < limit)
                {
                    current.Queues.Poll();
                    if (!current.Incoming.Reader.TryRead(out var frame)) break;
                    count++;
                    try { Apply(current, frame); }
                    catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or MemoryPack.MemoryPackSerializationException)
                    { End(current, NetworkErrorCode.InvalidServerMessage); break; }
                }
                if (current.End != null && !current.Incoming.Reader.TryPeek(out _) && !current.EndNotified)
                {
                    End(current, current.End);
                    current.EndNotified = true;
                    Invoke(() => ConnectionEnded?.Invoke(current.End));
                }
            }
        }
        finally { Volatile.Write(ref dispatching, 0); }
        return count;
    }

    private void Apply(Session current, Frame f)
    {
        switch (f.Kind)
        {
            case Kind.ServerNotice:
                var notice = Protocol.Read<ServerNotice>(f.Body);
                if (string.IsNullOrWhiteSpace(notice.NoticeId) || notice.NoticeId.Length > 128 ||
                    string.IsNullOrWhiteSpace(notice.TargetModVersion) || notice.TargetModVersion.Length > 64)
                    throw new InvalidDataException("Invalid server notice");
                if (Enum.IsDefined(typeof(ServerNoticeCode), notice.Code) && current.Notices.Add(notice.NoticeId))
                    Invoke(() => NoticeReceived?.Invoke(notice));
                break;
            case Kind.ChatRejected:
                var chatError = Protocol.ReadError(f.Body);
                Invoke(() => ChatRejected?.Invoke(chatError)); break;
            case Kind.Rejected:
                var error = Protocol.ReadError(f.Body);
                // 拒绝原因优先于随后到达的 TCP 关闭通知。
                current.End = error;
                current.Connected.TrySetException(new NetworkException(error)); End(current, error); break;
            case Kind.Welcome:
                uid = f.Sender;
                goto case Kind.Snapshot;
            case Kind.Snapshot:
                var local = f.Kind == Kind.Welcome ? null : state.Players.FirstOrDefault(p => p.Uid == uid);
                var previousPlayers = state.Players.ToDictionary(p => p.Uid);
                var snapshot = PlayerProgress.Roster(f.Body);
                var membership = snapshot.Room?.Members.FirstOrDefault(p => p.Uid == uid)?.Membership ?? 0;
                if (membership == 0) throw new InvalidDataException("Missing session membership");
                if (snapshot.Room is { } nextRoom)
                {
                    var previous = state.Room?.Id == nextRoom.Id && MyMembership() == membership
                        ? state.Room.Members.ToDictionary(p => p.Membership) : new Dictionary<long, Player>();
                    snapshot = snapshot with { Room = nextRoom with { Members = nextRoom.Members.Select(p =>
                        p.Resources != null ? p : p with
                        {
                            Resources = previous.TryGetValue(p.Membership, out var old) && old.Uid == p.Uid
                                ? old.Resources : throw new InvalidDataException("Missing initial room resources")
                        }).ToArray() } };
                }
                // 快照可省略当前不转发的运动；保留同一场景、同次入房中最近收到的位置。
                Player RetainMotion(Player player) => !player.HasMotion
                    && previousPlayers.TryGetValue(player.Uid, out var previousPlayer) && previousPlayer.HasMotion
                    && previousPlayer.Scene == player.Scene && previousPlayer.Map == player.Map
                    && previousPlayer.Membership == player.Membership
                        ? player with { Motion = previousPlayer.Motion, HasMotion = true } : player;
                snapshot = snapshot with
                {
                    Room = snapshot.Room is { } currentRoom
                        ? currentRoom with { Members = currentRoom.Members.Select(RetainMotion).ToArray() } : null
                };
                state = snapshot;
                // 自己的资料与运动不回送；旧快照只更新服务器拥有的成员关系。
                if (local != null) UpdatePlayer(uid, p => p with { Name = local.Name, Progress = local.Progress, Skin = local.Skin, Motion = local.Motion, HasMotion = local.HasMotion, Scene = local.Scene, Stage = local.Stage, Map = local.Map });
                FilterMotion();
                Invoke(() => RosterChanged?.Invoke());
                Invoke(() => StateChanged?.Invoke());
                if (f.Kind == Kind.Welcome) current.Connected.TrySetResult(uid);
                break;
            case Kind.Ack:
                var ack = Protocol.Read<Control>(f.Body);
                if (current.Pending.Remove(ack.Request, out var pending)) pending.TrySetResult(ack);
                break;
            case Kind.Motion:
            case Kind.RoomMotion:
                if (f.Kind == Kind.RoomMotion && (state.Room?.Id != f.Room || MyMembership() != f.RecipientMembership
                    || state.Room.Members.All(p => p.Uid != f.Sender || p.Membership != f.Membership))) return;
                var motion = Protocol.Read<Motion>(f.Body);
                state = state.WithMotion(f.Sender, motion, out var movingPlayer);
                if (movingPlayer != null) Invoke(() => MotionChanged?.Invoke(f.Sender, motion));
                Invoke(() => StateChanged?.Invoke()); break;
            case Kind.Profile:
                var profile = PlayerProgress.Profile(f.Body);
                UpdatePlayer(f.Sender, p => p with { Name = profile.Name, Progress = profile.Progress, Skin = profile.Skin, Scene = profile.Scene, Stage = profile.Stage, Map = profile.Map,
                    Motion = p.Scene == profile.Scene && p.Map == profile.Map ? p.Motion : new(),
                    HasMotion = p.Scene == profile.Scene && p.Map == profile.Map && p.HasMotion });
                Invoke(() => RosterChanged?.Invoke());
                Invoke(() => StateChanged?.Invoke()); break;
            case Kind.Data:
                if (f.Room != 0 && (state.Room?.Id != f.Room || MyMembership() != f.RecipientMembership)) return;
                Invoke(() => MessageReceived?.Invoke(new(f.Type, new(f.Sender, f.Room, f.Membership, f.RecipientMembership), f.Body))); break;
            default: throw new InvalidDataException();
        }
    }

    private void UpdatePlayer(int playerUid, Func<Player, Player> update)
    {
        state = state with
        {
            Room = state.Room is { } room ? room with { Members = room.Members.Select(p => p.Uid == playerUid ? update(p) : p).ToArray() } : null
        };
    }

    private void FilterMotion()
    {
        var room = state.Room;
        Player Filter(Player player) => player.Uid == uid || player.Scene == Scene.DayScene
            || (player.Scene == Scene.WorkScene && room?.Members.Any(p => p.Uid == player.Uid && p.Membership == player.Membership) == true)
            ? player : player with { Motion = new(), HasMotion = false };
        state = state with
        {
            Room = room is null ? null : room with { Members = room.Members.Select(Filter).ToArray() }
        };
    }
    private long MyMembership() => state.Room?.Members.FirstOrDefault(p => p.Uid == uid)?.Membership ?? 0;
    private Session Require() => session is { End: null } s && uid != 0 ? s : throw new InvalidOperationException("Not connected");
    private void Invoke(Action callback)
    { try { callback(); } catch (Exception e) { try { CallbackError?.Invoke(e); } catch { } } }
    private void End(Session current, NetworkError reason)
    {
        current.End ??= reason;
        current.Wire?.Close(reason);
        current.Connected.TrySetException(new NetworkException(current.End));
        foreach (var task in current.Pending.Values) task.TrySetException(new NetworkException(current.End));
        current.Pending.Clear();
        while (current.Incoming.Reader.TryRead(out _)) { }
        if (session == current) { uid = 0; state = new(); }
    }
    public void Disconnect() { lock (gate) { if (session != null) End(session, NetworkErrorCode.Disconnected); } }
    public void Dispose() => Disconnect();
}
