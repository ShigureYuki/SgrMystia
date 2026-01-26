using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GamePlayStatusTransitAction : NetAction
{
    public override ActionType Type => ActionType.GAMEPLAY_STATUS_TRANSIT;
    public PlayerGameplayStatus Status;

    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Debug;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Debug;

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
