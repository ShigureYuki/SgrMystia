using Common.UI;
using SgrMystia.Network;

static partial class Checks
{
    static async Task RoomMenuChecks()
    {
        var day = new PlayerProgress(64, false, false);
        var player = Player("Miso") with { Progress = day };
        var old = Protocol.Pack(player);
        Assert(PlayerProgress.Profile(old).Progress == default, "旧资料缺少日期时不猜测进度");
        Assert(Protocol.Read<Player>(PlayerProgress.Profile(player)).Name == "Miso", "协议 2 原读端可忽略进度");
        var snapshot = new Snapshot { Room = new() { Members = [player, Player("Yuzu")] } };
        Assert(Protocol.Read<Snapshot>(PlayerProgress.Roster(snapshot)).Players.Length == 2, "旧快照读端仍可读取全部成员");
        Assert(PlayerProgress.Roster(Protocol.Pack(snapshot)).Players[0].Progress == default, "旧快照与新菜单兼容");
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "Miso");
        host.SetProfile("Miso", new(), Scene.DayScene, GameStage.Day, day);
        await Until(() => host.State.Players.Single().Progress == day);
        int ceiling = host.State.MaxPlayers;
        await Pump(host.SetRoomPlayerLimitAsync(2));
        await Until(() => host.State.Room?.MaxPlayers == 2);
        Assert(host.State.MaxPlayers == ceiling && ceiling > 2, "调整房间人数时保留独立服容量");
        await Pump(host.SetRoomPlayerLimitAsync(ceiling));
        await Until(() => host.State.Room?.MaxPlayers == ceiling);
        var guest = await Connect(server, "Yuzu");
        Player Other() => guest.State.Players.Single(x => x.Uid == host.Uid);
        await Until(() => Other().Progress == day);
        host.SendMotion(new Motion { Map = SgrMystia.MapLabel.Home });
        await Until(() => Other().Map == SgrMystia.MapLabel.Home);
        Assert(Other().Progress == day, "换图广播保留天数");
        host.SetProfile("Miso", new(), Scene.DayScene, GameStage.Unavailable, day with { Story = true });
        await Until(() => Other().Progress.Story);
        host.SetProfile("Miso", new(), Scene.IzakayaPrepScene, GameStage.Preparation, new(0, false, true));
        await Until(() => Other().Progress.Ready);
        Assert(!Other().Progress.Story && Other().Progress.Day == 0 && Other().Resources != null, "跨场景备菜快照清除剧情和日期，保留资源");
    }
}
