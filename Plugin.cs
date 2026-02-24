using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using SgrYuki;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SgrMystia;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    public static Plugin Instance;
    public Action<Scene, LoadSceneMode> LoadAction;

    public static ConfigEntry<bool> ConfigDebug;

    public static Type[] ToBePatched = [
        // SceneManager Patches
        typeof(MainSceneManagerPatch),
        typeof(DaySceneManagerPatch),
        typeof(NightSceneManagerPatch),
        typeof(PrepNightSceneManagerPatch),
        typeof(ResultSceneManagerPatch),
        typeof(StaffSceneManagerPatch),
        typeof(UniversalGameManagerPatch),
        typeof(ReceivedObjectDisplayerControllerPatch),

        // DayScene Patches
        typeof(DaySceneUtilityPatch),
        typeof(RunTimeAlbumPatch),
        typeof(StatusTrackerPatch),
        typeof(CharacterControllerUnitPatch),
        typeof(CharacterInputPatch),
        typeof(DayScenePlayerInputPatch),
        typeof(GuideMapControllerPatch),
        // typeof(RunTimeSchedulerPatch),

        // PrepScene Patches
        typeof(IzakayaConfigPannelPatch),
        typeof(IzakayaConfigurePatch),
        typeof(IzakayaSelectorPanelPatch),

        // WorkScene Patches
        typeof(CookControllerPatch),
        typeof(SellablePatch),
        // typeof(CookerPatch),
        // typeof(CookSystemManagerGetCookerPatch),
        typeof(GuestsManagerPatch),
        typeof(GuestGroupControllerPatch),
        typeof(WorkSceneServePannelPatch),
        typeof(WorkSceneStoragePannelPatch),
        typeof(WorkSceneCookingSelectionPannelPatch),
        typeof(WorkSceneTrayPannelPatch),
        typeof(QTEPannelPatch),
        typeof(QTERewardManagerPatch),
        typeof(NightSceneEventManagerPatch),
        typeof(MystiaQTEBuffRewardPatch),
        typeof(GameTimeManagerPatch),
        typeof(NightScene_SceneManager__c__DisplayClass62_0_Patch),
        typeof(DataBaseNightPatch),
        typeof(SpecialGuestsControllerPatch),
        typeof(WorkSceneSustainedPannelPatch),
        typeof(PartnerCookBehaviourPatch),
        typeof(PartnerWaitressBehaviourPatch),

        // ResourceEx Patches
        typeof(DataBaseCharacterPatch),
    ];

    public static bool AllPatched => PatchedException == null;
    public static Exception PatchedException = null;

    public Plugin()
    {
        Instance = this;
    }

    private void InitConfigs()
    {
        ConfigDebug = Config.Bind("General", "Debug", false, "Enable debug features and hotkeys\n启用调试功能和热键");
    }

    public override void Load()
    {
        InitConfigs();

        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
        }
        catch { }
        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<PluginManager>();

            // ClassInjector.RegisterTypeInIl2Cpp<Spell_Daiyousei>();
            // ClassInjector.RegisterTypeInIl2Cpp<Spell_Koakuma>();
            Log.LogInfo("Registered C# Types in Il2Cpp");
        }
        catch (Exception ex)
        {
            Log.LogError($"FAILED to Register Il2Cpp Type! {ex.Message}");
        }

        Log.LogInfo(MpManager.DebugText);

        try
        {
            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);

            var originalHandle = AccessTools.Method(typeof(CanvasScaler), "Handle");
            var postHandle = AccessTools.Method(typeof(BootstrapPatch), "Handle");
            harmony.Patch(originalHandle, postfix: new HarmonyMethod(postHandle));

            foreach (var patch in ToBePatched)
            {
                harmony.PatchAll(patch);
                Log.LogInfo($"Applied {patch.Name}");
            }

            NativeDllExtractor.Extract("SgrMystia.Patches.Native.Runtime.MinHook.x64.dll", MinHook.DLLFilename);
            new MinHook_SpawnNormalGuestGroup().Install();
            // new MinHook_IAssetHandle_AssetGetter().Install();

            // ShigureYuki.DebugClassPatcher.PatchAllInnerClass(ref harmony, typeof(ShigureYuki.DebugConsolePatch));
            Network.Action.RegisterAllFormatter();

        }
        catch (Exception ex)
        {
            Log.LogFatal($"FAILED to Apply Hooks! {ex.Message}");
            PatchedException = ex;
        }
    }

    public static void OnEnterMainScene()
    {
        DLCManager.Initialize();
        MetricsReporter.OnEnterMainScene();
        Instance?.Log.LogInfo(MpManager.DebugText);
    }

    public void AddDLCRecipe(int id) => DLCManager.AddDLCRecipe(id);
    public void AddDLCCooker(int id) => DLCManager.AddDLCCooker(id);
    public void AddDLCFoods(int id) => DLCManager.AddDLCFoods(id);
    public void AddDLCBeverages(int id) => DLCManager.AddDLCBeverages(id);
    public void AddDLCNormalGuests(int id) => DLCManager.AddDLCNormalGuests(id);
    public void AddDLCSpecialGuests(int id) => DLCManager.AddDLCSpecialGuests(id);
    public void AddDLCCollectables(string id) => DLCManager.AddDLCCollectables(id);
    public bool IsDLCInitialized => DLCManager.IsInitialized;

    class BootstrapPatch
    {
        [HarmonyPostfix]
        static void Handle()
        {
            if (PluginManager.Instance == null)
            {
                Instance.Log.LogMessage("Bootstrapping Trainer...");
                try
                {
                    PluginManager.Create("PluginManager");
                    if (PluginManager.Instance != null)
                    {
                        Instance.Log.LogMessage("Trainer Bootstrapped!");
                    }
                }
                catch (Exception e)
                {
                    Instance.Log.LogMessage($"ERROR Bootstrapping Trainer: {e.Message}");
                }
            }
        }
    }
}
