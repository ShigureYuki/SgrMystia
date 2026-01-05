using MemoryPack;
using SgrYuki.Utils;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class ReadyAction : NetAction
{
    public override ActionType Type => ActionType.READY;
    public bool AllReady = false;
    public override void OnReceivedDerived()
    {
        if (MpManager.LocalScene != Common.UI.Scene.DayScene)
        {
            Log.LogWarning("READY action received outside DayScene, ignoring.");
            return;
        }
        if (AllReady)
        {
            CommandScheduler.EnqueueWithNoCondition(() => Dialog.ShowReadyDialog(true, DaySceneManagerPatch.OnDayOver_Original));
            return;
        }
        Sender.IsReady = true;
        MpManager.DayOver(SenderId);
        Notify.ShowOnMainThread($"{MpManager.GetIdentifierCHN(SenderId)} 已经准备好营业啦！");
    }

    public static void Send()
    {
        var packet = NetPacket.FromSingleAction(new ReadyAction());
        SendToHostOrBroadcast(packet);
    }

    public static void Broadcast()
    {
        var packet = NetPacket.FromSingleAction(new ReadyAction{AllReady = true});
        SendToHostOrBroadcast(packet);
    }
}
