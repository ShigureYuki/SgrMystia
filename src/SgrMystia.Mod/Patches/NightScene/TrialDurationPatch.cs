using GameData.Profile;
using HarmonyLib;
using SgrMystia.Multiplayer;

namespace SgrMystia.Patch;

[HarmonyPatch(typeof(GeneralTrialChallengeBossData))]
public static class TrialDurationPatch
{
    private static GeneralTrialChallengeBossData active;
    private static int original;

    [HarmonyPatch(nameof(GeneralTrialChallengeBossData.MainChallengeLoopAsync))]
    [HarmonyPrefix]
    public static void StartRound(GeneralTrialChallengeBossData __instance)
    {
        Restore();
        if (!GameSession.HasRoomPeers) return;
        active = __instance;
        original = active.singleRoundDuration;
        active.singleRoundDuration = original * 2;
    }

    internal static void Restore()
    {
        if (active != null) active.singleRoundDuration = original;
        active = null;
    }
}
