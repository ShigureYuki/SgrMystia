using System.Collections.Generic;
using HarmonyLib;
using MetaMystia.Network;
using SgrYuki;

namespace MetaMystia;


[HarmonyPatch(typeof(Common.UI.IzakayaSelectorPanel_New))]
[AutoLog]
public partial class IzakayaSelectorPanelPatch
{
    public static Common.UI.IzakayaSelectorPanel_New instanceRef = null;
    public static Dictionary<string, Common.UI.GlobalMap.IGuideMapSpot> cachedSpots = new Dictionary<string, Common.UI.GlobalMap.IGuideMapSpot>();

    [HarmonyPatch(nameof(Common.UI.IzakayaSelectorPanel_New.OnGuideMapInitialize))]
    [HarmonyPrefix]
    public static void OnGuideMapInitialize_Prefix(Common.UI.IzakayaSelectorPanel_New __instance)
    {
        instanceRef = __instance;
        Log.LogInfo($"OnGuideMapInitialize called");
    }

    [HarmonyPatch(nameof(Common.UI.IzakayaSelectorPanel_New._OnGuideMapInitialize_b__21_0))]
    [HarmonyPrefix]
    public static bool _OnGuideMapInitialize_b__21_0_Prefix(ref Common.UI.IzakayaSelectorPanel_New __instance)
    {
        Log.LogInfo($"_OnGuideMapInitialize_b__21_0 called");

        if (!MpManager.IsConnected)
        {
            Log.LogWarning($"Not in multiplayer session, skipping patch");
            return true;
        }

        // 参考 Common.UI.IzakayaLevel
        // public enum IzakayaLevel
        // {
        //     Level1 = 1,
        //     Level2 = 2,
        //     Level3 = 3,
        //     Null = 0
        // }

        var izakayaMapLabel = __instance.m_CurrentSelectedSpot.PrimaryName;
        var izakayaLevel = (int)__instance.m_CurrentSelectedIzakayaLevel;
        var vote = new MapVote(izakayaMapLabel, izakayaLevel);
        if (vote.Equals(MystiaManager.IzakayaVote) || vote.GetDescription().Equals(MystiaManager.IzakayaVote?.GetDescription()))
        {
            Notify.ShowOnMainThread($"你已经为 {vote.GetDescription()} 投过了一票了！");
            return false;
        }

        MapVoteAction.Send(vote);
        var votes = MpManager.MapVote(vote, MpManager.ClientId);
        if (MystiaManager.IzakayaVote != null)
        {
            Notify.ShowOnMainThread($"你取消了 {MystiaManager.IzakayaVote.GetDescription()} 的投票并为 {vote.GetDescription()} 投了一票，当前 {votes} 票");
        }
        else
        {
            Notify.ShowOnMainThread($"你为 {vote.GetDescription()} 投了一票，当前 {votes} 票");
        }
        MystiaManager.Status.IzakayaVote = vote;

        if (MpManager.IsConnectedHost)
        {
            CommandScheduler.EnqueueWithNoCondition(MpManager.IfDecidedMapThenTransit);
            return false;
        }
        return false;
    }

    [HarmonyPatch(nameof(Common.UI.IzakayaSelectorPanel_New._OnGuideMapInitialize_b__21_0))]
    [HarmonyReversePatch]
    public static void _OnGuideMapInitialize_b__21_0_Original(Common.UI.IzakayaSelectorPanel_New __instance)
    {
        throw new System.NotImplementedException("It's a stub");
    }

    [HarmonyPatch(nameof(Common.UI.IzakayaSelectorPanel_New.OnGuideMapSpotSelected))]
    [HarmonyPrefix]
    public static void OnGuideMapSpotSelected_Prefix(ref Common.UI.GlobalMap.IGuideMapSpot guideMapSpot)
    {
        if (guideMapSpot != null && !string.IsNullOrEmpty(guideMapSpot.PrimaryName))
        {
            cachedSpots[guideMapSpot.PrimaryName] = guideMapSpot;
        }

        Log.Info($"OnGuideMapSpotSelected called, guideMapSpot.PrimaryName: {guideMapSpot.PrimaryName}");
    }
}
