using Common.UI;
using HarmonyLib;
using NightScene;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(NightScene.SceneManager))]
[AutoLog]
public partial class NightSceneManagerPatch
{

    [HarmonyPatch(nameof(SceneManager.Start))]
    [HarmonyPostfix]
    public static void NightScene_Start_Postfix()
    {
        PluginManager.CurrentGameScene = Scene.WorkScene;
        Log.LogInfo($"CurrentGameStage switched to WorkScene");
        SceneTransitAction.Send(MpManager.LocalScene);

        if (!MpManager.IsConnected)
        {
            return;
        }
        WorkSceneManager.Clear();
        MpManager.Initialize();

        CommandScheduler.Enqueue(
            executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
            executeInfo: $"update sprite, spawn night Character and add night time",
            execute: () =>
            {
                if (MpManager.IsConnectedClient)
                {
                    MystiaManager.UpdateCharacterSprite();
                    MystiaManager.SetWorkscenePortrayal();
                }
                var position = MystiaManager.Instance.GetPosition();
                MpManager.PeerList.ForEach((item) => item.SpawnNightCharacter(position, true, true));
                WorkSceneManager.ModifyWorkTimeLeft(SceneManager.NIGHT_WHOLE_TIME * 2);
            },
            timeoutSeconds: 120
        );
        MpManager.PeerList.ForEach((peer) => peer.characterSpriteNightInitialized = false);
    }
}