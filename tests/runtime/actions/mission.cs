// 查看游戏已注册的任务与实际追踪状态，不接取任务或发放奖励。
// LABEL 例 _ResourceExample_Side_ScarletContract_Tri-horor_002_Mission
using GameData.Core.Collections;
using GameData.Profile.SchedulerNodeCollection;
using GameData.RunTime.Common;
using System.Text;

public static class Program {
  public static object Execute() {
    string label = "@@LABEL@@";
    if (!DataBaseScheduler.allNodes.ContainsKey(label)) return "missing " + label;
    var node = DataBaseScheduler.allNodes[label].TryCast<MissionNode>();
    if (node == null) return "not a mission " + label;
    var output = new StringBuilder(label);
    if (node.isTimedMission) {
      var limit = node.missionTimeLimit;
      output.Append($" {limit.triggerType} {limit.time.dayType} {limit.time.dayCalcType} {limit.time.day} {node.missionFailedAction}");
    }
    foreach (var f in node.finishCondition) {
      output.Append($" | {f.conditionType} {f.label} {f.amount}");
      if (f.conditionType == MissionNode.FinishCondition.ConditionType.SubmitByTags)
        output.Append($" {f.sellableType} [{string.Join(",", (int[])f.tags)}]");
      if (f.conditionType == MissionNode.FinishCondition.ConditionType.SubmitItem)
        output.Append($" {f.product.productType} {f.product.productId} x{f.product.productAmount}");
    }
    foreach (var reward in node.postRewards)
      if (reward.rewardType == GameData.Profile.SchedulerNode.Reward.RewardType.GetFund)
        output.Append($" | GetFund {reward.id}");
    if (RunTimeScheduler.GetMissionData(label, out var data) && data != null)
      output.Append($" | fulfilled={data.HasFulfilled} [{string.Join(",", data.conditionFinishStates.ToArray())}]");
    output.Append($" | finished={RunTimeScheduler.HaveMissionFinished(label)}");
    return output.ToString();
  }
}
