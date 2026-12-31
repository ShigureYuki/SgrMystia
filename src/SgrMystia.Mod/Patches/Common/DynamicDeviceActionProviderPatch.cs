using HarmonyLib;

using DEYU.InputHelper;

using SgrMystia.UI;

using static SgrMystia.Patch.HarmonyPrefixFlow;

namespace SgrMystia.Patch;

[HarmonyPatch(typeof(DEYU.InputHelper.DynamicDeviceActionProvider))]
public class DynamicDeviceActionProviderPatch
{
    // J/K 会切到键盘模式并隐藏游戏光标，打字时不切换。
    [HarmonyPatch(nameof(DynamicDeviceActionProvider.UpdateCurrentMouseState))]
    [HarmonyPrefix]
    public static bool UpdateCurrentMouseState_Prefix(bool isMouse)
    {
        return (InGameConsole.IsOpen || RoomMenu.BlocksInput) && !isMouse ? SkipOriginal : RunOriginal;
    }
}
