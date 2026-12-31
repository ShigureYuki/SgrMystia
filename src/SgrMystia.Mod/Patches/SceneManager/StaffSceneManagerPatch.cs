using HarmonyLib;

using Common.UI;
using StaffScene;

namespace SgrMystia.Patch;

[HarmonyPatch(typeof(StaffScene.SceneManager))]
public class StaffSceneManagerPatch
{
    [HarmonyPatch(nameof(SceneManager.Start))]
    [HarmonyPostfix]
    public static void StaffScene_Start_Postfix()
    {
        GameFlow.OnSceneTransit(Scene.StaffScene);
    }
}
