using System.Linq;
using HarmonyLib;
using SgrYuki.Utils;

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
        var onStopped = (UnityEngine.Playables.PlayableDirector _) =>
        {
            MpManager.PeerList.ForEach((peer) =>
            {
                CommandScheduler.Enqueue(
                    () => peer.GetCharacterUnit() != null, 
                    () => {
                        Log.Info($"story over, enabled collision for {peer.GetCharacterUnit().name}");
                        peer.EnableCollision(true);
                    }
                );
            });
            playableDirector.remove_stopped(_onPlayableDirectorStoppedCallback);
            Log.Info($"removed callback for {playableDirector.name}");
        };
        _onPlayableDirectorStoppedCallback = onStopped;
        playableDirector.add_stopped(_onPlayableDirectorStoppedCallback);

        MpManager.PeerList.ForEach((peer) =>
        {
            peer.ResetSpeed();
            CommandScheduler.Enqueue(
                () => peer.GetCharacterUnit() != null, 
                () => {
                    Log.Info($"story start, disabled collision for {peer.GetCharacterUnit().name}");
                    peer.EnableCollision(false);
                }
            );
        });
    }

    private static Il2CppSystem.Action<UnityEngine.Playables.PlayableDirector> _onPlayableDirectorStoppedCallback; 
}