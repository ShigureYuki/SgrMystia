using System.Buffers.Binary;
using MemoryPack;

namespace SgrMystia.Network;

// Optional trailer after the unchanged protocol-2 MemoryPack object. Older
// readers consume the first object only; older servers omit the trailer.
public readonly record struct PlayerProgress(int Day, bool Story, bool Ready)
{
    private const int Size = 5;
    private void Write(Span<byte> dst)
    {
        BinaryPrimitives.WriteInt32LittleEndian(dst, Day);
        dst[4] = (byte)((Story ? 1 : 0) | (Ready ? 2 : 0));
    }

    private static PlayerProgress Read(ReadOnlySpan<byte> src)
    {
        int day = BinaryPrimitives.ReadInt32LittleEndian(src);
        return new(day is >= 0 and <= 999999 ? day : 0, (src[4] & 1) != 0, (src[4] & 2) != 0);
    }

    internal static byte[] Profile(Player player) => Append(Protocol.Pack(player), [player]);
    internal static byte[] Roster(Snapshot state) => Append(Protocol.Pack(state), state.Players);
    private static byte[] Append(byte[] body, Player[] players)
    {
        int pos = body.Length;
        Array.Resize(ref body, pos + players.Length * Size);
        foreach (var p in players) { p.Progress.Write(body.AsSpan(pos)); pos += Size; }
        return body;
    }

    internal static Player Profile(byte[] body)
    {
        Player? p = null;
        int pos = MemoryPackSerializer.Deserialize(body.AsSpan(), ref p);
        if (p == null) throw new InvalidDataException("Empty profile");
        return body.Length - pos == Size ? p with { Progress = Read(body.AsSpan(pos)) } : p;
    }

    internal static Snapshot Roster(byte[] body)
    {
        Snapshot? state = null;
        int pos = MemoryPackSerializer.Deserialize(body.AsSpan(), ref state);
        if (state == null) throw new InvalidDataException("Empty roster");
        var players = state.Players;
        if (body.Length - pos == players.Length * Size)
            for (int i = 0; i < players.Length; i++)
                players[i] = players[i] with { Progress = Read(body.AsSpan(pos + i * Size)) };
        return state;
    }
}
