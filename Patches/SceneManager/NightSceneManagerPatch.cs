using Common.UI;
using HarmonyLib;
using NightScene;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(NightScene.SceneManager))]
[AutoLog]
public static partial class NightSceneManagerPatch
{
    public const string NotifyWorktimeIntervalCommandID = "NotifyWorktimeInterval";

    [HarmonyPatch(nameof(SceneManager.Start))]
    [HarmonyPostfix]
    public static void NightScene_Start_Postfix()
    {
        MpManager.OnSceneTransit(Scene.WorkScene);

        if (!MpManager.IsConnected)
        {
            return;
        }
        WorkSceneManager.Clear();
        MpManager.Initialize();
        NetAction.RemoveExecuteAfterStoryOver();
        CommandScheduler.Enqueue(
            executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
            executeInfo: $"update sprite, spawn night Character and add night time",
            execute: () =>
            {
                if (MpManager.IsConnectedClient)
                {
                    MystiaManager.StoreOriginalWorkScenePortrayal();
                    MystiaManager.UpdateCharacterSprite();
                    MystiaManager.SetWorkScenePortrayal();
                }
                var position = MystiaManager.Position;
                MpManager.PeerList.ForEach((item) => item.SpawnNightCharacter(position, true, true));
                if (!MpManager.InStory)
                {
                    MpManager.PeerList.ForEach((peer) => peer.EnableCollision(true));
                }
                PeerManager.CharacterListIgnoreCollisionWithEachOther();
                PeerManager.CharacterListIgnoreCollisionWithSelf();

                CommandScheduler.Enqueue(
                    executeWhen: () => WorkSceneManager.WorkTimeLeft > 0,
                    execute: () =>
                    {
                        NotifyAction.Send($"{MpManager.GetIdentifierCHS()} 今晚的营业时间为 {WorkSceneManager.WorkTimeLeft / 60} 分钟");
                        Notify.Show($"你今晚的营业时间为 {WorkSceneManager.WorkTimeLeft / 60} 分钟");
                    }, 
                    timeoutSeconds: 120
                );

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