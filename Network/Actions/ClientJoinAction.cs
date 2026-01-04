using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
// Only send by server
public partial class ClientJoinAction : NetAction
{
    public override ActionType Type => ActionType.CLIENT_JOIN;

    public GameInfo Info;
    public long ClientId;

    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Message, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Message, false, prefix);

    public override void OnReceivedDerived()
    {
        if (ClientId == MpManager.ClientId)
        {
            Log.Info($"received same client join, ignore");
            return;
        } 
        if (MpManager.IsConnectedHost)
        {
            return;
        }
        MpManager.OnConnected(ClientId, SessionEstablished());
    }

    public PeerManager SessionEstablished()
    {
        return new PeerManager(MpManager.GetPeerAvailableCharacter())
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
    }

    public ClientJoinAction(GameInfo info, long clientId)
    {
        Info = info;
        ClientId = clientId;
    }
}
