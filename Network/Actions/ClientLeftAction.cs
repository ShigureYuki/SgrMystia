using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
// Only send by server
public partial class ClientLeftAction : NetAction
{
    public override ActionType Type => ActionType.CLIENT_LEFT;

    public long ClientId;

    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Message, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Message, false, prefix);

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
