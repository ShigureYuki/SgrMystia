using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task PresenceLogs()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        var duplicate = await Failure(Attempt(server, "GUEST"));
        Assert(duplicate == "DuplicateName", "成员名称大小写不敏感");
        await Pump(host.SetJoinableAsync(false));
        Assert(await Failure(Attempt(server, "third")) == "JoinClosed", "关门拒绝新连接");
        guest.Disconnect();
        await Until(() => host.State.Players.Length == 1);
        await Pump(host.SetJoinableAsync(true));
        var next = await Connect(server, "third");
        Assert(next.State.Room!.Id == host.State.Room!.Id, "重新开放不重建房间");
    }
}
