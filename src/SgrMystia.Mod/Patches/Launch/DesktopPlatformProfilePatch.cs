
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using GamePlatform.Profiles;

namespace SgrMystia.Patch;


[HarmonyPatch(typeof(GamePlatform.Profiles.SteamPlatformProfile))]
public class SteamPlatformProfilePatch
{
    [HarmonyPatch(nameof(SteamPlatformProfile.GetActiveKeys))]
    [HarmonyPostfix]
    public static void GetActiveKeys_Postfix(Il2CppStringArray __result)
    {
        var flags = DlcPack.Core;
        foreach (var dlc in __result)
        {
            flags |= DlcStandardTable.KeyToDlc(dlc);
        }
        Log.Info($"Active DLC Flags: {flags}");
    }
}
