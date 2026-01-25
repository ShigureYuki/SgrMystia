using Common.UI;
using DayScene;
using HarmonyLib;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(DayScene.SceneManager))]
[AutoLog]
public partial class DaySceneManagerPatch
{
    [HarmonyPatch(nameof(SceneManager.Awake))]
    [HarmonyPostfix]
    public static void Awake_Postfix()
    {
        MpManager.OnSceneTransit(Scene.DayScene);
        MpManager.Initialize();
        ResourceExManager.OnDaySceneAwake();
        PrepSceneManager.ClearPrepTable();

        if (MpManager.IsConnected)
        {
            CommandScheduler.Enqueue(
                executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                executeInfo: $"update character sprite on day scene",
                execute: () =>
                {
                    if (MpManager.IsConnectedClient)
                    {
                        MystiaManager.UpdateCharacterSprite();
                    }
                    if (!MpManager.InStory)
                    {
                        MpManager.PeerList.ForEach((peer) => peer.EnableCollision(true));
                    }
                    MpManager.PeerList.ForEach((peer) => peer.GetCharacterComponent()?.UpdateIcon(false));
                },
                timeoutSeconds: 120
            );
            MpManager.PeerList.ForEach((peer) => peer.MystiaSpriteDayInitialized = false);
        }
    }


    private static bool _skipPatchOnDayOver = false;
    public static void OnDayOver_Original()
    {
        _skipPatchOnDayOver = true;
        if (MpManager.IsConnectedClient)
        {
            GuestInviteAction.Send(GameData.RunTime.Common.StatusTracker.Instance?.InvitedGuests.ToManagedList());
        }
        Panel.CloseActivePanelsBeforeSceneTransit();
        SceneManager.Instance.OnDayOver();
        _skipPatchOnDayOver = false;
    }

    [HarmonyPatch(nameof(SceneManager.OnDayOver))]
    [HarmonyPrefix]
    public static bool OnDayOver_Prefix()
    {
        Log.LogInfo($"OnDayOver called");
        if (_skipPatchOnDayOver)
        {
            Log.LogDebug($"_skipPatchOnDayOver is true, skipping prefix");
            return true;
        }

        if (!MpManager.IsConnected)
        {
            Log.LogDebug($"Not in multiplayer session, skipping prefix");
            return true;
        }

        MystiaManager.Status.IsDayOver = true;
        Notify.ShowExternOnMainThread(TextId.MystiaReadyForWork.Get());
        ReadyAction.Send(ReadyType.DayOver);
        MpManager.DayOver(MpManager.SERVER_ID);
        return false;
    }

    public static volatile bool SwappingMap = false;
    [HarmonyPatch(nameof(SceneManager.SwapMap))]
    [HarmonyPrefix]
    public static bool SwapMap_Prefix(SceneManager __instance, string targetMapLabel, string targetMarkerName, int travelCount, ref Il2CppSystem.Action onSwapFinish)
    {
        Log.Info($"SwapMap_Prefix called, targetMapLabel {targetMapLabel}, targetMarkerName {targetMarkerName}");
        if (!MpManager.ShouldSkipAction && MystiaManager.IsDayOver) return false;
        var added = () =>
        {
            Log.Info($"SwapMap Finished");
            SwappingMap = false;
            NotifyAction.Send($"{MpManager.GetIdentifierCHS()} 前往了 {Utils.GetMapLabelNameCN(targetMapLabel)}");
            CommandScheduler.EnqueueWithNoCondition(() => MpManager.PeerList.ForEach((peer) => peer.TryAddHeightProcessor()));
            SyncAction.Send();
        };
        onSwapFinish += added;
        SwappingMap = true;
        return true;
    }

    [HarmonyPatch(nameof(SceneManager.SwapMap))]
    [HarmonyPostfix]
    public static void SwapMap_Postfix(SceneManager __instance, string targetMapLabel, string targetMarkerName, int travelCount)
    {
        Log.Debug($"SwapMap_Postfix called, targetMapLabel {targetMapLabel}, targetMarkerName {targetMarkerName}");
        MystiaManager.Status.MapLabel = targetMapLabel;
    }
}
