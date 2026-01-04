using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
public partial class PingAction : NetAction
{
    public override ActionType Type => ActionType.PING;
    public int Id { get; set; }

    public override void LogActionSend(bool onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Debug, onlyAction, prefix);
    public override void LogActionReceived(bool onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Debug, onlyAction, prefix);

    public override void OnReceivedDerived()
    {
        MpManager.TimeOffset = (MpManager.TimestampNow - TimestampMs) / 2;
        MpManager.SendPong(SenderId, Id);
    }
    public static NetPacket CreatePingPacket(int id)
    {
        return new NetPacket([new PingAction { Id = id }]);
    }
}
