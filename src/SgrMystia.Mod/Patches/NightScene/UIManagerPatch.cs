using HarmonyLib;

using NightScene.UI;

namespace SgrMystia.Patch;


[HarmonyPatch(typeof(NightScene.UI.UIManager))]
public class UIManagerPatch
{
    [HarmonyPatch(nameof(UIManager.Initialize))]
    [HarmonyPostfix]
    public static void Initialize_Postfix(UIManager __instance)
    {
        PlayerManager.RefreshPortrait(true);
    }
}
