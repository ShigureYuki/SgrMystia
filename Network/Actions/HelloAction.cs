using System.Collections.Generic;
using Common.UI;
using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
public partial class GameInfo
{
    public string MachineId;
    public string ModVersion;
    public string GameVersion;
    public Scene CurrentGameScene;

    public List<string> ActiveDLCLabel;
    public HashSet<int> DLCRecipes;
    public HashSet<int> DLCCookers;
    public HashSet<int> DLCFoods;
    public HashSet<int> DLCBeverages;
    public HashSet<int> DLCNormalGuests;
    public HashSet<int> DLCSpecialGuests;

    public PlayerCharacter.Type PlayerCharaterType;

    public GameInfo()
    {
        MachineId = MpManager.PlayerId;
        ModVersion = MyPluginInfo.PLUGIN_VERSION;
        GameVersion = MpManager.GameVersion;
        CurrentGameScene = MpManager.LocalScene;

        ActiveDLCLabel = MpManager.ActiveDLCLabel;
        DLCRecipes = DLCManager.Recipes;
        DLCCookers = DLCManager.Cookers;
        DLCFoods = DLCManager.Foods;
        DLCBeverages = DLCManager.Beverages;
        DLCNormalGuests = DLCManager.NormalGuests;
        DLCSpecialGuests = DLCManager.SpecialGuests;

        PlayerCharaterType = MpManager.CharacterType;
    }

    public static GameInfo FromPeerManager(PeerManager p)
    {
        return new GameInfo
        {
            MachineId = p.MachineId,
            ModVersion = MyPluginInfo.PLUGIN_VERSION,
            GameVersion = MpManager.GameVersion,
            CurrentGameScene = p.Scene,

            ActiveDLCLabel = p.ActiveDLCLabel,
            DLCRecipes = p.Recipes,
            DLCCookers = p.Cookers,
            DLCFoods = p.Foods,
            DLCBeverages = p.Beverages,
            DLCNormalGuests = p.NormalGuests,
            DLCSpecialGuests = p.SpecialGuests,

            PlayerCharaterType = p.CharacterType,
        };
    }
}

[MemoryPackable]
[AutoLog]
// Only send by client
public partial class HelloAction : NetAction
{
    public override ActionType Type => ActionType.HELLO;

    /// <summary>
    /// 是否为重连
    /// </summary>
    public bool IsReconnect { get; set; }

    /// <summary>
    /// 重连时才填写
    /// </summary>
    public long ClientId { get; set; }
    public System.Guid ReconnectToken { get; set; }
    
    public PlayerCharacter.Type DesiredCharacter { get; set; } = PlayerCharacter.Type.Kyouko;

    public GameInfo Info;

    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Message, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Message, false, prefix);

    public override void OnReceivedDerived() { }

    public bool SessionEstablished(out PeerManager peer)
    {
        peer = null;
        if (Info.ModVersion != MyPluginInfo.PLUGIN_VERSION)
        {
            Log.LogError($"Mod version mismatch! Local: {MyPluginInfo.PLUGIN_VERSION}, Remote: {Info.ModVersion}");
            Notify.ShowOnMainThread("Mod 版本不匹配，连接已断开！");
            return false;
        }

        if (Info.GameVersion != MpManager.GameVersion)
        {
            Log.LogError($"Game version mismatch! Local: {MpManager.GameVersion}, Remote: {Info.GameVersion}");
            Notify.ShowOnMainThread("游戏版本不匹配，连接已断开！");
            return false;
        }

        var bothInDay = Info.CurrentGameScene == Scene.DayScene && MpManager.LocalScene == Scene.DayScene;
        var bothInMain = Info.CurrentGameScene == Scene.MainScene && MpManager.LocalScene == Scene.MainScene;
        if (!bothInDay && !bothInMain)
        {
            Log.LogError($"Scene mismatch! Local: {MpManager.LocalScene}, Remote: {Info.CurrentGameScene}");
            Notify.ShowOnMainThread("有玩家不处于白天或主界面，连接已断开");
            return false;
        }

        DesiredCharacter = MpManager.PeerCharacterAvailable(DesiredCharacter) ? DesiredCharacter : MpManager.GetPeerAvailableCharacter();
        peer = new PeerManager(DesiredCharacter)
        {
            MachineId = Info.MachineId,
            ActiveDLCLabel = Info.ActiveDLCLabel ?? [],
            Recipes = Info.DLCRecipes ?? [],
            Cookers = Info.DLCCookers ?? [],
            Foods = Info.DLCFoods ?? [],
            Beverages = Info.DLCBeverages ?? [],
            NormalGuests = Info.DLCNormalGuests ?? [],
            SpecialGuests = Info.DLCSpecialGuests ?? []
        };
        return true;
    }

    public HelloAction()
    {
        Info = new GameInfo();
    }
}
