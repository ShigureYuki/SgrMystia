# 联机顾客状态机

当前编译入口在 `src/SgrMystia.Mod/Multiplayer/Guests`。

## 规则归属

`GuestFsm.cs` 是 `GuestRecord` 的纯逻辑部分，负责写入 State 和 OrderSeq。状态只描述同步进度。游戏继续持有控制器、桌位与订单，房主裁定上菜，客机按事件重放。状态机不排空收件箱，也不调用原版。

| 事件 | 来源 | 结果 |
| --- | --- | --- |
| Queue / Seat | 刚生成可入队或直接入座，排队后可入座 | Queued / Seating |
| Arrive | Seating | Seated |
| Order | Seated 或 Eaten，序号更新 | 成功为 WaitingServe，失败为 Leaving |
| Evaluate | WaitingServe 且序号与当前单一致 | Evaluating |
| FinishEating | 普通或稀客在 MainOrderCycle 入口 | Evaluating → Eaten |
| AwaitDeparture | 客机拦下原版吃完后的离桌请求 | Leaving，等待房主 |
| Leave | 所有非终态 | Left，不再接收新订单 |
| ResetScript / ScriptOrder | 幽幽子本体绑定、取消、评价完成后回到 Manual，按下一序号安装 | Manual → WaitingServe → Evaluating → Manual |

`Leaving` 可能是客机重放续单时同步触发的本地离桌请求，仍要接收房主的新序号。`Left` 才表示已离场。离场事件可以清空尚未执行的事件，客机收取点单和快照时记住房主最新序号，直到离场才将未执行的序号并入终态。失败续单也有序号，终态序号不代表结算次数。

## 保持上游补丁可合并

- 保留 Meta 的消息类型、字段、GuestPhase 枚举值、场景登记、原版 Hook 和 GuestReplay。上游改动可以按相同路径移植。若补丁直接写 State 或 OrderSeq，改为调用对应事件，新增转移在 GuestFsm.cs 内定义。
- GuestRegistry 仍负责按客人缓存、剧情延迟、离场优先和 1.5 秒游戏时间宽限。仅客机可在追赶时跳过滞后的评价或待上菜阶段。缺失客人按房主快照重建。断线继续营业由 OnScopeEnd 交还原版。
- 运行 `dotnet run --project tests/SgrMystia.Flow.Tests -c Release`。该项目直接编译同一份 GuestFsm.cs。联机实测另看 `docs/coop-acceptance.md`。
