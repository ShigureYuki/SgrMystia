using GameData.RunTime.Common;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(GameData.RunTime.Common.RunTimeAlbum))]
[AutoLog]
public static partial class RunTimeAlbumPatch
{
    [HarmonyPatch(nameof(RunTimeAlbum.ChangePlayerSkin))]
    [HarmonyPrefix]
    public static bool ChangePlayerSkin_Prefix(int skinSelectionInfo)
    {
        Log.Info($"ChangePlayerSkin_Prefix called, skinSelectionInfo {skinSelectionInfo}");
        if (MpManager.IsConnectedClient)
        {
            return false;
        }
        return true;
    }
    
}
