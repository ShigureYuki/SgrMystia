using GameData.RunTime.DaySceneUtility.Collection;
using HarmonyLib;
using SgrMystia.Multiplayer;
using SgrMystia.Multiplayer.Messages;

namespace SgrMystia.Patch;

[HarmonyPatch(typeof(TrackedCollectable))]
public static class CollectablePatch
{
    [HarmonyPatch(nameof(TrackedCollectable.Collect))]
    [HarmonyPostfix]
    public static void Collected(TrackedCollectable __instance)
    {
        if (GameSession.HasRoomPeers && GameFlow.LocalScene == Common.UI.Scene.DayScene)
            CollectMessage.Send(__instance.key);
    }

    [HarmonyPatch(nameof(TrackedCollectable.Collect))]
    [HarmonyReversePatch]
    public static void Replay(TrackedCollectable __instance) => throw new System.NotImplementedException();
}
