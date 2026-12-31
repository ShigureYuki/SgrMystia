using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task PlayerLocations()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        host.SendMotion(new Motion { X = 33, Map = MapLabel.Home });
        await Until(() => guest.State.Players.Any(p => p.Uid == host.Uid && p.HasMotion && p.Motion.X == 33));
        guest.SetProfile("guest", new(), Scene.WorkScene, GameStage.Work);
        await Until(() => host.State.Players.Any(p => p.Stage == GameStage.Work));
        host.SetProfile("host", new(), Scene.WorkScene, GameStage.Work);
        await Until(() => guest.State.Players.All(p => p.Stage == GameStage.Work));
        host.SendMotion(new Motion { X = 72 });
        await Until(() => guest.State.Players.Any(p => p.Uid == host.Uid && p.Motion.X == 72));
        Assert(guest.IsConnected, "白天和营业移动复用同一连接");
    }
}
