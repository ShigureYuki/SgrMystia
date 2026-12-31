using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task RoomExits()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        Assert(await Failure(guest.KickAsync(host.Uid)) == "HostOnly", "队友不能踢房主");
        await Pump(host.KickAsync(guest.Uid));
        await Until(() => !guest.IsConnected && host.State.Players.Length == 1);
        var again = await Connect(server, "guest");
        host.Disconnect();
        await Until(() => !again.IsConnected);
        var next = await Connect(server, "next");
        Assert(next.State.Room?.Host == next.Uid && next.State.Players.Length == 1, "房主离线后常驻服务器接受新局");
    }
}
