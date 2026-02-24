using HarmonyLib;
using NightScene.CookingUtility;
using SgrYuki;

namespace SgrMystia;

[HarmonyPatch(typeof(NightScene.CookingUtility.QTERewardManager))]
[AutoLog]
public partial class QTERewardManagerPatch
{
    public static volatile bool BuffLocalTrigger = true;
    public static volatile bool OnQTESucceededExecuting = false;

    [HarmonyPatch(nameof(QTERewardManager.OnQTESucceeded))]
    [HarmonyPrefix]
    public static bool OnQTESucceeded_Prefix(QTERewardManager __instance, int index, bool mustSuccess)
    {
        if (MpManager.ShouldSkipAction) return true;
        CommandScheduler.Enqueue(
            executeWhen: () => !OnQTESucceededExecuting,
            executeInfo: "OnQTESucceededExecuting",
            execute: () =>
            {
                OnQTESucceeded(__instance, index, mustSuccess);
            },
            timeoutSeconds: 10f
        );
        return false;
    }

    [HarmonyPatch(nameof(QTERewardManager.OnQTESucceeded))]
    [HarmonyReversePatch]
    private static void OnQTESucceeded_Original(QTERewardManager __instance, int index, bool mustSuccess)
    {
        throw new System.NotImplementedException();
    }

    [OnMainThread]
    private static void OnQTESucceeded(QTERewardManager __instance, int index, bool mustSuccess)
    {
        OnQTESucceededExecuting = true;
        Log.InfoCaller($"index {index}, mustSuccess {mustSuccess}, OnQTESucceededExecuting set to true");
        OnQTESucceeded_Original(__instance, index, mustSuccess);
        Log.InfoCaller($"index {index}, mustSuccess {mustSuccess}, OnQTESucceededExecuting set to false");
        OnQTESucceededExecuting = false;
    }

    public static void OnQTESucceededExtern(int index, bool mustSuccess)
    {
        CommandScheduler.Enqueue(
           executeWhen: () => !OnQTESucceededExecuting && !QTEPannelPatch.IsPanelOpen,
           executeInfo: "Extern OnQTESucceededExecuting",
           execute: () =>
           {
               BuffLocalTrigger = false;
               OnQTESucceeded(QTERewardManager.Instance, index, mustSuccess);
               BuffLocalTrigger = true;
           },
           timeoutSeconds: 30f
       );
    }
}
