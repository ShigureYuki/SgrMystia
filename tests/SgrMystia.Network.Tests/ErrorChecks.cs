using SgrMystia.Network;

static partial class Checks
{
    static async Task<NetworkError> ErrorFrom(Task operation)
    {
        try { await Pump(operation); }
        catch (NetworkException error) { return error.Error; }
        throw new Exception("Expected network error");
    }

    static async Task QueueDiagnostics()
    {
        var activity = new ClientQueueActivity();
        activity.Record(Kind.Motion, sending: false);
        activity.Record(Kind.RoomMotion, sending: false);
        activity.Record(Kind.Profile, sending: false);
        activity.Record(Kind.RoomMotion, sending: true);
        activity.Record(Kind.Command, sending: true);
        var snapshot = activity.Capture();
        Assert(snapshot == new QueueActivity(3, 2, 2, 1, null), "收发分开计数，世界和房间移动分别计入对应总数");
        var reason = new NetworkError { Code = NetworkErrorCode.ReceiveQueueFull, QueueActivity = snapshot };
        var plain = reason with { QueueActivity = null };
        Assert(Protocol.WriteError(reason).SequenceEqual(Protocol.WriteError(plain))
            && Protocol.Pack(new Control { Error = reason }).SequenceEqual(Protocol.Pack(new Control { Error = plain })),
            "本机队列统计不进入拒绝帧或管理回复");
        activity.Poll();
        await Task.Delay(1100);
        var after = activity.Capture();
        Assert(after is { Received: 0, ReceivedMotion: 0, Sent: 0, SentMotion: 0, LastPollMsAgo: >= 1000 }
            && reason.QueueActivity == new QueueActivity(3, 2, 2, 1, null), "一秒窗口过期后断开快照仍保留原统计和取包时间");
    }

    static async Task ErrorDetails()
    {
        var versions = Versions.Current;
        await using var server = new Server(new() { MaxPlayers = 2, Versions = versions });
        await server.StartAsync();
        foreach (var (version, code) in new[]
        {
            (versions with { Protocol = versions.Protocol + 1 }, NetworkErrorCode.ProtocolMismatch),
            (versions with { Game = "different" }, NetworkErrorCode.GameMismatch),
            (versions with { Mod = "different" }, NetworkErrorCode.ModMismatch)
        })
        {
            var client = new Client(version);
            clients.Add(client);
            var error = await ErrorFrom(client.ConnectAsync(server.Endpoint, Player("Mismatch")));
            Assert(error.Code == code && error.ProtocolVersion == versions.Protocol
                && error.GameVersion == versions.Game && error.ModVersion == versions.Mod,
                $"{code} 拒绝保留对端完整版本");
            await WaitCount(server, 0);
        }
        var host = await Connect(server, "ErrorHost");
        var guest = await Connect(server, "ErrorGuest");
        Assert(host.State.Room != null && guest.State.Room?.Host == host.Uid,
            "同一普通连接入口连接独立服务器时直接进入唯一房间");
        var overflow = new Client();
        NetworkError? ended = null;
        overflow.ConnectionEnded += error => ended = error;
        var connecting = overflow.ConnectAsync(server.Endpoint, Player("Overflow"));
        // 延后主线程派发，让拒绝帧和随后到达的 TCP 关闭一起等待处理。
        for (int i = 0; i < 500 && overflow.PendingFrames == 0; i++) await Task.Delay(2);
        Assert(overflow.PendingFrames > 0, "服务器拒绝帧已到达并等待派发");
        await Task.Delay(100);
        clients.Add(overflow);
        var full = await ErrorFrom(connecting);
        Assert(full.Code == NetworkErrorCode.ServerFull && full.Count == 2 && full.Limit == 2,
            "服务器满员拒绝携带人数和上限");
        Assert(ended?.Code == NetworkErrorCode.ServerFull && ended.Count == 2 && ended.Limit == 2,
            "拒绝后立即关闭 TCP 仍向界面派发服务器满员原因");
        guest.Disconnect();
        await WaitCount(server, 1);
        await Pump(host.SetRoomPlayerLimitAsync(1));
        using var late = new Client();
        clients.Add(late);
        var roomFull = await ErrorFrom(late.ConnectAsync(server.Endpoint, Player("late")));
        Assert(roomFull.Code == NetworkErrorCode.RoomFull && roomFull.Count == 1 && roomFull.Limit == 1 && !late.IsConnected,
            "单局名额已满时握手明确拒绝");
        var unknown = Protocol.ReadError(Protocol.WriteError(new() { Code = (NetworkErrorCode)65000 }));
        Assert((ushort)unknown.Code == 65000, "未知数字错误码可读取并交给界面回退");
        host.Disconnect(); guest.Disconnect();
    }
}
