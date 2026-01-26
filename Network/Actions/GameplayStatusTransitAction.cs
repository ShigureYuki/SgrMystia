using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GamePlayStatusTransitAction : NetAction
{
    public override ActionType Type => ActionType.GAMEPLAY_STATUS_TRANSIT;
    public PlayerGameplayStatus Status;

    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Debug, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Debug, false, prefix);

    public override void OnReceivedDerived()
    {
        if (Sender.Status.GameplayStatus == PlayerGameplayStatus.Story)
        {
            if (Status == PlayerGameplayStatus.StoryOver)
            {
                Sender.Status.GameplayStatus = PlayerGameplayStatus.Idle;
            }
            return;
        }
        Sender.Status.GameplayStatus = Status;
    }

    public static void Send(PlayerGameplayStatus Status)
    {
        var action = new GamePlayStatusTransitAction
        {
            Status = Status
        };
        action.SendToHostOrBroadcast();
    }
}
