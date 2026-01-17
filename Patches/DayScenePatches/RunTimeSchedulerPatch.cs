using GameData.RunTime.Common;
using HarmonyLib;
namespace MetaMystia;

// [HarmonyPatch(typeof(RunTimeScheduler))]
// [AutoLog]
// public partial class RunTimeSchedulerPatch
// {
//     [HarmonyPatch(nameof(RunTimeScheduler.OnEnterDaySceneMap))]
//     [HarmonyPostfix]
//     public static void OnEnterDaySceneMap_Postfix(string mapLabel)
//     {
//         Log.Info($"OnEnterDaySceneMap_Postfix called, map {mapLabel}");
//         if (MpManager.IsConnected && !MpManager.InStory)
//         {
//             MpManager.PeerList.ForEach((peer) => peer.TryAddHeightProcessor());
//         }
//     }
// }