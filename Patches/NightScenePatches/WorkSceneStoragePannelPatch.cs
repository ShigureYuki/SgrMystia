using System.Linq;
using GameData.Core.Collections;
using HarmonyLib;
using MetaMystia.Network;
using NightScene.UI.CookingUtility;
using SgrYuki.Utils;

namespace MetaMystia;


[HarmonyPatch(typeof(NightScene.UI.CookingUtility.WorkSceneStoragePannel))]
[AutoLog]
public partial class WorkSceneStoragePannelPatch
{
    public static WorkSceneStoragePannel instanceRef = null;

    [HarmonyPatch(nameof(WorkSceneStoragePannel.OnPanelOpen))]
    [HarmonyPostfix]
    public static void OnPanelOpen_Postfix(WorkSceneStoragePannel __instance)
    {
        instanceRef = __instance;
    }

    [HarmonyPatch(nameof(WorkSceneStoragePannel.OnPanelClose))]
    [HarmonyPrefix]
    public static void OnPanelClose_Prefix()
    {
        instanceRef = null;
    }


    [HarmonyPatch(nameof(WorkSceneStoragePannel.Extract))]
    [HarmonyPrefix]
    public static bool OnExtract_Prefix(Sellable toExtract)
    {
        Log.InfoCaller($"{toExtract?.id}, {toExtract?.Text?.Name}");
        if (toExtract.type == Sellable.SellableType.Beverage)
        {
            if (MpManager.IsConnected && !MpManager.PeerList.All((peer) => peer.PeerBeverageAvailable(toExtract.id)))
            {
                var name = toExtract.Text?.Name;
                Notify.ShowExternOnMainThread(TextId.DLCPeerBeverageNotAvailable.Get(name));
                return false;
            }
        }
        else if (toExtract.type == Sellable.SellableType.Food)
        {
            if (MpManager.IsConnected && !MpManager.PeerList.All((peer) => peer.PeerFoodAvailable(toExtract.id)))
            {
                var name = toExtract.Text?.Name;
                Notify.ShowExternOnMainThread(TextId.DLCPeerFoodNotAvailable.Get(name));
                return false;
            }
            SellableFood food = SellableFood.FromSellable(toExtract);
            ExtractFoodAction.Send(food);
        }
        return true;
    }

    [HarmonyPatch(nameof(WorkSceneStoragePannel.OpenFilterPanel))]
    [HarmonyPrefix]
    public static bool OpenFilterPanel_Prefix(WorkSceneStoragePannel __instance)
    {
        return !Spell_Koakuma.CheckNegativeBuff();
    }

    [HarmonyPatch(nameof(WorkSceneStoragePannel.UpdateBevField))]
    [HarmonyPostfix]
    public static void UpdateBevField_Postfix(ref WorkSceneStoragePannel __instance)
    {
        if (Spell_Koakuma.CheckNegativeBuff())
        {
            __instance.m_Beverages.Shuffle();
            Log.InfoCaller($"shuffled Beverages");
        }
    }
}
