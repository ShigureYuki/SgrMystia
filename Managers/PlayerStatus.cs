namespace MetaMystia.Network;

public enum PlayerGameplayStatus
{
    Idle,
    Walk,
    Run,
    Story,
    StoryOver,
    Cook,
    QTE,
    Deliver
}

public class PlayerStatus
{
    public string MapLabel { get; set; } = "";                  // Don't clear
    public bool IsDayOver = false;
    public bool IsPrepOver = false;
    public Common.UI.Scene Scene = Common.UI.Scene.EmptyScene;  // Don't clear
    public ExtraScene ExtraScene = ExtraScene.Null;
    public MapVote IzakayaVote;
    public bool Stunned = false;
    public PlayerGameplayStatus GameplayStatus = PlayerGameplayStatus.Idle;

    public void Clear()
    {
        IsDayOver = false;
        IsPrepOver = false;
        ExtraScene = ExtraScene.Null;
        IzakayaVote = null;
        Stunned = false;
    }
}
