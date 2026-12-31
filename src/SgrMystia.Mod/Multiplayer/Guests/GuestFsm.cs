using static SgrMystia.Multiplayer.Guests.GuestPhase;

namespace SgrMystia.Multiplayer.Guests;

public enum GuestTrack { Replicated, Scripted }

// GuestSnapshotMessage 直接传输此枚举，保持原版顺序和底层类型。
public enum GuestPhase
{
    Constructed,    // 已生成，尚未入座或排队
    Queued,
    Seating,        // 已分配桌位，正在走向座位
    Seated,         // 已到座，等待首单
    WaitingServe,
    Evaluating,     // 已评价，正在吃
    Eaten,          // 吃完，进入续单判定
    Leaving,        // 等待离场（点单失败或本地离桌被截住）
    Left,
    Manual,         // 脚本顾客空闲，由剧情驱动
}

/// <summary>
/// 联机状态机。转换只依赖同步阶段和订单身份，不访问 Unity 对象或调用消息队列。
/// 每次转换只由一个业务事件提交，原版回调、重放与快照共用同一条规则。
/// </summary>
public sealed partial class GuestRecord
{
    public GuestTrack Track { get; init; }
    public bool Replica { get; init; }
    public GuestPhase State { get; private set; } = Constructed;
    public int OrderSeq { get; private set; }

    public bool IsLeft => State == Left;
    public bool IsSeated => State is Seating or Seated or WaitingServe or Evaluating or Eaten or Leaving or Manual;

    internal bool CanSeat => Track == GuestTrack.Replicated && State is Constructed or Queued;
    internal bool CanQueue => Track == GuestTrack.Replicated && State == Constructed;
    // 房主确认与本机预先写入订单是两回事。拒绝只可撤销后者。
    internal bool FoodDelivered { get; set; }
    internal bool BeverageDelivered { get; set; }

    internal bool CanServe(int seq) => State == WaitingServe && seq == OrderSeq;

    // 重复回调和迟到的事件都不能重新打开已结束的阶段。
    internal bool Queue() => CanQueue && Enter(Queued);
    internal bool Seat() => CanSeat && Enter(Seating);
    internal bool Arrive() => State == Seating && Enter(Seated);
    internal bool Evaluate(int seq) => CanServe(seq) && Enter(Evaluating);
    internal bool FinishEating() => Track == GuestTrack.Replicated && State == Evaluating && Enter(Eaten);
    internal bool AwaitDeparture() => Replica && State is Evaluating or Eaten
        && Track == GuestTrack.Replicated && Enter(Leaving);
    // 房主连发续单和离场时，客机还可能在吃上一单。活跃阶段不能提前切单；
    // 离场越过队列时只保留已收到的最新序号，不重放点单、扣款或评价。
    private int announcedOrder;
    internal void ObserveOrder(int seq)
    {
        if (!Replica || Track != GuestTrack.Replicated || seq <= announcedOrder) return;
        announcedOrder = seq;
        if (IsLeft && seq > OrderSeq) OrderSeq = seq;
    }

    internal bool Leave() => !IsLeft && Enter(Left, System.Math.Max(OrderSeq, announcedOrder));

    // 首单在到座后、续单在吃完后提交。只有客机可以按房主的新序号越过滞后的本地动画。
    internal bool CanOrder(int seq, bool catchUp) =>
        Track == GuestTrack.Replicated && seq > OrderSeq &&
        (State is Seated or Eaten ||
         // 续单失败时，原版会在 GenerateOrderSession 返回前同步请求离桌。
         // 客机只截住了本地离桌，仍需提交房主的订单序号。真正的 Left 不可逆。
         Replica && (State == Leaving || catchUp && State is Evaluating or WaitingServe));

    internal bool Order(int seq, bool success, bool catchUp = false) =>
        CanOrder(seq, catchUp) && Enter(success ? WaitingServe : Leaving, seq);

    // 快照没有可重放的当前订单时，恢复到等待续单或离场。不能复活已经离场的客人。
    internal bool RestoreAfterOrder(int seq, GuestPhase phase) =>
        Replica && Track == GuestTrack.Replicated && IsSeated && seq > OrderSeq
        && phase is Evaluating or Eaten or Leaving
        && Enter(phase == Leaving ? Leaving : Eaten, seq);

    // 脚本本体按剧情序号安装订单，取消可跳过未在本机安装的订单。
    internal bool ResetScript(int seq) => Track == GuestTrack.Scripted && !IsLeft
        && seq >= OrderSeq && Enter(Manual, seq);
    internal bool ScriptOrder(int seq) => Track == GuestTrack.Scripted && State == Manual
        && seq == OrderSeq + 1 && Enter(WaitingServe, seq);

    private bool Enter(GuestPhase phase, int? seq = null)
    {
        if (seq.HasValue && seq.Value != OrderSeq)
        {
            OrderSeq = seq.Value;
            FoodDelivered = BeverageDelivered = false;
        }
        State = phase;
        return true;
    }
}
