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
        var onStopped = (UnityEngine.Playables.PlayableDirector _) =>
        {
            SgrYuki.Utils.CommandScheduler.Enqueue(
                executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                executeInfo: $"set ignore collision to false",
                execute: () =>
                {
                    PlayerCharacter.CharacterList.ForEach((cha) =>
                    {
                        var exeInfo = $"set {cha.Name} enable collision";
                        SgrYuki.Utils.CommandScheduler.Enqueue(
                            executeWhen: () => PeerManager.GetCharacterUnit(cha, false) != null,
                            executeInfo: exeInfo,
                            execute: () =>
                            {
                                var unit = PeerManager.GetCharacterUnit(cha, false);
                                PeerManager.EnableCollision(unit, true);
                                Log.Info($"enabled collision for {unit?.name}");
                            },
                            timeoutSeconds: 120,
                            onTimeout: () => Log.Info($"{exeInfo} timeout")
                        );
                    });
                    playableDirector.remove_stopped(_onPlayableDirectorStoppedCallback);
                    Log.Info($"removed callback for {playableDirector.name}");
                }
            );
        };
        _onPlayableDirectorStoppedCallback = onStopped;
        playableDirector.add_stopped(_onPlayableDirectorStoppedCallback);

        MpManager.PeerList.ForEach((peer) => peer.ResetSpeed());
        Log.Info($"ignoring collision for story");
        PlayerCharacter.CharacterList.ForEach((cha) =>
        {
            var exeInfo = $"set {cha.Name} disable collision";
            SgrYuki.Utils.CommandScheduler.Enqueue(
                executeWhen: () => PeerManager.GetCharacterUnit(cha, false) != null,
                executeInfo: exeInfo,
                execute: () =>
                {
                    var unit = PeerManager.GetCharacterUnit(cha, false);
                    PeerManager.EnableCollision(unit, false);
                    Log.Info($"disabled collision for {unit?.name}");
                },
                timeoutSeconds: 120,
                onTimeout: () => Log.Info($"{exeInfo} timeout")
            );
        });
    }

    private static Il2CppSystem.Action<UnityEngine.Playables.PlayableDirector> _onPlayableDirectorStoppedCallback; 
}