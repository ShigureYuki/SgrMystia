using System.Net.Sockets;

using SgrMystia.Network;

static partial class Checks
{
    static async Task RoomCodes()
    {
        Assert(RoomCode.TryParse("AB20", out var upper) && RoomCode.TryParse("ab20", out var lower)
            && upper == lower && RoomCode.Format(lower) == "AB20", "房间码输入大小写不敏感，显示统一大写");
        Assert(RoomCode.Format(1) == "0001" && RoomCode.TryParse("FFFF", out var last) && last == ushort.MaxValue,
            "房间码补足四位并支持完整无符号 16 位范围");
        Assert(new[] { "", "0", "0000", "123", "12345", "0xAB", "ZZZZ", " AB2" }.All(s => !RoomCode.TryParse(s, out _)),
            "拒绝保留编号、非四位或非十六进制输入");
        foreach (var frame in new[]
        {
            new Frame(Kind.RoomMotion, [1], Room: ushort.MaxValue, Membership: 70000, RecipientMembership: 80000),
            new Frame(Kind.Data, [2], Type: 1, Route: Route.Room, Room: ushort.MaxValue, Membership: 70000, RecipientMembership: 80000)
        })
        {
            var decoded = Protocol.Decode(Protocol.Encode(frame)[4..]);
            Assert(decoded.Room == frame.Room && decoded.Membership == frame.Membership
                && decoded.RecipientMembership == frame.RecipientMembership && decoded.Body.SequenceEqual(frame.Body),
                $"{frame.Kind} 的 16 位房间码与 64 位成员代号正确往返");
        }
        await using var server = new Server(new() { MaxPlayers = 24 });
        await server.StartAsync();
        var first = await Connect(server, "first");
        var second = await Connect(server, "second");
        Assert(first.State.Room!.Id == second.State.Room!.Id, "独立服不需要房间码");
    }
}
