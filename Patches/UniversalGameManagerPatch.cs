using System.Collections.Generic;
using System.Linq;
using Common.UI;
using HarmonyLib;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(Common.UI.UniversalGameManager))]
[AutoLog]
public partial class UniversalGameManagerPatch
{
    public static readonly List<string> ChallengeSucceedDialogs = [
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase1_Succeed",
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase2_Succeed",
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase3_Succeed"
    ];
    public static readonly List<string> ChallengeDialogs = [
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase1",
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase2",
        "Main_4_ScarletMansion_002-Dialog_Challenge_Phase3"
    ];


    [HarmonyPatch(nameof(UniversalGameManager.OpenDialogMenu))]
    [HarmonyPrefix]
    public static bool OpenDialogMenu_Prefix(ref GameData.Profile.DialogPackage dialogPackage, Il2CppSystem.Action onFinishCallback, ref Il2CppSystem.Action<Dictionary<int, string>> overrideReplaceTextCallback, DEYU.AdpUISystem.Managers.AdpUIPanelManager.PanelVisualMode previousPanelVisualMode = DEYU.AdpUISystem.Managers.AdpUIPanelManager.PanelVisualMode.HideVisual)
    {
        Log.Info($"OpenDialogMenu_Prefix called for dialogPackage: {dialogPackage?.name} onFinishCallback: {onFinishCallback != null} overrideReplaceTextCallback: {overrideReplaceTextCallback != null} previousPanelVisualMode: {previousPanelVisualMode}");

        if (dialogPackage == null)
        {
            // dialogPackage 为空时，直接调用原方法，将 onFinishCallback 传递下去
            return true;
        }

        if (MpManager.IsConnected)
        {
            var dialogName = dialogPackage.name;
            if(ChallengeSucceedDialogs.Any((item) => item.Equals(dialogName)) && MpManager.IsConnectedHost)
            {
                SceneTransitAction.Send(Scene.EmptyScene, ExtraScene.HakugyokurouChallenge_Finished);
            }

            if(ChallengeDialogs.Any((item) => item.Equals(dialogName)))
            {
                Notify.ShowOnMainThread($"检测到正在进行白玉楼挑战，建议断开联机确保游戏体验");
            }
        }

        if (dialogPackage.dialogContext == null)
        {
            if (Dialog.ExampleDialog == null)
            {
                Dialog.DumpExampleDialog();
            }
            dialogPackage.dialogContext = Dialog.ExampleDialog.dialogContext;
            Log.Info($"Replaced dialogPackage.dialogContext with ExampleDialog.dialogContext");
        }
        if (ResourceExManager.ExistsDialogPackage(dialogPackage.name) && overrideReplaceTextCallback == null) 
        {
            UniversalGameManager.OpenDialogMenu(
                dialogPackage,
                onFinishCallback: onFinishCallback,
                overrideReplaceTextCallback: ResourceExManager.GetOverrideReplaceTextCallback(dialogPackage),
                previousPanelVisualMode: previousPanelVisualMode
            );
            return false;
        }

        // MetaMiku 注:
        //     该 hook 用于在 多人模式 中跳过原有 单人模式 下结束白天时的 OnTransitionToNight 对话
        //     直接执行 onFinishCallback?.Invoke() 会有异步问题，导致挂起
        //     使用携带原有 onFinishCallback 回调的空对话包替代原有对话包实现

        // Log.LogInfo($"OpenDialogMenu called with dialogPackage: {dialogPackage?.name}");

        if (!MpManager.IsConnected || dialogPackage?.name != "OnTransitionToNight") // dialogPackage 可能为空
        {
            return true;
        }
        
        Log.LogInfo($"In multiplayer session and dialogPackage is OnTransitionToNight -> show empty dialog instead");
        UniversalGameManager.OpenDialogMenu(
            null,
            onFinishCallback: onFinishCallback,
            overrideReplaceTextCallback: null,
            previousPanelVisualMode: previousPanelVisualMode
        );
        return false;
    }

    [HarmonyPatch(nameof(UniversalGameManager.LoadScene))]
    [HarmonyPrefix]
    public static void LoadScene_Prefix(Scene scene)
    {
        // if (MpManager.IsConnected)
        {
            Panel.CloseActivePanelsBeforeSceneTransit();
            if (MpManager.LocalScene == Scene.DayScene && scene == Scene.WorkScene)
            {
                Notify.ShowOnNextAvailableScene("检测到可能在进行挑战，建议断开连接确保游戏体验!");
            }
        }
        MpManager.OnSceneTransit(Scene.LoadScene);
        Log.LogInfo($"LoadScene called, scene {scene}, night scene fund {NightScene.EventUtility.EventManager.Instance?.EarnedFund}");
    }
}