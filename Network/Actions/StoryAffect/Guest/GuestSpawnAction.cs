using MemoryPack;
using static MetaMystia.WorkSceneManager;

namespace MetaMystia;


[MemoryPackable]
public partial class GuestSpawnAction : SendAffectStoryAction
{
    public override ActionType Type => ActionType.GUEST_SPAWN;

    [MemoryPackAllowSerialize]
    public GuestInfo GuestInfo;
    public string UUID { get; set; }

    public override void LogActionSend(bool onlyAction, string prefix)
    {
        LogActionSend(BepInEx.Logging.LogLevel.Info, false, prefix);
    }

    [CheckScene(Common.UI.Scene.WorkScene)]
    [ExecuteAfterStory]
    public override void OnReceivedDerived()
    {
        EnqueueGuestCommand(
            key: UUID,
            executeWhen: () => !MpManager.InStory,
            executeInfo: $"Spawned: guid {UUID}, special {GuestInfo.IsSpecial}",
            execute: () =>
            {
                SetGuestStatus(UUID, Status.PendingGenerate);
                SpawnGuestGroup(GuestInfo, UUID);
            },
            timeoutSeconds: 60
        );
    }

    public static void Send(string uuid, GuestInfo guestInfo)
    {
        var action = new GuestSpawnAction
        {
            UUID = uuid,
            GuestInfo = guestInfo
        };
        action.SendToHostOrBroadcast();
    }
}

