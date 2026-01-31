using MemoryPack;

namespace MetaMystia.Network;

[MemoryPackable]
[AutoLog]
// Only send by server
public partial class HelloAckAction : Action
{
    public override ActionType Type => ActionType.HELLO_ACK;

    public bool Success { get; set; }
    public long ClientId { get; set; }
    public System.Guid ReconnectToken { get; set; }
    public string RejectReason { get; set; }
    public PlayerCharacter.Type ClientCharacterType { get; set; }
    public GameInfo Info;

    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Message;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Message;

    public new void LogActionSend() => base.LogActionSend();

    public override void OnReceivedDerived() { }

    public bool SessionEstablished(out PeerManager peerHost)
    {
        peerHost = new PeerManager(Info.PlayerCharaterType)
        {
            MachineId = Info.MachineId,
            ActiveDLCLabel = Info.ActiveDLCLabel ?? [],
            Recipes = Info.DLCRecipes ?? [],
            Cookers = Info.DLCCookers ?? [],
            Foods = Info.DLCFoods ?? [],
            Beverages = Info.DLCBeverages ?? [],
            NormalGuests = Info.DLCNormalGuests ?? [],
            SpecialGuests = Info.DLCSpecialGuests ?? []
        };
        return true;
    }

    public HelloAckAction()
    {
        Info = new GameInfo();
    }

}
