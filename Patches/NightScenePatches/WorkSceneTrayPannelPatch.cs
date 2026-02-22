using HarmonyLib;
using NightScene.UI;
using SgrMystia.Network;

namespace SgrMystia;

[HarmonyPatch(typeof(WorkSceneTrayPannel))]
[AutoLog]
public partial class WorkSceneTrayPannelPatch
{
    [HarmonyPatch(nameof(WorkSceneTrayPannel.OnPanelOpen))]
    [HarmonyPostfix]
    public static void OnPanelOpen_Postfix(WorkSceneTrayPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Deliver);
    }

    [HarmonyPatch(nameof(WorkSceneTrayPannel.OnPanelClose))]
    [HarmonyPostfix]
    public static void OnPanelClose_Postfix(WorkSceneTrayPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Idle);
    }
}
