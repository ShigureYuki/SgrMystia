using MemoryPack;

using GameData.Core.Collections;

using SgrMystia.Multiplayer.Guests;

namespace SgrMystia.Multiplayer.Messages;

/// <summary>主机 → 操作者：放入或确认被拒绝，所列物品退回操作者托盘。</summary>
[MemoryPackable]
public partial class ServeRejectMessage : MultiplayerMessage
{
    public int RuntimeId { get; set; }
    public int OrderSeq { get; set; }
    /// <summary>被拒的是确认上桌；否则是放入。</summary>
    public bool Confirm { get; set; }
    public SellableFood Food { get; set; }
    public SellableFood Beverage { get; set; }

    [RequireHostSender]
    [ClientOnlyReceive]
    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        var guest = GuestRegistry.Current.Find(RuntimeId);
        if (guest == null) return;
        if (Food != null) ServeSlots.OnRejected(guest, Sellable.SellableType.Food, Food, Confirm, OrderSeq);
        if (Beverage != null) ServeSlots.OnRejected(guest, Sellable.SellableType.Beverage, Beverage, Confirm, OrderSeq);
    }

    public static void Send(int uid, int runtimeId, int orderSeq, bool confirm, SellableFood food, SellableFood beverage) =>
        new ServeRejectMessage
        {
            RuntimeId = runtimeId,
            OrderSeq = orderSeq,
            Confirm = confirm,
            Food = food,
            Beverage = beverage,
            WireTargetUid = uid,
        }.Enqueue();
}
