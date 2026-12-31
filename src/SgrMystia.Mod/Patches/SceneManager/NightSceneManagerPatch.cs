using HarmonyLib;

using Common.UI;
using NightScene;

using SgrMystia.Multiplayer;

namespace SgrMystia.Patch;


[HarmonyPatch(typeof(NightScene.SceneManager))]
public static class NightSceneManagerPatch
{
    [HarmonyPatch(nameof(SceneManager.Dispose))]
    [HarmonyPrefix]
    public static void Dispose_Prefix() => YuyukoBossDataPatch.ResetChallenge();

    [HarmonyPatch(nameof(SceneManager.Start))]
    [HarmonyPostfix]
    public static void NightScene_Start_Postfix()
    {
        GameFlow.OnSceneTransit(Scene.WorkScene);
        CheatManager.TryApplyFever();
        PlayerManager.Local.ResetState();
        if (GameSession.HasRoomPeers)
        {
            if (!PrepSceneManager.IsYuyukoPrepActive) PrepSceneManager.ClearPrepTable();
            PlayerManager.ResetState();
        }
        GameFlow.OnCharactersReady(Scene.WorkScene);
    }
}
