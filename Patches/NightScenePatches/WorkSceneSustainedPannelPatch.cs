using HarmonyLib;
using Il2CppSystem.Linq;
using NightScene.UI;
using SgrYuki.Utils;

namespace MetaMystia;

[HarmonyPatch(typeof(NightScene.UI.WorkSceneSustainedPannel))]
[AutoLog]
public partial class WorkSceneSustainedPannelPatch
{
    [HarmonyPatch(nameof(WorkSceneSustainedPannel.OpenCookingSelectionPannel))]
    [HarmonyPrefix]
    public static void OpenCookingSelectionPannel_Prefix(ref NightScene.CookingUtility.CookController cookController, float setIngredientFieldAlpha, float setRecipeFieldAlpha)
    {
        if (Spell_Koakuma.CheckNegativeBuff())
        {
            var filter = (NightScene.CookingUtility.CookController c) => c.Cooker.Type != GameData.Core.Collections.Cooker.CookerType.Empty;
            var newCookController = NightScene.CookingUtility.CookSystemManager.Instance.AllCookerControllers.Where(filter).GetRandomOne();
            Log.InfoCaller($"randomized {cookController?.Cooker?.Text?.Name} to {newCookController?.Cooker?.Text?.Name}");
            cookController = newCookController;
        }
    }
}
