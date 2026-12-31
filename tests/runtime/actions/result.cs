// 结算场景每次只处理栈顶面板。遇到覆盖确认先选否，再次调用推进，全程不写存档。
// 结算场景不做联机同步，两端各自调用。
public static class Program {
  public static object Execute() {
    if (SgrMystia.GameFlow.LocalScene != Common.UI.Scene.ResultScene) return "not in result scene: " + SgrMystia.GameFlow.LocalScene;
    // 存档数据异步读完后可能弹出覆盖确认框。关下层面板会破坏原版窗口栈。
    var top = SgrYuki.Utils.Panel.TopPanel?.ControlledPanel;
    if (top == null || !top.IsPanelOpened) return "waiting for result panel";
    if (top.TryCast<ResultScene.UI.ResultSceneStatusPannel>() is { } status) {
      status.ClosePanel();
      return "status panel closed";
    }
    if (top.TryCast<Common.UI.EscapeUtility.EscLoadPannelSubSubPannel>() is { } confirm) {
      confirm.No();
      return "declined overwrite, check top panel again";
    }
    if (top.TryCast<ResultScene.UI.ResultSceneSavePannel>() is { } save) {
      save.ClosePanel();
      return "save panel closed without saving";
    }
    return "no result panel open yet";
  }
}
