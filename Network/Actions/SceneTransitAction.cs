using MemoryPack;

namespace MetaMystia.Network;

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
public partial class SceneTransitAction : Action
{
    public override ActionType Type => ActionType.SCENE_TRANSIT;

    [MemoryPackAllowSerialize]
    public Common.UI.Scene Scene { get; set; }
    public ExtraScene ExtraScene { get; set; }
    public override void OnReceivedDerived()
    {
        if (ExtraScene == ExtraScene.Null)
        {
            Sender.Status.Scene = Scene;
        }
        else
        {
            Sender.Status.ExtraScene = ExtraScene;
        }
        return;
    }

    public static void Send(Common.UI.Scene scene, ExtraScene extraScene = ExtraScene.Null)
    {
        var action = new SceneTransitAction
        {
            Scene = scene,
            ExtraScene = extraScene
        };
        action.SendToHostOrBroadcast();
    }
}
