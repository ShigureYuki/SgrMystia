// MODE=info 查询已落桌的酒水和稀客符卡归属，MODE=positive/negative 用稀客原版入口排队。
// 仅在隔离的联机测试中使用。直接触发时在两端分别执行，不重复触发已经由评价排队的符卡。
using NightScene.EventUtility;
using NightScene.GuestManagementUtility;
public static class Program {
  public static object Execute() {
    if (SgrMystia.GameFlow.LocalScene != Common.UI.Scene.WorkScene) return "not working";
    var controller = GuestsManager.Instance.GetInDeskGuest(@@DESK@@);
    if (controller == null) return "no guest";
    var special = controller.TryCast<SpecialGuestsController>();
    var order = controller.AllOrdersCount > 0 ? controller.PeekOrders() : null;
    var mode = "@@MODE@@";
    if (mode == "info") {
      var em = EventManager.Instance;
      string info = $"owner={special?.GuestSpellBase?.OnGettingSpellOwnerIdentifier()} beverage={order?.ServBeverage?.Id} remain={controller.RemainOrderCount}";
      foreach (int id in new[] {11002, 11003, 10001})
        info += $" {id}={em.CheckTimedBuffExists((EventManager.BuffType)id)}";
      return info;
    }
    if (special == null || special.GuestSpellBase is null) return "no spell";
    var done = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(
      () => UnityEngine.Debug.Log($"Guest spell {mode} completed at desk {@@DESK@@}"));
    if (mode == "positive") special.TriggerPositiveBuff(done, true);
    else if (mode == "negative") special.TriggerNegativeBuff(done, true);
    else return "unknown mode";
    return mode + " requested";
  }
}
