using System.Collections.Generic;

namespace SgrMystia.Multiplayer.Guests;

/// <summary>营业消耗只按房主实际接受的槽位记一次。菜、酒可分开确认，同一种物品可以重复点。</summary>
internal sealed class ServingHistory
{
    private readonly HashSet<(int guest, int seq, bool food)> recorded = new();

    internal (int? Food, int? Beverage) Confirm(int guest, int seq, int actor, int? food, int? beverage)
    {
        // 0 表示符卡直接送到桌上的物品，没有玩家交出库存。
        if (actor == 0) return default;
        return (food.HasValue && recorded.Add((guest, seq, true)) ? food : null,
            beverage.HasValue && recorded.Add((guest, seq, false)) ? beverage : null);
    }
}
