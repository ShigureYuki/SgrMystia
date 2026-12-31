using Common.UI;
using SgrMystia;
using SgrMystia.Network;

static partial class Checks
{
    static async Task Isolation()
    {
        await using var server = new Server(new());
        await server.StartAsync();
        var host = await Connect(server, "host");
        var guest = await Connect(server, "guest");
        await Until(() => host.State.Players.Length == 2);
        var other = await Connect(server, "other");
        var sent = new List<ReceivedMessage>();
        host.MessageReceived += sent.Add;
        other.MessageReceived += sent.Add;
        guest.Send((ushort)GameMessageType.CookPartner, [1], Route.Player, host.Uid);
        guest.Send((ushort)GameMessageType.FundEdit, [2], Route.Room);
        guest.Send((ushort)GameMessageType.Collect, [3], Route.Room);
        await Until(() => sent.Count(m => m.Body[0] == 3) == 2);
        Assert(sent.Count == 3 && sent.All(m => m.Context.Sender == guest.Uid)
            && sent.Count(m => m.Body[0] == 1) == 1, "采集广播、下锅单发、客机不能伪造收入");
        var context = sent[0].Context;
        guest.Disconnect();
        await Until(() => host.State.Players.Length == 2);
        Assert(!host.IsCurrent(context), "退线成员的旧消息不会作用于下一次连接");
    }
}
