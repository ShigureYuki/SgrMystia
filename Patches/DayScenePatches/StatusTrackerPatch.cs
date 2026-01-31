using GameData.CoreLanguage.Collections;
using GameData.RunTime.Common;
using HarmonyLib;
using MetaMystia.Network;

namespace MetaMystia;

[HarmonyPatch(typeof(GameData.RunTime.Common.StatusTracker))]
[AutoLog]
public static partial class StatusTrackerPatch
{
    public static StatusTracker InstanceRef => StatusTracker.Instance;

    [HarmonyPatch(nameof(StatusTracker.RecordInvitedGuest))]
    [HarmonyPostfix]
    public static void RecordInvitedGuest_Postfix(int guestId)
    {
        Log.Info($"RecordInvitedGuest_Postfix called, guestId {guestId}, {MpManager.GetIdentifierCHS()} 邀请了 {guestId.GetSpecialGuestLang().BriefName}");
        if (MpManager.IsConnected)
        {
            NotifyAction.Send($"{MpManager.GetIdentifierCHS()} 邀请了 {guestId.GetSpecialGuestLang().BriefName}");
            Notify.ShowOnMainThread($"你 邀请了 {guestId.GetSpecialGuestLang().BriefName}");
        }
    }

    [HarmonyPatch(nameof(StatusTracker.RecordInvitedGuest))]
    [HarmonyReversePatch]
    public static void RecordInvitedGuest_Original(StatusTracker __instance, int guestId)
    {
        throw new System.NotImplementedException();
    }
}
