using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task Stages()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        var membership = guest.State.Players.Single(p => p.Uid == guest.Uid).Membership;
        foreach (var (scene, stage) in new[] {
            (Scene.MainScene, GameStage.MainMenu), (Scene.LoadScene, GameStage.Loading),
            (Scene.DayScene, GameStage.Day), (Scene.DayScene, GameStage.DayEnd),
            (Scene.IzakayaPrepScene, GameStage.Preparation), (Scene.WorkScene, GameStage.Work),
            (Scene.ResultScene, GameStage.Result), (Scene.DayScene, GameStage.Day),
            (Scene.MainScene, GameStage.MainMenu), (Scene.DayScene, GameStage.Day) })
        {
            host.SetProfile("host", new(), scene, stage);
            guest.SetProfile("guest", new(), scene, stage);
            await Until(() => host.State.Players.All(p => p.Stage == stage) && guest.State.Players.All(p => p.Stage == stage));
            Assert(guest.State.Players.Single(p => p.Uid == guest.Uid).Membership == membership &&
                host.State.Room!.Host == host.Uid, "跨场景保持房主和队员 " + stage);
            if (stage == GameStage.Work)
                Assert(await Failure(Attempt(server, "late")) == "JoinClosed", "营业期间不插入新成员");
        }
        var next = await Connect(server, "next");
        Assert(next.State.Players.Length == 3, "次日可直接加入");
    }
}
