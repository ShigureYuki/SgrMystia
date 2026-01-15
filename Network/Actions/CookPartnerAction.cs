using GameData.Core.Collections;
using MemoryPack;
using SgrYuki.Utils;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class CookPartnerAction : NetAction
{
    public override ActionType Type => ActionType.COOK_PARTNER;
    public long ClientId;

    [MemoryPackIgnore]
    public const int StunDuration = 10;
    public override void OnReceivedDerived()
    {
        if (MpManager.LocalScene == Common.UI.Scene.WorkScene && !MpManager.InStory)
        {
            if (ClientId == MpManager.ClientId)
            {
                if (!MystiaManager.Stunned)
                {
                    MystiaManager.Status.Stunned = true;
                    CommandScheduler.EnqueueWithNoCondition(() =>
                    {
                        NightScene.EventUtility.EventManager.Instance.Stun(StunDuration, null, out _);
                        FloatingTextHelper.ShowFloatingTextSelf("被丢进了锅里", StunDuration);
                        Notify.Show($"你被 {MpManager.GetIdentifierCHS(SenderId)} 丢进了锅里！");
                    });
                    CommandScheduler.DelayExecute(StunDuration, () => MystiaManager.Status.Stunned = false);
                }
            }
            else
            {
                FloatingTextHelper.ShowFloatingTextOnMainThread(MpManager.Peers[ClientId].GetCharacterUnit(), "被丢进了锅里", StunDuration);
                Notify.ShowOnMainThread($"{MpManager.GetIdentifierCHS(ClientId)} 被 {MpManager.GetIdentifierCHS(SenderId)} 丢进了锅里！");
            }
        }
    }

    public static void Send(long ClientId)
    {
        SendToHostOrBroadcast(NetPacket.FromSingleAction(new CookPartnerAction{ClientId = ClientId}));
    }
}
