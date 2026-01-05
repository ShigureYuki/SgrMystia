using MemoryPack;
using NightScene.GuestManagementUtility;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class SceneTransitAction : NetAction
{
    public override ActionType Type => ActionType.SCENE_TRANSIT;

    [MemoryPackAllowSerialize]
    public Common.UI.Scene Scene {get; set; }
    public override void OnReceivedDerived()
    {
        Sender.Scene = Scene;
        return;
        // Disabled this logic because if we cannot judge if peer is in story now.
        // bool LocalInWork_PeerInMainOrDay = MpManager.LocalScene == Common.UI.Scene.WorkScene 
        //     && !GuestsManager.Instance.isIzakayaClosing 
        //     && !MpManager.InStory 
        //     && (Scene == Common.UI.Scene.MainScene || Scene == Common.UI.Scene.DayScene);
        // bool LocalInDay_PeerInMain = MpManager.LocalScene == Common.UI.Scene.DayScene && !MpManager.InStory && Scene == Common.UI.Scene.MainScene;
        // if (LocalInWork_PeerInMainOrDay || LocalInDay_PeerInMain)
        // {
        //     Log.Warning("scene mismatch! will disconnect");
        //     Notify.ShowOnMainThread($"{MpManager.GetIdentifierCHN(SenderId)} 切换了存档或返回了主菜单，连接已断开");
        //     if (SenderId == MpManager.SERVER_ID)
        //     {
        //         MpManager.DisconnectPeer();
        //     } 
        //     else if (MpManager.IsConnectedHost)
        //     {
        //         MpManager.DisconnectPeer(SenderId);
        //     }
        // }
    }

    public static void Send(Common.UI.Scene scene)
    {
        NetPacket packet = new([new SceneTransitAction
        {
            Scene = scene
        }]);
        SendToHostOrBroadcast(packet);
    }
}
