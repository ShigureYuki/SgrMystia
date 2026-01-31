using MemoryPack;

namespace MetaMystia.Network;

[MemoryPackable]
[AutoLog]
// Only send by server
public partial class ClientJoinAction : Action
{
    public override ActionType Type => ActionType.CLIENT_JOIN;

    public GameInfo Info;
    public long ClientId;

    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Message;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Message;

    public override void OnReceivedDerived()
    {
        if (ClientId == MpManager.ClientId)
        {
            Log.Info($"received my self join, ignore");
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
        return new PeerManager(Info.PlayerCharaterType)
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

    public static void SendToPeer(long peerId, long joinedPeerId, PeerManager joinedPeerMgr)
    {
        new ClientJoinAction(GameInfo.FromPeerManager(joinedPeerMgr), joinedPeerId).SendToPeer(peerId);
    }
}
