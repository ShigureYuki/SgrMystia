using GameData.Core.Collections;
using GameData.RunTime.NightSceneUtility;
using NightScene.Tiles;

using SgrMystia.Multiplayer.Messages;
using SgrMystia.Patch;

namespace SgrMystia.Multiplayer.Guests;

/// <summary>
/// 上菜槽位的显示与本端物品归属。本端从托盘放入的物品记为 Claim，确认上桌后转为 Confirmed；
/// 顾客离开时退回 Claim，主机拒绝时退回对应物品，其他情况视为已交给顾客或转给他人。
/// </summary>
public static class ServeSlots
{
    // 本端物品归属看原版实例。内容相同的两份菜可以分别属于两名玩家。
    public static bool Same(Sellable a, Sellable b) => a != null && b != null && a.Pointer == b.Pointer;

    public static void UpdateDesk(int deskCode, Sellable sellable, Sellable.SellableType type)
    {
        if (!TileManager.Instance.GuestTables.ContainsKey(deskCode)) return;
        var displayer = TileManager.Instance.GuestTables[deskCode].tableDisplayer;
        if (displayer == null) return;
        if (type == Sellable.SellableType.Food) displayer.SetFoodVisual(sellable?.Text?.Visual);
        else displayer.SetBeverageVisual(sellable?.Text?.Visual);
    }

    /// <summary>更新已打开面板上该桌的待上菜显示。canCancel 为 false 表示已确认上桌。</summary>
    public static void UpdatePanel(int deskCode, Sellable sellable, Sellable.SellableType type, bool canCancel)
    {
        var panel = WorkSceneServePannelPatch.instanceRef;
        if (panel == null || WorkSceneServePannelPatch.PanelDeskCode != deskCode) return;
        var food = type == Sellable.SellableType.Food;
        if (food) panel.willServeFood = canCancel ? sellable : null;
        else panel.willServeBeverage = canCancel ? sellable : null;
        var button = food ? panel.servFood : panel.servBev;
        var outline = food ? panel.servFoodOutline : panel.servBevOutline;
        if (sellable == null) panel.ResetServedVisualOnUI(button, outline);
        else panel.SetServedVisualOnUI(button, outline, sellable, canCancel);
    }

    /// <summary>
    /// 关闭该桌的上菜面板，不触发本地上菜。returnLocal 时退回本端放入的物品：联机为未确认的 Claim，单机为面板中的物品。
    /// </summary>
    public static void ClosePanel(int deskCode, GuestRecord guest, bool returnLocal)
    {
        if (returnLocal && guest != null) ReturnClaims(guest);
        var panel = WorkSceneServePannelPatch.instanceRef;
        if (deskCode < 0 || panel == null || WorkSceneServePannelPatch.PanelDeskCode != deskCode) return;
        if (returnLocal && guest == null && !GameSession.HasRoomPeers)
        {
            if (panel.willServeFood != null) IzakayaTray.Instance.Receive(panel.willServeFood);
            if (panel.willServeBeverage != null) IzakayaTray.Instance.Receive(panel.willServeBeverage);
        }
        panel.willServeFood = null;
        panel.willServeBeverage = null;
        Bypass.Grant(panel);
        panel.CloseExternPanel();
    }

    /// <summary>退回本端未确认的物品。</summary>
    public static void ReturnClaims(GuestRecord guest)
    {
        if (guest.ClaimFood != null) IzakayaTray.Instance.Receive(guest.ClaimFood);
        if (guest.ClaimBeverage != null) IzakayaTray.Instance.Receive(guest.ClaimBeverage);
        guest.ClaimFood = null;
        guest.ClaimBeverage = null;
    }

    /// <summary>
    /// 评价时：已上桌的本端物品视为交出，其余放入的退回。待裁定的物品只由对应订单的回执结算。
    /// </summary>
    public static void SettleOnEvaluate(GuestRecord guest, Sellable food, Sellable beverage)
    {
        if (Same(guest.ClaimFood, food)) guest.ClaimFood = null;
        if (Same(guest.ClaimBeverage, beverage)) guest.ClaimBeverage = null;
        ReturnClaims(guest);
    }

    /// <summary>他人的上菜变更以本端物品为基准（替换或取消），本端物品已转到对方托盘。</summary>
    public static void OnRemoteChange(GuestRecord guest, Sellable.SellableType type, SellableFood basedOn)
    {
        if (Same(guest.Slot(type), guest.Claim(type)) && basedOn?.Matches(guest.Claim(type)) == true) guest.SetClaim(type, null);
    }

    /// <summary>
    /// 主机拒绝本端的放入或确认：仍记在本端名下的物品退回托盘，避免重复退回。
    /// 被拒的确认属于当前订单时，撤下原版已写入本地订单（含投掷中）的该物品。
    /// </summary>
    public static void OnRejected(GuestRecord guest, Sellable.SellableType type, SellableFood item, bool confirm, int seq)
    {
        var food = type == Sellable.SellableType.Food;
        var currentOrder = seq == guest.OrderSeq;
        var order = guest.CurrentOrder;
        var delivered = food ? guest.FoodDelivered : guest.BeverageDelivered;
        Sellable owned = null;
        if (guest.PendingServes.TryGetValue((seq, food), out var pending) && item.Matches(pending))
        {
            // 放入失败会先收到放入拒绝。若仅确认被拒且房主已有结果，
            // 该物品已被另一玩家代为确认，不能再退一份。
            if (!confirm || (currentOrder && !delivered))
                owned = pending;
            guest.PendingServes.Remove((seq, food));
        }
        else if (currentOrder && !confirm && item.Matches(guest.Claim(type)))
        {
            owned = guest.Claim(type);
            guest.SetClaim(type, null);
            // 同菜可能是别人放入的。只撤下本机从托盘取走的那个实例。
            if (Same(guest.Slot(type), owned))
            {
                guest.SetSlot(type, null);
                UpdatePanel(guest.DeskCode, null, type, true);
                UpdateDesk(guest.DeskCode, order == null ? null : food ? order.ServFood : order.ServBeverage, type);
            }
        }
        if (currentOrder && confirm && order != null && !delivered)
        {
            if (food && (item.Matches(order.ServFood) || item.Matches(order.ServedFoodInAir)))
            {
                order.ServFood = null;
                order.ServedFoodInAir = null;
                UpdateDesk(guest.DeskCode, guest.Slot(type), type);
            }
            else if (!food && (item.Matches(order.ServBeverage) || item.Matches(order.ServedBeverageInAir)))
            {
                order.ServBeverage = null;
                order.ServedBeverageInAir = null;
                UpdateDesk(guest.DeskCode, guest.Slot(type), type);
            }
        }
        if (owned != null) IzakayaTray.Instance.Receive(owned);
    }
}
