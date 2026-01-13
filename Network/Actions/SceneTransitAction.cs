using MemoryPack;
using SgrYuki.Utils;

namespace MetaMystia;

// public enum Scene
// {
//     DayScene,
//     MainScene,
//     LoadScene,
//     IzakayaPrepScene,
//     WorkScene,
//     ResultScene,
//     StaffScene,
//     EmptyScene
// }

public enum ExtraScene
{
    Null,
    HakugyokurouChallenge_IzakayaConfig,
    HakugyokurouChallenge_WorkScene,
    HakugyokurouChallenge_Finished,
}

[MemoryPackable]
[AutoLog]
public partial class SceneTransitAction : NetAction
{
    public override ActionType Type => ActionType.SCENE_TRANSIT;

    [MemoryPackAllowSerialize]
    public Common.UI.Scene Scene {get; set; }
    public ExtraScene ExtraScene {get; set; }
    public override void OnReceivedDerived()
    {
        if (ExtraScene == ExtraScene.Null)
        {
            Sender.Scene = Scene;
        }
        else
        {
            Sender.ExtraScene = ExtraScene;
            if (ExtraScene == ExtraScene.HakugyokurouChallenge_Finished && WorkSceneManager.InHakugyokurouChallenge && MpManager.LocalScene == Common.UI.Scene.WorkScene)
            {
                CommandScheduler.EnqueueWithNoCondition(() => NightScene.EventUtility.EventManager.Instance.FundEdit(3000, NightScene.EventUtility.EventManager.MathOperation.Set));
            }
        }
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

    public static void Send(Common.UI.Scene scene, ExtraScene extraScene = ExtraScene.Null)
    {
        NetPacket packet = new([new SceneTransitAction
        {
            Scene = scene,
            ExtraScene = extraScene
        }]);
        SendToHostOrBroadcast(packet);
    }
}
