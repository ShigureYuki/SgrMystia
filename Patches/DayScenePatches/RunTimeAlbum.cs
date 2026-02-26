using GameData.RunTime.Common;
using HarmonyLib;
using SgrYuki.Utils;

namespace SgrMystia;

[HarmonyPatch(typeof(GameData.RunTime.Common.RunTimeAlbum))]
[AutoLog]
public static partial class RunTimeAlbumPatch
{
    [HarmonyPatch(nameof(RunTimeAlbum.ChangePlayerSkin))]
    [HarmonyPrefix]
    public static bool ChangePlayerSkin_Prefix(int skinSelectionInfo)
    {
        Log.Info($"ChangePlayerSkin_Prefix called, skinSelectionInfo {skinSelectionInfo}");
        return !MpManager.IsConnectedClient;
    }
}

