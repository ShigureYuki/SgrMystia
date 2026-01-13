using System.Linq;
using Common.UI;
using HarmonyLib;
using NightScene;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(NightScene.SceneManager))]
[AutoLog]
public partial class NightSceneManagerPatch
{
    public const string NotifyWorktimeIntervalCommandID = "NotifyWorktimeInterval";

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
                    MystiaManager.StoreOriginalWorkscenePortrayal();
                    MystiaManager.UpdateCharacterSprite();
                    MystiaManager.SetWorkscenePortrayal();
                }
                var position = MystiaManager.GetPosition();
                MpManager.PeerList.ForEach((item) => {
                    item.SpawnNightCharacter(position, true, true);
                    MpManager.PeerList
                        .Where((item2) => item != item2)
                        .ToList()
                        .ForEach((item2) => PeerManager.IgnoreCollision(item.GetCharacterUnit(), item2.GetCharacterUnit()));
                });
                NotifyAction.Send($"{MpManager.GetIdentifierCHS()} 今晚的营业时间为 {WorkSceneManager.WorkTimeLeft / 60} 分钟");
                Notify.Show($"你今晚的营业时间为 {WorkSceneManager.WorkTimeLeft / 60} 分钟");
                // CommandScheduler.EnqueueInterval(NotifyWorktimeIntervalCommandID, 30, () =>
                // {
                //     if (MpManager.IsConnected && 3 <= WorkSceneManager.WorkTimeLeft && WorkSceneManager.WorkTimeLeft <= 303)
                //     {
                //         NotifyAction.Send($"{MpManager.GetIdentifierCHS()} 还有 {WorkSceneManager.WorkTimeLeft} 秒就要打烊了");
                //         Notify.Show($"你还有 {WorkSceneManager.WorkTimeLeft} 秒就要打烊了");
                //     }
                //     else if (WorkSceneManager.WorkTimeLeft <= 1 || !MpManager.IsConnected)
                //     {
                //         CommandScheduler.CancelInterval(NotifyWorktimeIntervalCommandID);
                //     }
                // });
            },
            timeoutSeconds: 120
        );
        MpManager.PeerList.ForEach((peer) => peer.MystiaSpriteNightInitialized = false);
    }
}