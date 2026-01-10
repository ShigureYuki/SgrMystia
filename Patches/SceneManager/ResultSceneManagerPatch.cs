using Common.UI;
using HarmonyLib;
using NightScene;
using SgrYuki.Utils;

namespace MetaMystia;

[HarmonyPatch(typeof(ResultScene.SceneManager))]
[AutoLog]
public partial class ResultSceneManagerPatch
{
    [HarmonyPatch(nameof(SceneManager.Start))]
    [HarmonyPostfix]
    public static void SceneManager_Start_Postfix()
    {
        PluginManager.CurrentGameScene = Scene.ResultScene;
        var callback = NightScene.GuestManagementUtility.GuestsManager.Instance?.getPostprocessCharacterCallback;
        NightScene.GuestManagementUtility.GuestsManager.Instance?.Initialize(callback);
        CommandScheduler.ClearKeyQueue();
        Log.LogInfo($"CurrentGameStage switched to ResultScene");
        SceneTransitAction.Send(MpManager.LocalScene);
    }
}