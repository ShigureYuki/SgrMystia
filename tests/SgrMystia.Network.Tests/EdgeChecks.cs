using System.Net;
using System.Net.Sockets;

using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task Lifecycle()
    {
        await using var server = new Server(new() { Messages = rules });
        await server.StartAsync();
        var host = await Connect(server, "lifecycle");
        await BadFrames(server, host);
        host.Disconnect();
    }

    static async Task BadFrames(Server server, Client survivor)
    {
        int before = (await server.GetSnapshotAsync()).Players.Length;
        using (var raw = new TcpClient())
        {
            await raw.ConnectAsync(server.Endpoint.Address, server.Endpoint.Port);
            var hello = Protocol.Encode(new(Kind.Hello, Protocol.Hello(Versions.Current, Player("fragment"), "")));
            foreach (var value in hello) await raw.GetStream().WriteAsync(new byte[] { value });
            var welcome = await Read(raw); Assert(welcome.Kind == Kind.Welcome, "逐字节分割帧头和正文完成握手");
            var received = new List<ReceivedMessage>(); survivor.MessageReceived += received.Add;
            var frames = Enumerable.Range(0, 60).SelectMany(i => Protocol.Encode(new(Kind.Data, BitConverter.GetBytes(i), Sender: 9999, Type: 1, Route: Route.Session))).ToArray();
            await raw.GetStream().WriteAsync(frames);
            await Until(() => received.Count == 60);
            Assert(received.Select(m => BitConverter.ToInt32(m.Body)).SequenceEqual(Enumerable.Range(0, 60)) && received.All(m => m.Context.Sender == welcome.Sender), "粘连多帧有序，服务端覆盖伪造来源 UID");
        }
        await WaitCount(server, before);
        foreach (var bad in new byte[][] { [0, 0, 0, 0], [255, 255, 255, 127], [1, 0, 0, 0, 255], Protocol.Encode(new(Kind.Motion, Protocol.Pack(new Motion { X = float.NaN }))) })
        {
            using var raw = new TcpClient(); await raw.ConnectAsync(server.Endpoint.Address, server.Endpoint.Port);
            await raw.GetStream().WriteAsync(Protocol.Encode(new(Kind.Hello, Protocol.Hello(Versions.Current, Player("bad-frame"), ""))));
            await Read(raw);
            await raw.GetStream().WriteAsync(bad);
            await WaitCount(server, before);
        }
        Assert(survivor.IsConnected, "坏长度、未知类型、非法运动仅清理对应连接并释放名额");
        using (var slow = new TcpClient())
        { await slow.ConnectAsync(server.Endpoint.Address, server.Endpoint.Port); await slow.GetStream().WriteAsync(new byte[] { 2 }); await Task.Delay(2400); }
        var probe = await Connect(server, "after-bad");
        var got = false; survivor.MessageReceived += m => { if (m.Body.SequenceEqual(new byte[] { 123 })) got = true; };
        probe.Send(1, [123], Route.Session); await Until(() => got); probe.Disconnect(); await WaitCount(server, before);
        Assert(got, "未完成帧超时后仍可接纳新玩家并通信");
    }

    static async Task LargeSnapshots()
    {
        await using var server = new Server(new() { MaxPlayers = 64 }); await server.StartAsync();
        var resources = new ResourceDataBase { DlcFlags = DlcPack.Core, Foods = Enumerable.Range(0, 1900).ToList() };
        var joined = new List<Client>(); string failure = "";
        for (int i = 0; i < 64; i++)
        {
            var client = new Client(); clients.Add(client);
            failure = await Failure(client.ConnectAsync(server.Endpoint, Player("large" + i, resources)));
            if (failure != "UnexpectedSuccess") break;
            joined.Add(client);
        }
        Assert(failure == "SessionDataBudgetExceeded" && joined.Count > 2, "组合快照预算在入世界前拒绝，合法单包不能撑破快照");
        var host = joined[0];
        await Until(() => host.State.Players.Length == joined.Count);
        Assert(host.State.Room!.Members.Length == joined.Count && Protocol.Pack(host.State).Length < Protocol.MaxFrame, "预算内所有大资源成员组成完整房间快照");
        foreach (var c in joined) c.Disconnect();
    }

    static async Task Lan()
    {
        await using var lan = new LanSession(maxPlayers: 2); clients.Add(lan.Client);
        await Pump(lan.StartAsync(Player("LAN-host")));
        Assert(lan.Client.State.Room != null && lan.Client.Uid > 0, "局域网同一客户端本机 TCP 自动建房");
        await Pump(lan.Client.SetJoinableAsync(true));
        var guest = new Client(); clients.Add(guest);
        bool observedWorldOnly = false;
        guest.StateChanged += () => observedWorldOnly |= guest.IsConnected && guest.State.Room == null;
        await Pump(guest.ConnectAsync(new(IPAddress.Loopback, lan.Server.Endpoint.Port), Player("LAN-guest")));
        Assert(guest.State.Room?.Id == lan.Client.State.Room!.Id && !observedWorldOnly,
            "普通连接局域网由服务端直接入房，不出现纯世界状态");
        await Pump(lan.Client.SetRoomPlayerLimitAsync(3));
        Assert(lan.Client.State.MaxPlayers == 3 && lan.Client.State.Room!.MaxPlayers == 3, "局域网容量一次操作同步服务器与默认房间");
        guest.Disconnect();
        Assert(!guest.IsConnected && !observedWorldOnly,
            "局域网退房立即结束连接，不出现在线但无房间状态");
        await Until(() => lan.Client.State.Room!.Members.Length == 1);
        var other = new Client(); clients.Add(other);
        await Pump(lan.Client.SetJoinableAsync(false));
        Assert(await Failure(other.ConnectAsync(new(IPAddress.Loopback, lan.Server.Endpoint.Port), Player("too-early"))) == "JoinClosed", "局域网自动入房失败明确返回并断开");
        Assert(!other.IsConnected && (await lan.Server.GetSnapshotAsync()).Players.All(p => p.Name != "too-early"),
            "局域网拒绝连接后不残留世界玩家");
        await Pump(lan.Client.SetJoinableAsync(true));
        var final = new Client(); clients.Add(final);
        await Pump(final.ConnectAsync(new(IPAddress.Loopback, lan.Server.Endpoint.Port), Player("last")));
        final.StateChanged += () => observedWorldOnly |= final.IsConnected && final.State.Room == null;
        lan.Client.Disconnect(); await Until(() => !final.IsConnected);
        Assert(!final.IsConnected && !observedWorldOnly, "局域网房主退房关闭服务器及其他连接，不发布无房间状态");
    }
}
