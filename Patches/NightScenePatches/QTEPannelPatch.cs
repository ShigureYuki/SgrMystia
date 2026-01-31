using Common.UI.QTEUtility;
using HarmonyLib;
using MetaMystia.Network;

namespace MetaMystia;

[HarmonyPatch(typeof(Common.UI.QTEUtility.QTEPannel))]
[AutoLog]
public partial class QTEPannelPatch
{
    [HarmonyPatch(nameof(QTEPannel.OnPanelOpen))]
    [HarmonyPostfix]
    public static void OnPanelOpen_Postfix(QTEPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.QTE);
    }

    [HarmonyPatch(nameof(QTEPannel.OnPanelClose))]
    [HarmonyPostfix]
    public static void OnPanelClose_Postfix(QTEPannel __instance)
    {
        GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Idle);
    }
}
