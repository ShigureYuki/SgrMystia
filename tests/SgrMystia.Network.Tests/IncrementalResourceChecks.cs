using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task IncrementalResources()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        var extra = await Connect(server, "extra", resources: new ResourceDataBase
            { DlcFlags = DlcPack.Core, Recipes = [9876], Collectables = ["extra"] });
        await Until(() => host.State.Players.Length == 3);
        await Pump(host.SetJoinableAsync(false));
        var resource = host.State.Players.Single(p => p.Uid == extra.Uid).Resources!;
        Assert(resource.RecipeAvailable(9876) && resource.CollectableAvailable("extra"), "增量快照保留初次握手资源");
        resource.Clear();
        Assert(host.State.Players.Single(p => p.Uid == extra.Uid).Resources!.RecipeAvailable(9876), "快照副本独立");
        foreach (var (count, seconds, fund, tip) in new[] { (1,240,100,100), (2,540,90,80), (3,660,85,75), (4,780,80,68), (5,900,70,60) })
            Assert(BusinessRules.Seconds(count) == seconds && BusinessRules.Fund(100,count) == fund &&
                BusinessRules.Tip(100,count) == tip, "营业时间与收入倍率 " + count);
        Assert(BusinessRules.Fund(5,2) == 4 && BusinessRules.Tip(9,2) == 7, "现金取偶，小费截断");
    }
}
