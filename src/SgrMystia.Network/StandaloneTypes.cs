#if STANDALONE_SERVER
// Protocol 2 uses the Int32 values of the game's scene and skin enums.
// Keep this server-only subset in sync with RELEASE 4.4.0e.
namespace Common.UI
{
    public enum Scene : int
    {
        DayScene = 0, MainScene = 1, LoadScene = 2, IzakayaPrepScene = 3,
        WorkScene = 4, ResultScene = 5, StaffScene = 6, EmptyScene = 7
    }
}

namespace GameData.Core.Collections.CharacterUtility
{
    public static class CharacterSkinSets
    {
        public enum SelectedType : int { Default = 0, Explicit = 1, DLC = 2 }
    }
}
#endif
