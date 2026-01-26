using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
// Only send by server
public partial class ClientLeftAction : NetAction
{
    public override ActionType Type => ActionType.CLIENT_LEFT;
    public long ClientId;
    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Message;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Message;
    public override void OnReceivedDerived()
    {
        if (MpManager.IsHost || !MpManager.Peers.ContainsKey(ClientId))
        {
            return;
        }

        MpManager.OnDisconnectedFromClient(ClientId);
    }

    public ClientLeftAction(long clientId)
    {
        ClientId = clientId;
    }
}
