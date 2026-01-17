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
