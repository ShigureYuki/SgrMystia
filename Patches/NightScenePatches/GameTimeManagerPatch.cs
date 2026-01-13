using System.Linq;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(Common.TimelineExtestion.GameTimeManager))]
[AutoLog]
public partial class GameTimeManagerPatch
{
    [HarmonyPatch(nameof(Common.TimelineExtestion.GameTimeManager.SetGameTimeMode))]
    [HarmonyPrefix]
    public static void SetGameTimeMode_Prefix(Common.TimelineExtestion.GameTimeManager __instance, ref Common.TimelineExtestion.GameTimeManager.TimeMode mode)
    {
        if (MpManager.IsConnected && MpManager.LocalScene == Common.UI.Scene.WorkScene && !MpManager.InStory)
        {
            mode = Common.TimelineExtestion.GameTimeManager.TimeMode.Resume;
        }
    }

    [HarmonyPatch(nameof(Common.TimelineExtestion.GameTimeManager.OnPlayableDirectorPlayed))]
    [HarmonyPrefix]
    public static void OnPlayableDirectorPlayed_Prefix(Common.TimelineExtestion.GameTimeManager __instance, UnityEngine.Playables.PlayableDirector playableDirector)
    {
        var prevCollisionSettings = MpManager.PeerList.Select(peer => peer.GetIgnoreCollision()).ToList();
        var onStopped = (UnityEngine.Playables.PlayableDirector _) =>
        {
            SgrYuki.Utils.CommandScheduler.Enqueue(
                executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                executeInfo: $"set ignore collision to {prevCollisionSettings.ToString()}",
                execute: () =>
                {
                    for (int i = 0; i < prevCollisionSettings.Count; i++)
                    {
                        MpManager.PeerList[i].IgnoreCollisionWithSelf(prevCollisionSettings[i]);
                    }
                    playableDirector.remove_stopped(_onPlayableDirectorStoppedCallback);
                    Log.Info($"removed callback for {playableDirector.name}");
                }
            );
        };
        _onPlayableDirectorStoppedCallback = onStopped;
        playableDirector.add_stopped(_onPlayableDirectorStoppedCallback);

        SgrYuki.Utils.CommandScheduler.Enqueue(
            executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
            executeInfo: $"set ignore collision to true",
            execute: () => MpManager.PeerList.ForEach((peer) => peer.IgnoreCollisionWithSelf(true)) 
        );
    }

    private static Il2CppSystem.Action<UnityEngine.Playables.PlayableDirector> _onPlayableDirectorStoppedCallback; 
}