using HarmonyLib;
using MetaMystia.Network;
using NightScene.UI.CookingUtility;

namespace MetaMystia;

[HarmonyPatch(typeof(NightScene.UI.CookingUtility.WorkSceneCookingSelectionPannel))]
[AutoLog]
public partial class WorkSceneCookingSelectionPannelPatch
{
    public static WorkSceneCookingSelectionPannel InstanceRef;

    [HarmonyPatch(nameof(WorkSceneCookingSelectionPannel.OnPanelOpen))]
    [HarmonyPrefix]
    public static void OnPanelOpen_Prefix(ref WorkSceneCookingSelectionPannel __instance)
    {
        InstanceRef = __instance;
    }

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
        InstanceRef = null;
    }
}
