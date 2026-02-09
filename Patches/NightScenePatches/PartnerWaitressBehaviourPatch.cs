using GameData.Profile;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(GameData.Profile.PartnerWaitressBehaviour))]
[AutoLog]
public partial class PartnerWaitressBehaviourPatch
{

    [HarmonyPatch(nameof(PartnerWaitressBehaviour.TryAcceptOrder))]
    [HarmonyPrefix]
    public static bool TryAcceptOrder_Prefix(NightScene.GuestManagementUtility.GuestsManager.OrderBase targetOrder, ref bool __result)
    {
        if (WorkSceneManager.SkippedOrders.Contains(targetOrder.Pointer))
        {
            Log.InfoCaller($"will not accept target order Desk {targetOrder.DeskCode + 1}");
            __result = false;
            return false;
        }
        return true;
    }
}
