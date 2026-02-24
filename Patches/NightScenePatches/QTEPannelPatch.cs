using Common.UI.QTEUtility;
using HarmonyLib;
using SgrMystia.Network;

namespace SgrMystia;

[HarmonyPatch(typeof(Common.UI.QTEUtility.QTEPannel))]
[AutoLog]
public partial class QTEPannelPatch
{
    public static volatile bool IsPanelOpen = false;

    [HarmonyPatch(nameof(QTEPannel.OnPanelOpen))]
    [HarmonyPostfix]
    public static void OnPanelOpen_Postfix(QTEPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.QTE);
        IsPanelOpen = true;
    }

    [HarmonyPatch(nameof(QTEPannel.OnPanelClose))]
    [HarmonyPostfix]
    public static void OnPanelClose_Postfix(QTEPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Idle);
        IsPanelOpen = false;
    }
}
