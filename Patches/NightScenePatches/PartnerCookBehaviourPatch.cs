using System;
using GameData.Profile;
using HarmonyLib;
using SgrYuki.Utils;

namespace MetaMystia;

[HarmonyPatch(typeof(GameData.Profile.PartnerCookBehaviour))]
[AutoLog]
public partial class PartnerCookBehaviourPatch
{
    [HarmonyPatch(nameof(PartnerCookBehaviour.CheckIfNeedToCookForTargetOrder))]
    [HarmonyPrefix]
    public static bool CheckIfNeedToCookForTargetOrder_Prefix(NightScene.GuestManagementUtility.GuestsManager.OrderBase targetOrderBase)
    {
        if (WorkSceneManager.SkippedOrders.Contains(targetOrderBase.Pointer))
        {
            Log.InfoCaller($"will not cook target order Desk {targetOrderBase.DeskCode + 1}");
            return false;
        }
        return true;
    }
}
