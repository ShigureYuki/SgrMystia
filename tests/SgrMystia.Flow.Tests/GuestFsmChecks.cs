using SgrMystia.Multiplayer.Guests;
using static SgrMystia.Multiplayer.Guests.GuestPhase;

internal static class GuestFsmChecks
{
    public static void Run(Action<bool, string> check)
    {
        var history = new ServingHistory();
        check(history.Confirm(1, 1, 2, 6, null) == (6, (int?)null), "先确认单独上桌的菜");
        check(history.Confirm(1, 1, 3, 6, 21) == ((int?)null, 21), "重复确认菜只补新上桌的酒");
        check(history.Confirm(1, 1, 2, 6, 21) == default, "同一单的重复确认不记两次");
        check(history.Confirm(1, 2, 0, null, 21) == default, "符卡免费送酒不记库存消耗");
        check(history.Confirm(1, 2, 1, 6, 0) == (6, 0) && history.Confirm(2, 1, 1, 6, 21) == (6, 21),
            "续单、另一组同菜独立记录，零号物品仍是有效 ID");
        var host = new GuestRecord();
        check(!host.Order(1, true) && !host.Arrive() && !host.Evaluate(0), "顾客未入座不能点单或评价");
        check(host.Queue() && !host.Queue() && host.Seat() && !host.Seat() && host.Arrive(), "排队出队和到座只提交一次");
        check(host.Order(1, true) && !host.Order(2, true, true) && host.CanServe(1), "房主不能强制跨过正在服务的订单");
        host.FoodDelivered = true;
        check(host.Evaluate(1) && !host.Evaluate(1) && !host.Order(2, true) && host.FinishEating(), "评价后等吃完才续单");
        check(host.FoodDelivered && !host.BeverageDelivered, "吃完前后保留本单逐槽确认");
        check(host.Order(2, true) && !host.CanServe(1) && !host.Evaluate(1) && host.CanServe(2), "上一单的上菜和评价不能污染续单");
        check(!host.FoodDelivered && !host.BeverageDelivered, "续单不继承上次确认");
        check(host.Evaluate(2) && host.FinishEating() && host.Order(3, false) && host.State == Leaving, "点单失败等待离场");
        check(host.Leave() && !host.Leave() && !host.Queue() && !host.Seat() && !host.Order(4, true, true), "离场不可逆");
        var replica = new GuestRecord { Replica = true };
        check(replica.Seat() && !replica.Order(1, true, true) && replica.Arrive() && replica.Order(1, true), "直接入座也要完成到座");
        check(!replica.Order(2, true) && replica.Order(2, true, true) && !replica.Order(2, true, true), "宽限期后只追赶更新的订单");
        check(replica.Evaluate(2) && replica.AwaitDeparture() && replica.Order(3, true, true), "本地离场被截住后以房主续单为准");
        check(replica.RestoreAfterOrder(5, Evaluating) && replica.State == Eaten && !replica.RestoreAfterOrder(4, Leaving), "快照跳过旧动画，不回滚序号");
        check(replica.Order(6, true) && replica.Evaluate(6) && replica.Order(7, true, true) && !replica.FinishEating(), "追赶后迟到的吃完回调不能越过待上菜");
        check(replica.Leave() && !replica.RestoreAfterOrder(8, Eaten) && !replica.ResetScript(8), "快照和剧情不能复活已离场的副本");
        var failed = new GuestRecord { Replica = true };
        check(failed.Seat() && failed.Arrive() && failed.Order(1, true) && failed.Evaluate(1)
            && failed.FinishEating() && failed.CanOrder(2, false) && failed.AwaitDeparture()
            && failed.Order(2, false) && failed.OrderSeq == 2 && failed.State == Leaving
            && failed.Leave() && !failed.Order(3, true), "重放续单同步请求离桌时仍提交失败序号，离场后不再接受");
        var delayed = new GuestRecord { Replica = true };
        delayed.Seat(); delayed.Arrive(); delayed.Order(1, true); delayed.Evaluate(1);
        delayed.ObserveOrder(2);
        delayed.ObserveOrder(1);
        check(delayed.OrderSeq == 1 && delayed.State == Evaluating, "收到续单不提前推进本地评价");
        check(delayed.Leave() && delayed.OrderSeq == 2 && delayed.IsLeft, "离场覆盖待执行的失败续单时保留序号");
        delayed.ObserveOrder(3);
        check(delayed.IsLeft && delayed.OrderSeq == 3 && !delayed.Leave() && !delayed.Order(4, true, true),
            "迟到的房主快照只校正终态序号，不重复离场或复活");
        var script = new GuestRecord { Track = GuestTrack.Scripted };
        check(!script.Queue() && !script.Seat() && script.ResetScript(0) && !script.Order(1, true), "脚本本体不走普通点单");
        check(script.ScriptOrder(1) && script.Evaluate(1) && !script.FinishEating() && script.ResetScript(1), "剧情回调结束本体评价");
        check(script.ScriptOrder(2) && script.ResetScript(4) && !script.ScriptOrder(3) && script.ScriptOrder(5), "剧情取消跨过未安装的订单");
        var queued = new GuestRecord();
        check(queued.Queue() && queued.Leave() && !queued.Seat(), "清队后不能再占桌");
    }
}
