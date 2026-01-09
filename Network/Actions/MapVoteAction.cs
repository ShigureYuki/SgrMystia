using MemoryPack;

namespace MetaMystia;


[MemoryPackable]
public partial class MapVote(string label = "", int level = 0) : System.IEquatable<MapVote>
{
    public string Label { get; set; } = label;
    public int Level { get; set; } = level;

    public bool Equals(MapVote other)
    {
        if (other is null)
            return false;

        if (ReferenceEquals(this, other))
            return true;

        return Label.Equals(other.Label) && Level == other.Level;
    }

    public override bool Equals(object obj)
    {
        return Equals(obj as MapVote);
    }

    public override int GetHashCode()
    {
        return System.HashCode.Combine(Label, Level);
    }

    public override string ToString()
    {
        return System.Text.Json.JsonSerializer.Serialize(this);
    }

    public string GetDescription()
    {
        return $"{Utils.GetMapLabelNameCN(Label)} {Utils.GetMapLevelNameCN(Level)}";
    }
}

[MemoryPackable]
public partial class MapVoteAction : NetAction
{
    public override ActionType Type => ActionType.MAP_VOTE;
    public MapVote Vote;
    public override void OnReceivedDerived()
    {
        var votes = MpManager.MapVote(Vote, SenderId);
        if (Sender.IzakayaVote != null)
        {
            Notify.ShowOnMainThread($"{Sender.CharacterNameCHS} 取消了 {Sender.IzakayaVote.GetDescription()} 的投票并为 {Vote.GetDescription()} 投了一票，当前 {votes} 票");
        }
        else
        {
            Notify.ShowOnMainThread($"{Sender.CharacterNameCHS} 为 {Vote.GetDescription()} 投了一票，当前 {votes} 票");
        }
        MpManager.IfDecidedMapThenTransit();
        Sender.IzakayaVote = Vote;
        // Dialog.ShowInformDialog(Vote.Label, Vote.Level, null); // should run on main thread
    }

    public static void Send(MapVote vote)
    {
        NetPacket packet = new([new MapVoteAction
        {
            Vote = vote
        }]);
        SendToHostOrBroadcast(packet);
    }
}
