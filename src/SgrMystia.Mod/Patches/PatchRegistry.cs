using System;
using HarmonyLib;

namespace SgrMystia.Patch;

public static class PatchRegistry
{
    public static readonly Type[] Patches = [
        // Launch
        typeof(SteamPlatformProfilePatch),

        // SceneManager Patches
        typeof(MainSceneManagerPatch),
        typeof(DaySceneManagerPatch),
        typeof(NightSceneManagerPatch),
        typeof(PrepNightSceneManagerPatch),
        typeof(ResultSceneManagerPatch),
        typeof(StaffSceneManagerPatch),
        typeof(UniversalGameManagerPatch),
        typeof(EscRoomTabPatch),
        typeof(SaveManagementPatch),

        // Input Patches
        typeof(AdpPlayerInputWrapperPatch),
        typeof(DynamicDeviceActionProviderPatch),

        // DayScene Patches
        typeof(DaySceneSustainedPannelPatch),
        typeof(YuyukoExtraDialogData__c__DisplayClass4_0Patch),
        typeof(StatusTrackerPatch),
        typeof(CharacterControllerInputGeneratorComponentPatch),
        typeof(DayScenePlayerInputPatch),
        typeof(NoteBookProfilePannelPatch),
        typeof(DaySceneShopPannelPatch),

        // PrepScene Patches
        typeof(IzakayaConfigPannelPatch),
        typeof(IzakayaConfigurePatch),
        typeof(IzakayaSelectorPanelPatch),

        // WorkScene Patches
        typeof(CookControllerPatch),
        typeof(CookSystemManagerPatch),
        typeof(SellablePatch),
        typeof(GuestsManagerPatch),
        typeof(GuestGroupControllerPatch),
        typeof(WorkSceneServePannelPatch),
        typeof(WorkSceneStoragePannelPatch),
        typeof(QTERewardManagerPatch),
        typeof(NightSceneEventManagerPatch),

        // 幽幽子挑战专用补丁
        typeof(YuyukoTimedNegativeSpellPatch),
        typeof(YuyukoPhase2GuestSpawnPatch),
        typeof(YuyukoChallengeContextPatch),
        typeof(YuyukoBossDataPatch),
        typeof(YuyukoMainLoopPatch),
        typeof(YuyukoTimingPatch),
        typeof(YuyukoPhase3GuestSpawnPatch),
        typeof(YuyukoLockCookersPatch),
        typeof(YuyukoRetakeContextPatch),
        typeof(NightSceneDirectorPatch),
        typeof(YuyukoOnFailPatch),
        typeof(IncomeControllerYuyukoPatch),

        typeof(WorkSceneSustainedPannelPatch),
        typeof(MystiaQTEBuffRewardPatch),
        typeof(GameTimeManagerPatch),
        typeof(WorkSceneCookingSelectionPannel__c__DisplayClass79_0Patch),
        typeof(UIManagerPatch),
        typeof(GuestsManager__c__DisplayClass174_0Patch),
        typeof(SpecialGuestsControllerPatch),
        typeof(NormalGuestsControllerPatch),

        typeof(RunTimeSchedulerPatch),

        typeof(DataBaseCharacterPatch),
        typeof(TrialDurationPatch),
        typeof(CollectablePatch),
        typeof(GuideMapControllerPatch),
    ];

    public static bool AllPatched => PatchedException == null;
    public static Exception PatchedException { get; set; }

    public static void ApplyAll(Harmony harmony)
    {
        Log.Info($"Patching {Patches.Length} modules...");
        for (int i = 0; i < Patches.Length; i++)
        {
            var patch = Patches[i];
            try
            {
                harmony.PatchAll(patch);
                Log.Info($"  [{i + 1}/{Patches.Length}] {patch.Name} OK");
            }
            catch (Exception ex)
            {
                Log.Fatal($"  [{i + 1}/{Patches.Length}] {patch.Name} FAILED: {ex}");
                PatchedException = ex;
            }
        }
    }
}
