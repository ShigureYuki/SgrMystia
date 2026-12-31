using MemoryPack;

using GameData.Core.Collections;
using GameData.RunTime.Common;
using NightScene.GuestManagementUtility;
using NightScene.PartnerUtility;

using SgrMystia.Multiplayer.Guests;

namespace SgrMystia.Multiplayer.Messages;

/// <summary>
/// 关闭上菜面板时确认上桌。操作者本地已由原版写入订单；主机逐槽裁定，接受的部分广播，拒绝的部分回复操作者退回托盘。
/// 订单上齐后主机发起评价。
/// </summary>
[MemoryPackable]
public partial class ConfirmServeMessage : MultiplayerMessage, IGuestEvent
{
    public int ActorUid { get; set; }
    public int RuntimeId { get; set; }
    public int OrderSeq { get; set; }
    public SellableFood Food { get; set; }
    public SellableFood Beverage { get; set; }

    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        if (GameSession.IsRoomHost) Arbitrate();
        else
        {
            // 房主的确认也会发回操作者。记账独立于动画队列，快照重放 Apply 不记第二次。
            RecordConsumption();
            if (ActorUid == PlayerManager.Local.Uid)
            {
                var guest = GuestRegistry.Current.Find(RuntimeId);
                if (guest == null) return;
                if (Food != null) guest.PendingServes.Remove((OrderSeq, true));
                if (Beverage != null) guest.PendingServes.Remove((OrderSeq, false));
                if (guest.OrderSeq != OrderSeq) return;
                guest.FoodDelivered |= Food != null;
                guest.BeverageDelivered |= Beverage != null;
            }
            else GuestRegistry.Current.Post(this);
        }
    }

    private void RecordConsumption()
    {
        var accepted = Scopes.Scene.Get<ServingHistory>().Confirm(RuntimeId, OrderSeq, ActorUid, Food?.Id, Beverage?.Id);
        var tracker = StatusTracker.Instance;
        if (accepted.Food is int food) tracker.bussinessFoodConsumes.Add(food);
        if (accepted.Beverage is int beverage) tracker.bussinessBeverageConsumes.Add(beverage);
    }

    public bool Apply(GuestRecord guest, bool force)
    {
        if (OrderSeq > guest.OrderSeq) return force && guest.Track != GuestTrack.Scripted;
        if (!guest.CanServe(OrderSeq)) return true;
        var order = guest.CurrentOrder;
        if (order == null) return true;
        Serve(guest, order, Food, Sellable.SellableType.Food);
        Serve(guest, order, Beverage, Sellable.SellableType.Beverage);
        if (order.IsFullfilled) ServeSlots.ClosePanel(guest.DeskCode, guest, returnLocal: true);
        return true;
    }

    private static void Serve(GuestRecord guest, GuestsManager.OrderBase order, SellableFood wire, Sellable.SellableType type)
    {
        if (wire == null) return;
        bool food = type == Sellable.SellableType.Food;
        var existing = food ? order.ServFood ?? order.ServedFoodInAir : order.ServBeverage ?? order.ServedBeverageInAir;
        var item = wire.Resolve(guest.Slot(type) ?? existing);
        if (food)
        {
            order.ServedFoodInAir = null;
            order.ServFood = item;
            guest.FoodDelivered = true;
        }
        else
        {
            order.ServedBeverageInAir = null;
            order.ServBeverage = item;
            guest.BeverageDelivered = true;
        }
        // 原版玩家投掷时就会通知伙伴停止送同一槽。快照和本地投掷已有通知。
        if (existing == null)
            PartnerManager.Instance?.OnOrderBaseStatusUpdate(order, food
                ? PartnerManager.OrderChangeContext.FoodDelivered
                : PartnerManager.OrderChangeContext.BeverageDelivered, -1);
        guest.SetSlot(type, null);
        if (ServeSlots.Same(guest.Claim(type), item)) guest.SetClaim(type, null);
        ServeSlots.UpdateDesk(guest.DeskCode, item, type);
        ServeSlots.UpdatePanel(guest.DeskCode, item, type, canCancel: false);
    }

    private void Arbitrate()
    {
        var guest = GuestRegistry.Current.Find(RuntimeId);
        var order = guest?.CurrentOrder;
        bool open = guest != null && order != null && guest.CanServe(OrderSeq);
        // 只比较消息内容，确认时沿用已经放入槽位的原版对象。
        bool acceptFood = open && order.ServFood == null && order.ServedFoodInAir == null
            && Food?.Matches(guest.WillServeFood) == true;
        bool acceptBeverage = open && order.ServBeverage == null && order.ServedBeverageInAir == null
            && Beverage?.Matches(guest.WillServeBeverage) == true;
        var rejectFood = acceptFood ? null : Food;
        var rejectBeverage = acceptBeverage ? null : Beverage;
        if (rejectFood != null || rejectBeverage != null)
        {
            Log.Warning($"Confirm #{RuntimeId}/{OrderSeq} from {SenderUid} rejected: food={rejectFood?.Id}, beverage={rejectBeverage?.Id}");
            ServeRejectMessage.Send(SenderUid, RuntimeId, OrderSeq, true, rejectFood, rejectBeverage);
        }
        if (!acceptFood && !acceptBeverage) return;
        if (acceptFood) Serve(guest, order, Food, Sellable.SellableType.Food);
        if (acceptBeverage) Serve(guest, order, Beverage, Sellable.SellableType.Beverage);
        var accepted = new ConfirmServeMessage
        {
            RuntimeId = RuntimeId,
            OrderSeq = OrderSeq,
            Food = acceptFood ? Food : null,
            Beverage = acceptBeverage ? Beverage : null,
            ActorUid = SenderUid,
        };
        accepted.RecordConsumption();
        accepted.Enqueue();
        if (!order.IsFullfilled) return;
        ServeSlots.ClosePanel(guest.DeskCode, guest, returnLocal: true);
        if (guest.Track == GuestTrack.Scripted) YuyukoGuestSync.EvaluateConfirmed();
        else GuestsManager.Instance.EvaluateOrder(guest.Controller, false, null);
    }

    /// <summary>
    /// 本端关闭面板确认上桌，原版已写入本地订单。确认的是本端放入的物品时转为待主机结果；
    /// 否则本端放入的物品仍在等主机拒绝，保留以便退回。
    /// </summary>
    public static bool Local(GuestGroupController controller, Sellable food, Sellable beverage, bool automatic = false)
    {
        var guest = GuestRegistry.Of(controller);
        if (guest == null || guest.State != GuestPhase.WaitingServe || (food == null && beverage == null)) return false;
        if (food != null)
        {
            if (ServeSlots.Same(guest.ClaimFood, food))
            {
                if (GameSession.IsRoomClient) guest.PendingServes[(guest.OrderSeq, true)] = guest.ClaimFood;
                guest.ClaimFood = null;
            }
            guest.WillServeFood = null;
        }
        if (beverage != null)
        {
            if (ServeSlots.Same(guest.ClaimBeverage, beverage))
            {
                if (GameSession.IsRoomClient) guest.PendingServes[(guest.OrderSeq, false)] = guest.ClaimBeverage;
                guest.ClaimBeverage = null;
            }
            guest.WillServeBeverage = null;
        }
        new ConfirmServeMessage
        {
            RuntimeId = guest.RuntimeId,
            OrderSeq = guest.OrderSeq,
            Food = SellableFood.FromSellable(food),
            Beverage = SellableFood.FromSellable(beverage),
            ActorUid = automatic ? 0 : PlayerManager.Local.Uid,
        }.Enqueue();
        return true;
    }
}
