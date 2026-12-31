using System;

using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine.UI;

using SgrMystia.Patch;
using SgrMystia.UI;
using SgrYuki;

namespace SgrMystia;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    public static Plugin Instance;
    public static string GameVersion => Common.LoadingSceneManager.VersionData;
    public static string TargetGameVersion => TmiBuildInfo.TargetGameVersion;
    public readonly static string ModVersion = MyPluginInfo.PLUGIN_VERSION;
    public static string ProtocolVersion => Network.Versions.Current.Protocol.ToString();

#if DEBUG
    public static TraceLog tl = new TraceLog();
#endif

    public static bool AllPatched => PatchRegistry.AllPatched;

    public Plugin()
    {
        Instance = this;
    }

    public override void Load()
    {
        ConfigManager.InitConfigs();
        L10n.Initialize();
        MystiaLib.Bootstrap.Initialize();
        Hotkeys.Register();

        if (ConfigManager.Debug.Value)
        {
            SgrMystia.Log.Warning("SgrMystia Debug mode is enabled.");
            InGameConsole.LogToConsole("<color=#FFAA44>SgrMystia 调试模式已启用</color>");
        }

        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
        }
        catch { }
        SgrMystia.Log.Info($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<PluginHost>();
            SgrMystia.Log.Info("Registered C# types in Il2Cpp");
        }
        catch (Exception ex)
        {
            SgrMystia.Log.Error($"Failed to register Il2Cpp type: {ex}");
        }

        SgrMystia.Log.Info(SgrMystia.UI.MultiplayerStatus.DebugText);

        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        harmony.PatchAll(typeof(BootstrapPatch));

        PatchRegistry.ApplyAll(harmony);

        Multiplayer.Messages.MultiplayerMessage.RegisterAllFormatter();
    }

    public bool IsRemoteSimulation => !GameFlow.ShouldSkipAction && Multiplayer.GameSession.IsRoomClient;
    // 伙伴或扩展自动上酒也要尊重玩家已占的酒水槽，并在落桌时同步半单。
    public bool CanAutoServeBeverage(NightScene.GuestManagementUtility.GuestGroupController controller)
    {
        if (GameFlow.ShouldSkipAction) return true;
        var guest = Multiplayer.Guests.GuestRegistry.Of(controller);
        return guest == null || (guest.State == Multiplayer.Guests.GuestPhase.WaitingServe
            && guest.WillServeBeverage == null && guest.ClaimBeverage == null);
    }

    public void ConfirmAutoBeverage(NightScene.GuestManagementUtility.GuestGroupController controller)
    {
        if (GameFlow.ShouldSkipAction || !Multiplayer.GameSession.IsRoomHost) return;
        var beverage = Multiplayer.Guests.GuestRegistry.Of(controller)?.CurrentOrder?.ServBeverage;
        if (beverage != null) Multiplayer.Messages.ConfirmServeMessage.Local(controller, null, beverage, automatic: true);
    }

    public int ServeDesk => Patch.WorkSceneServePannelPatch.PanelDeskCode;
    public NightScene.UI.CookingUtility.WorkSceneStoragePannel StoragePanel => Patch.WorkSceneStoragePannelPatch.instanceRef;
    public void AddDLCItem(int id) => DLCManager.AddDLCItem(id);
    public void AddDLCIngredient(int id) => DLCManager.AddDLCIngredient(id);
    public void AddContentPackage(string label) => DLCManager.AddContentPackage(label);
    public void SetClothingIds(int[] ids) => DLCManager.SetClothingIds(ids);
    public void AddDLCRecipe(int id) => DLCManager.AddDLCRecipe(id);
    public void AddDLCCooker(int id) => DLCManager.AddDLCCooker(id);
    public void AddDLCFoods(int id) => DLCManager.AddDLCFoods(id);
    public void AddDLCBeverages(int id) => DLCManager.AddDLCBeverages(id);
    public void AddDLCNormalGuests(int id) => DLCManager.AddDLCNormalGuests(id);
    public void AddDLCSpecialGuests(int id) => DLCManager.AddDLCSpecialGuests(id);
    public void AddDLCCollectables(string id) => DLCManager.AddDLCCollectables(id);
    public bool IsDLCInitialized => DLCManager.IsInitialized;

    [HarmonyPatch(typeof(UnityEngine.UI.CanvasScaler))]
    class BootstrapPatch
    {
        [HarmonyPatch(nameof(CanvasScaler.Handle))]
        [HarmonyPostfix]
        static void Handle()
        {
            if (PluginHost.Instance == null)
            {
                SgrMystia.Log.Info("Creating PluginHost");
                try
                {
                    PluginHost.Create("SgrMystiaHost");
                    if (PluginHost.Instance != null)
                    {
                        SgrMystia.Log.Message("PluginHost created");
                    }
                }
                catch (Exception e)
                {
                    SgrMystia.Log.Error($"Failed to create PluginHost: {e}");
                }
            }
        }
    }
}
