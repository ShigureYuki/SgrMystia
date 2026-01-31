using System.Linq;
using MemoryPack;
using SgrYuki;

namespace MetaMystia.Network;

[MemoryPackable]
[AutoLog]
public partial class GamePlayStatusTransitAction : Action
{
    public override ActionType Type => ActionType.GAMEPLAY_STATUS_TRANSIT;
    public PlayerGameplayStatus Status;

    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Debug;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Debug;

    [MemoryPackIgnore]
    private static readonly PlayerGameplayStatus[] ShowFloatingTextList =
        [PlayerGameplayStatus.Cook, PlayerGameplayStatus.Deliver, PlayerGameplayStatus.QTE, PlayerGameplayStatus.Story];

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
        if (ShowFloatingTextList.Any(x => x == Status))
        {
            FloatingTextHelper.ShowFloatingTextOnMainThread(Sender, Status.ToString(), 120);
        }
        else
        {
            FloatingTextHelper.RemoveFloatingTextOnMainThread(Sender);
        }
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
