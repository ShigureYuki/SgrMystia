using HarmonyLib;
using MetaMystia.Network;
using NightScene.UI.CookingUtility;

namespace MetaMystia;

[HarmonyPatch(typeof(NightScene.UI.CookingUtility.WorkSceneCookingSelectionPannel))]
[AutoLog]
public partial class WorkSceneCookingSelectionPannelPatch
{
    [HarmonyPatch(nameof(WorkSceneCookingSelectionPannel.OnPanelOpen))]
    [HarmonyPostfix]
    public static void OnPanelOpen_Postfix(WorkSceneCookingSelectionPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Cook);
    }

    [HarmonyPatch(nameof(WorkSceneCookingSelectionPannel.OnPanelClose))]
    [HarmonyPostfix]
    public static void OnPanelClose_Postfix(WorkSceneCookingSelectionPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Idle);
    }
}
