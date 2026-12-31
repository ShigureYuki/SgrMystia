// 一行状态，供脚本和验证清单判断进度。
public static class Program {
  public static object Execute() {
    return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
      + " local=" + SgrMystia.GameFlow.LocalScene
      + " title=" + MainScene.SceneManager.hasInstance
      + " ready=" + SgrMystia.GameFlow.CharactersReady
      + " story=" + SgrMystia.GameFlow.InStory
      + " stage=" + typeof(SgrMystia.GameFlow).GetProperty("Stage").GetValue(null)
      + " dest=" + SgrMystia.GameFlow.Destination
      + " room=" + SgrMystia.Multiplayer.GameSession.IsInRoom
      + " host=" + SgrMystia.Multiplayer.GameSession.IsRoomHost
      + " peers=" + SgrMystia.Multiplayer.GameSession.HasRoomPeers
      + " timeScale=" + UnityEngine.Time.timeScale;
  }
}
