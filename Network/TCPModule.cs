using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MemoryPack;

namespace MetaMystia;

// ---------------- NetPacket ----------------
[MemoryPackable]
public partial class NetPacket
{
    public NetAction[] Actions { get; set; } = [];

    public byte[] ToBytesWithLength()
    {
        byte[] body = MemoryPackSerializer.Serialize(this);
        byte[] result = new byte[4 + body.Length];
        BitConverter.GetBytes(body.Length).CopyTo(result, 0);
        Buffer.BlockCopy(body, 0, result, 4, body.Length);
        return result;
    }

    public static NetPacket FromBytes(byte[] data)
    {
        return MemoryPackSerializer.Deserialize<NetPacket>(data)!;
    }

    public NetAction GetFirstAction()
    {
        if (Actions.Length > 0)
        {
            return Actions[0];
        }
        throw new Exception("No action in this packet!");
    }

    public NetPacket(NetAction[] Actions)
    {
        this.Actions = Actions;
    }

    public static NetPacket FromSingleAction(NetAction action) => new([action]);
    public void ChangeSender(long sender)
    {
        foreach (var action in Actions)
        {
            action.ChangeSender(sender);
        }
    }
}

// ---------------- PacketBuffer ----------------
public class PacketBuffer
{
    private System.IO.MemoryStream buffer = new System.IO.MemoryStream();

    public void Write(byte[] data, int offset, int count)
    {
        buffer.Position = buffer.Length;
        buffer.Write(data, offset, count);
        buffer.Position = 0;
    }

    public List<NetPacket> ExtractPackets()
    {
        List<NetPacket> packets = new List<NetPacket>();
        while (true)
        {
            if (buffer.Length - buffer.Position < 4) break;
            byte[] lenBytes = new byte[4];
            buffer.Read(lenBytes, 0, 4);
            int bodyLength = BitConverter.ToInt32(lenBytes, 0);
            if (buffer.Length - buffer.Position < bodyLength)
            {
                buffer.Position -= 4; // 回退
                break;
            }
            byte[] body = new byte[bodyLength];
            buffer.Read(body, 0, bodyLength);
            packets.Add(NetPacket.FromBytes(body));
        }

        // 剩余数据移到新的 MemoryStream
        if (buffer.Position < buffer.Length)
        {
            byte[] leftover = buffer.ToArray()[(int)buffer.Position..];
            buffer = new System.IO.MemoryStream();
            buffer.Write(leftover, 0, leftover.Length);
            buffer.Position = 0;
        }
        else
        {
            buffer = new System.IO.MemoryStream();
        }

        return packets;
    }
}

// ---------------- TCP Server ----------------
[AutoLog]
public sealed partial class TcpServer : IDisposable
{
    // =========================
    // ClientSession
    // =========================

    public sealed class ClientSession
    {
        public long ClientId { get; }
        public Guid ReconnectToken { get; }

        public TcpClient TcpClient { get; private set; }
        public bool IsConnected { get; private set; }
        public DateTime LastDisconnectedTime { get; private set; }

        public readonly object SendLock = new();

        public ClientSession(long clientId, TcpClient tcpClient)
        {
            ClientId = clientId;
            TcpClient = tcpClient;
            ReconnectToken = Guid.NewGuid();
            IsConnected = true;
        }

        public void AttachTcpClient(TcpClient tcpClient)
        {
            try { TcpClient?.Close(); } catch { }
            TcpClient = tcpClient;
            IsConnected = true;
        }

        public void MarkDisconnected()
        {
            IsConnected = false;
            LastDisconnectedTime = DateTime.UtcNow;
        }

        public IPEndPoint RemoteEndPoint =>
            TcpClient?.Client?.RemoteEndPoint as IPEndPoint;
    }

    // =========================
    // Fields
    // =========================

    private readonly TcpListener listener;
    private readonly Dictionary<long, ClientSession> clients = new();
    private readonly object lockObj = new();

    private volatile bool running;
    private Thread heartbeatThread;

    private long nextClientId = 1;

    private const int MaxClients = 3;
    private const int BufferLen = 4096;
    private const int HeartbeatIntervalMs = 3000;
    private const int ReconnectTimeoutSeconds = 30;
    private const int HelloAckTimeoutSeconds = 10;

    // =========================
    // Ctor / Lifecycle
    // =========================

    public TcpServer(int port)
    {
        listener = new TcpListener(IPAddress.Any, port);
    }

    public void Start()
    {
        lock (lockObj)
        {
            if (running)
                return;

            running = true;
        }

        listener.Start();
        Log.LogMessage("[S] Server started.");
        BeginAccept();
        EnsureHeartbeatStarted();
    }

    public void Stop()
    {
        lock (lockObj)
        {
            if (!running)
                return;

            running = false;
        }

        try { listener.Stop(); } catch { }

        CloseAllClients();

        heartbeatThread = null;
        Log.LogMessage("[S] Server stopped.");
    }

    public void Dispose() => Stop();

    // =========================
    // Status
    // =========================

    public bool HasAliveClient
    {
        get
        {
            lock (lockObj)
            {
                if (!running)
                    return false;

                return clients.Values.Any(s =>
                    s.IsConnected && IsTcpClientAlive_NoLock(s.TcpClient));
            }
        }
    }

    // =========================
    // Accept
    // =========================

    private void BeginAccept()
    {
        try
        {
            listener.BeginAcceptTcpClient(AcceptCallback, null);
        }
        catch { }
    }

    private void AcceptCallback(IAsyncResult ar)
    {
        TcpClient tcpClient;

        try
        {
            tcpClient = listener.EndAcceptTcpClient(ar);
        }
        catch
        {
            return;
        }

        ThreadPool.QueueUserWorkItem(_ =>
        {
            Log.Info($"Accept connection from {tcpClient?.Client?.RemoteEndPoint as IPEndPoint}");
            if (!HandleHelloHandshake(tcpClient))
            {
                Log.Warning($"HandleHelloHandshake fail from {tcpClient?.Client?.RemoteEndPoint as IPEndPoint}");

                try { tcpClient.Close(); } catch { }
            }
        });

        BeginAccept();
    }

    // =========================
    // Hello Handshake (支持拆包)
    // =========================

    private bool HandleHelloHandshake(TcpClient tcpClient)
    {
        var stream = tcpClient.GetStream();
        var buffer = new PacketBuffer();
        var recv = new byte[BufferLen];
        var start = DateTime.UtcNow;

        try
        {
            while ((DateTime.UtcNow - start).TotalSeconds < HelloAckTimeoutSeconds)
            {
                if (!stream.DataAvailable)
                {
                    Thread.Sleep(10);
                    continue;
                }
                int read = stream.Read(recv, 0, recv.Length);
                if (read <= 0)
                    return false;

                buffer.Write(recv, 0, read);
                foreach (var packet in buffer.ExtractPackets())
                {
                    foreach (var action in packet.Actions)
                    {
                        if (action is HelloAction hello)
                        {
                            return HandleHelloAction(tcpClient, hello);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[S] unexpected exception {ex.Message}, {ex.StackTrace}");
        }
        return false;
    }

    private bool HandleHelloAction(TcpClient tcpClient, HelloAction hello)
    {
        hello.OnReceived();

        return hello.IsReconnect
            ? HandleReconnectHello(tcpClient, hello)
            : HandleNewHello(tcpClient, hello);
    }

    private bool HandleNewHello(TcpClient tcpClient, HelloAction hello)
    {
        ClientSession session;

        lock (lockObj)
        {
            if (!running || clients.Count >= MaxClients)
            {
                SendHelloAck(tcpClient, false, 0, Guid.Empty, "Server full");
                return false;
            }

            session = new ClientSession(nextClientId++, tcpClient);
            clients.Add(session.ClientId, session);
        }

        if (!hello.SessionEstablished(out var peer))
            return false;

        SendHelloAck(tcpClient, true, session.ClientId, session.ReconnectToken, null, peer.CharacterType);
        peer.IPAddress = session.RemoteEndPoint.Address.ToString();

        MpManager.OnConnected(session.ClientId, peer);
        StartReceiveLoop(session);
        Log.LogMessage($"[S] Client connected. Id={session.ClientId}");
        return true;
    }

    private bool HandleReconnectHello(TcpClient tcpClient, HelloAction hello)
    {
        ClientSession session;

        lock (lockObj)
        {
            if (!clients.TryGetValue(hello.ClientId, out session))
            {
                SendHelloAck(tcpClient, false, 0, Guid.Empty, "Invalid ClientId");
                return false;
            }

            if (session.IsConnected)
            {
                SendHelloAck(tcpClient, false, 0, Guid.Empty, "Already connected");
                return false;
            }

            if (session.ReconnectToken != hello.ReconnectToken)
            {
                SendHelloAck(tcpClient, false, 0, Guid.Empty, "Invalid token");
                return false;
            }

            if ((DateTime.UtcNow - session.LastDisconnectedTime).TotalSeconds >
                ReconnectTimeoutSeconds)
            {
                SendHelloAck(tcpClient, false, 0, Guid.Empty, "Reconnect expired");
                return false;
            }

            session.AttachTcpClient(tcpClient);
        }

        if (!hello.SessionEstablished(out var peer))
            return false;

        SendHelloAck(tcpClient, true, session.ClientId, session.ReconnectToken, null, peer.CharacterType);
        peer.IPAddress = session.RemoteEndPoint.Address.ToString();

        MpManager.OnReconnected(session.ClientId, peer);
        StartReceiveLoop(session);
        Log.LogMessage($"[S] Client reconnected. Id={session.ClientId}");
        return true;
    }

    private void SendHelloAck(
        TcpClient client, bool success, long clientId, Guid token, string reason, PlayerCharacter.Type charaterType = PlayerCharacter.Type.Sakuya)
    {
        var ack = new HelloAckAction
        {
            Success = success,
            ClientId = clientId,
            ReconnectToken = token,
            RejectReason = reason,
            ClientCharacterType = charaterType
        };
        ack.LogActionSend();
        var data = NetPacket.FromSingleAction(ack).ToBytesWithLength();
        client.GetStream().Write(data, 0, data.Length);
    }

    // =========================
    // Receive Loop
    // =========================

    private void StartReceiveLoop(ClientSession session)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var buffer = new PacketBuffer();
            var recv = new byte[BufferLen];

            try
            {
                while (IsClientAlive(session))
                {
                    int read = session.TcpClient.GetStream().Read(recv, 0, recv.Length);
                    if (read == 0)
                        break;

                    buffer.Write(recv, 0, read);

                    foreach (var packet in buffer.ExtractPackets())
                    {
                        foreach (var action in packet.Actions)
                        {
                            MpManager.OnAction(session.ClientId, action);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (running)
                    Log.LogWarning($"[S] Receive error: {ex.Message}");
            }
            finally
            {
                HandleClientDisconnected(session);
            }
        });
    }

    // =========================
    // Heartbeat
    // =========================

    private void EnsureHeartbeatStarted()
    {
        lock (lockObj)
        {
            if (heartbeatThread != null)
                return;

            heartbeatThread = new Thread(() =>
            {
                while (running)
                {
                    List<ClientSession> snapshot;
                    var now = DateTime.UtcNow;

                    lock (lockObj)
                    {
                        snapshot = clients.Values.ToList();
                    }

                    foreach (var s in snapshot)
                    {
                        if (!s.IsConnected)
                        {
                            if ((now - s.LastDisconnectedTime).TotalSeconds >
                                ReconnectTimeoutSeconds)
                            {
                                RemoveExpiredSession(s.ClientId);
                            }
                            continue;
                        }

                        try { MpManager.SendPing(s.ClientId); } catch { }
                    }

                    Thread.Sleep(HeartbeatIntervalMs);
                }
            })
            { IsBackground = true };

            heartbeatThread.Start();
        }
    }

    // =========================
    // Send API
    // =========================

    public bool Send(long clientId, NetPacket packet)
    {
        if (clientId == MpManager.SERVER_ID) return false;
        ClientSession session;

        lock (lockObj)
        {
            if (!running || !clients.TryGetValue(clientId, out session))

            {
                Log.LogWarning($"[S] Send failed: not running or currentClient {clientId} is null");
                return false;
            }

            if (!session.IsConnected)
                return false;
        }

        try
        {
            lock (session.SendLock)
            {
                var data = packet.ToBytesWithLength();
                session.TcpClient.GetStream().Write(data, 0, data.Length);
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Message($"[S] Send fail, reason {ex.Message}");
            HandleClientDisconnected(session);
            return false;
        }
    }

    public void SendWhere(Func<ClientSession, bool> predicate, NetPacket packet)
    {
        List<ClientSession> targets;

        lock (lockObj)
        {
            targets = [.. clients.Values
                .Where(predicate)
                .Where(s => s.IsConnected)];
        }

        foreach (var session in targets)
        {
            var action = packet.GetFirstAction();
            if (action is not (SyncAction or NightSyncAction))
            {
                Log.Info($"[S] Dispatching {action.ToString()} from {MpManager.GetIdentifier(action.SenderId)} to {MpManager.GetIdentifier(session.ClientId)}");
            }
            Send(session.ClientId, packet);
        }
    }

    public void Broadcast(NetPacket packet)
    {
        List<long> targets;

        lock (lockObj)
        {
            targets = clients.Values
                .Where(s => s.IsConnected)
                .Select(s => s.ClientId)
                .ToList();
        }

        foreach (var id in targets)
        {
            Send(id, packet);
        }
    }

    // =========================
    // Disconnect / Cleanup
    // =========================

    public void CloseSession(long clientId, string reason = null)
    {
        ClientSession session;

        lock (lockObj)
        {
            if (!clients.Remove(clientId, out session))
                return;
        }

        try { session.TcpClient.Close(); } catch { }
        MpManager.OnDisconnectedFromClient(clientId);
        Log.LogMessage($"[S] Session closed. Id={clientId}, Reason={reason}");
    }

    private void HandleClientDisconnected(ClientSession session)
    {
        lock (lockObj)
        {
            if (!clients.TryGetValue(session.ClientId, out var s))
                return;

            if (!s.IsConnected)
                return;

            s.MarkDisconnected();
        }

        try { session.TcpClient.Close(); } catch { }
        MpManager.OnDisconnectedFromClient(session.ClientId);
        Log.LogMessage($"[S] Client disconnected. Id={session.ClientId}");
    }

    private void RemoveExpiredSession(long clientId)
    {
        lock (lockObj)
        {
            clients.Remove(clientId);
        }

        Log.LogMessage($"[S] Client expired. Id={clientId}");
    }

    private void CloseAllClients()
    {
        List<ClientSession> snapshot;

        lock (lockObj)
        {
            snapshot = clients.Values.ToList();
            clients.Clear();
        }

        foreach (var s in snapshot)
        {
            try { s.TcpClient.Close(); } catch { }
            MpManager.OnDisconnectedFromClient(s.ClientId);
        }
    }

    // =========================
    // Utils
    // =========================

    private bool IsClientAlive(ClientSession session)
    {
        lock (lockObj)
        {
            return running &&
                   session.IsConnected &&
                   IsTcpClientAlive_NoLock(session.TcpClient);
        }
    }

    private bool IsTcpClientAlive_NoLock(TcpClient client)
    {
        try
        {
            var socket = client.Client;

            // 已关闭
            if (socket == null || !socket.Connected)
                return false;

            // 对端已关闭连接（FIN）
            if (socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0)
                return false;

            return true;
        }
        catch
        {
            return false;
        }
    }
}


// ===================== TCP Client with Heartbeat & Auto-Reconnect =====================
[AutoLog]
public sealed partial class TcpClientWrapper : IDisposable
{
    private readonly string host;
    private readonly int port;

    private TcpClient client;
    private NetworkStream stream;
    private PacketBuffer buffer = new PacketBuffer();

    private Task receiveTask;
    private Task heartbeatTask;

    private CancellationTokenSource cts;
    private readonly object sendLock = new();

    private int closed = 0;
    private int connected = 0;

    private long clientId;
    private Guid reconnectToken;
    private volatile bool helloCompleted;

    private const int BufferLen = 4096;
    private const int ConnectTimeoutMs = 10000;
    private const int HeartbeatIntervalMs = 3000;
    private const int ReconnectDelayMs = 3000;

    public bool IsConnected => Volatile.Read(ref connected) == 1 && helloCompleted;
    public long ClientId => clientId;

    public TcpClientWrapper(string host, int port)
    {
        this.host = host;
        this.port = port;
    }

    // =========================
    // 生命周期
    // =========================

    public async Task StartAsync(CancellationToken token = default)
    {
        EnsureNotDisposed();
        await ConnectInternalAsync(token);
    }

    public void Dispose()
    {
        Close();
    }

    // =========================
    // 连接 / 重连
    // =========================

    private async Task ConnectInternalAsync(CancellationToken token)
    {
        CloseInternal(resetClosedFlag: false);

        Log.LogMessage("[C] Connecting...");
        if (!HelloAction.AllowToConnect())
        {
            throw new Exception("Not allow to connect");
        }

        var tcp = new TcpClient();

        try
        {
            using var timeoutCts =
                CancellationTokenSource.CreateLinkedTokenSource(token);

            timeoutCts.CancelAfter(ConnectTimeoutMs);

            await tcp.ConnectAsync(host, port)
                     .WaitAsync(timeoutCts.Token);

            client = tcp;
            stream = client.GetStream();
            buffer = new PacketBuffer();
            helloCompleted = false;

            cts = new CancellationTokenSource();
            var loopToken = cts.Token;

            receiveTask = Task.Run(() => ReceiveLoopAsync(loopToken), loopToken);

            Log.LogMessage("[C] TCP connected, waiting for HelloAck...");

            // ⚠️ TCP 连上后，第一件事：Hello
            await SendHelloAsync();

            Volatile.Write(ref connected, 1);
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    private async Task SendHelloAsync()
    {
        var hello = new HelloAction
        {
            IsReconnect = clientId != 0,
            ClientId = clientId,
            ReconnectToken = reconnectToken
        };
        Log.LogMessage("[C] sending hello..");

        hello.LogActionSend();
        byte[] data = NetPacket.FromSingleAction(hello).ToBytesWithLength();
        stream.Write(data, 0, data.Length);

        // 等待 HelloAck（由 ReceiveLoop 设置 helloCompleted）
        var start = Environment.TickCount;
        while (!helloCompleted)
        {
            if (Environment.TickCount - start > ConnectTimeoutMs)
                throw new TimeoutException("HelloAck timeout");

            await Task.Delay(50);
        }

        // 心跳必须在 Hello 完成后启动
        heartbeatTask = Task.Run(() => HeartbeatLoopAsync(cts.Token), cts.Token);
    }

    private async Task ScheduleReconnectAsync()
    {
        if (Volatile.Read(ref closed) == 1)
            return;

        if (Interlocked.CompareExchange(ref connected, 0, 1) != 1)
            return;

        CloseInternal(resetClosedFlag: false);

        MpManager.OnDisconnectedFromHost();
        Log.LogWarning("[C] Disconnected. Reconnecting...");

        try
        {
            await Task.Delay(ReconnectDelayMs, CancellationToken.None);
            await ConnectInternalAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            Log.LogError($"[C] Reconnect failed: {ex.Message}");
        }
    }

    // =========================
    // 接收循环
    // =========================

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        byte[] recv = new byte[BufferLen];

        try
        {
            while (!token.IsCancellationRequested)
            {
                int read = await stream!.ReadAsync(recv, 0, recv.Length, token);
                if (read == 0)
                    throw new SocketException();

                buffer.Write(recv, 0, read);

                foreach (var packet in buffer.ExtractPackets())
                {
                    foreach (var action in packet.Actions)
                    {
                        // HelloAck 特殊处理
                        if (!helloCompleted && action is HelloAckAction ack)
                        {
                            ack.OnReceived();
                            if (ack.Success && ack.SessionEstablished(out var peerHost))
                            {
                                clientId = ack.ClientId;
                                reconnectToken = ack.ReconnectToken;
                                helloCompleted = true;
                                peerHost.IPAddress = client.Client?.RemoteEndPoint.ToString();
                                MpManager.CharacterType = ack.ClientCharacterType;
                                MpManager.OnConnected(MpManager.SERVER_ID, peerHost);
                                continue;
                            }
                            throw new Exception($"Hello rejected: {ack.RejectReason}");
                        }

                        if (!helloCompleted)
                            continue;

                        MpManager.OnAction(action);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Log.LogWarning($"[C] ReceiveLoop error: {ex.Message}, {ex.StackTrace}");
            await ScheduleReconnectAsync();
        }
        finally
        {
            Log.LogWarning("[C] ReceiveLoop terminated.");
        }
    }

    // =========================
    // 心跳
    // =========================

    private async Task HeartbeatLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                MpManager.SendPing(MpManager.SERVER_ID);
                await Task.Delay(HeartbeatIntervalMs, token);
            }
        }
        catch
        {
            await ScheduleReconnectAsync();
        }
    }

    // =========================
    // 发送
    // =========================

    public void Send(NetPacket packet)
    {
        if (!IsConnected || stream == null)
            return;

        lock (sendLock)
        {
            try
            {
                byte[] data = packet.ToBytesWithLength();
                stream.Write(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                Log.LogWarning($"[C] Send failed: {packet.GetFirstAction()}, reason {ex.Message}, {ex.StackTrace}");
                _ = ScheduleReconnectAsync();
            }
        }
    }

    // =========================
    // 关闭
    // =========================

    public void Close()
    {
        if (Interlocked.Exchange(ref closed, 1) == 1)
            return;

        CloseInternal(resetClosedFlag: false);
        MpManager.OnDisconnectedFromHost();
        Log.LogMessage("[C] Closed.");
    }

    private void CloseInternal(bool resetClosedFlag)
    {
        Volatile.Write(ref connected, 0);
        helloCompleted = false;

        try { cts?.Cancel(); } catch { }
        try { stream?.Dispose(); } catch { }
        try { client?.Dispose(); } catch { }

        stream = null;
        client = null;

        if (resetClosedFlag)
            Interlocked.Exchange(ref closed, 0);
    }

    private void EnsureNotDisposed()
    {
        if (Volatile.Read(ref closed) == 1)
            throw new ObjectDisposedException(nameof(TcpClientWrapper));
    }
}
