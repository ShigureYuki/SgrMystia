using System;
using System.Linq;
using GameData.Core.Collections;
using HarmonyLib;
using MetaMystia.Network;
using NightScene.CookingUtility;

namespace MetaMystia;

[HarmonyPatch(typeof(NightScene.CookingUtility.CookController))]
[AutoLog]
public partial class CookControllerPatch
{

    [HarmonyPatch(nameof(CookController.SetCook))]
    [HarmonyPrefix]
    public static bool SetCook_Prefix(CookController __instance, Sellable thisResult, Recipe recipe, bool thisCouldReturnIngredients)
    {
        // Log.Debug($"SetCook_Prefix called");
        if (MpManager.IsConnected && (!MpManager.PeerList.All((peer) => peer.PeerRecipeAvailable(recipe.Id))) || !MpManager.PeerList.All((peer) => peer.PeerFoodAvailable(thisResult.id)))
        {
            var recipeName = recipe.Text?.Name;
            Notify.ShowExternOnMainThread(TextId.DLCPeerRecipeNotAvailable.Get(recipeName));
            return false;
        }
        return true;
    }


    [HarmonyPatch(nameof(CookController.SetCook))]
    [HarmonyReversePatch]
    public static void SetCook_Original(CookController __instance, Sellable thisResult, Recipe recipe, bool thisCouldReturnIngredients)
    {
        throw new NotImplementedException("It's a stub");
    }

    [HarmonyPatch(nameof(CookController.SetCook))]
    [HarmonyPostfix]
    public static void SetCook_Postfix(CookController __instance, Sellable thisResult, Recipe recipe, bool thisCouldReturnIngredients)
    {
        // Log.LogDebug($"SetCook_Postfix called for food:\n {thisResult.ToString()}\n\nrecipe:\n {recipe.ToString()}\n\nthisCouldReturnIngredients: {thisCouldReturnIngredients}");
        var gridIndex = __instance.GridIndex;
        var recipeId = recipe.Id;
        if (!MpManager.PeerList.All((peer) => peer.PeerRecipeAvailable(recipeId)))
        {
            Log.Warning($"peer recipe {recipeId} not available, will not send");
            return;
        }
        SellableFood food = SellableFood.FromSellable(thisResult);
        CookAction.Send(gridIndex, food, recipeId);
    }

    [HarmonyPatch(nameof(CookController.Extract))]
    [HarmonyReversePatch]
    public static void Extract_Original(CookController __instance, Il2CppSystem.Action<Sellable> targetAssignmentCallBack)
    {
        throw new NotImplementedException("It's a stub");
    }

    [HarmonyPatch(nameof(CookController.Extract))]
    [HarmonyPrefix]
    public static void Extract_Prefix(CookController __instance)
    {
        var gridIndex = __instance.GridIndex;
        ExtractAction.Send(gridIndex);
    }

    [HarmonyPatch(nameof(CookController.Store))]
    [HarmonyReversePatch]
    public static void Store_Original(CookController __instance, Sellable value)
    {
        throw new NotImplementedException("It's a stub");
    }

    [HarmonyPatch(nameof(CookController.Store))]
    [HarmonyPrefix]
    public static void Store_Prefix(CookController __instance, Sellable value)
    {
        var gridIndex = __instance.GridIndex;
        StoreSellableAction.Send(gridIndex, value);
    }


    [HarmonyPatch(nameof(CookController.StartCookCountDown))]
    [HarmonyReversePatch]
    public static void StartCookCountDown_Original(CookController __instance, float qteScore, bool allowInterrupt = false)
    {
        throw new NotImplementedException("It's a stub");
    }

    [HarmonyPatch(nameof(CookController.StartCookCountDown))]
    [HarmonyPrefix]
    public static void StartCookCountDown_Prefix(CookController __instance, float qteScore)
    {
        var gridIndex = __instance.GridIndex;
        QTEAction.Send(gridIndex, qteScore);
    }

}
