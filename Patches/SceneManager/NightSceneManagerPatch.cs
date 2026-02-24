using Common.UI;
using HarmonyLib;
using NightScene;
using NightScene.EventUtility;
using SgrYuki;

namespace SgrMystia;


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
        PrepSceneManager.ClearPrepTable();
        WorkSceneManager.Clear();
        QTEPannelPatch.IsPanelOpen = false;
        MpManager.Initialize();
        Network.Action.RemoveExecuteAfterStoryOver();
        CommandScheduler.Enqueue(
            executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
            executeInfo: $"update sprite, spawn night Character",
            execute: () =>
            {
                if (MpManager.IsConnectedClient)
                {
                    MystiaManager.StoreOriginalWorkScenePortrayal();
                    MystiaManager.UpdateCharacterSprite();
                    MystiaManager.SetWorkScenePortrayal();
                    EventManager.Instance?.RemoveAllRegisteredTimedBuff(EventManager.BuffType.DECORATION_FORBID_NORMAL);
                    EventManager.Instance?.RemoveAllRegisteredTimedBuff(EventManager.BuffType.DECORATION_FORBID_SPECIAL);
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
                        Notify.Show(TextId.TodayBusinessHours.Get(WorkSceneManager.WorkTimeLeft / 60));
                    },
                    timeoutSeconds: 120
                );
            },
            timeoutSeconds: 120
        );
        MpManager.PeerList.ForEach((peer) => peer.MystiaSpriteNightInitialized = false);
    }
}
