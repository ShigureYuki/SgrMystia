using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task Administration()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        Assert(await server.ManageAsync(ServerCommand.MaxPlayers, 257) == NetworkErrorCode.InvalidLimit, "管理上限检查");
        await server.ManageAsync(ServerCommand.MaxPlayers, 3);
        await Until(() => host.State.MaxPlayers == 3);
        Assert((await server.GetStatusAsync()).Rooms.Single().MaxPlayers == 3, "后台调整直接应用到当前局");
        await server.ManageAsync(ServerCommand.Kick, guest.Uid);
        await Until(() => !guest.IsConnected && host.State.Players.Length == 1);
        Assert(host.IsConnected, "管理端踢出队友不影响房主");
    }
}
