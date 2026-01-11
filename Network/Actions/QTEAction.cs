using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class QTEAction : NetAction
{
    public override ActionType Type => ActionType.QTE;
    public int GridIndex { get; set; }
    public float QTEScore { get; set; }
    public override void OnReceivedDerived()
    {
        if (MpManager.InStory || MpManager.LocalScene != Common.UI.Scene.WorkScene)
        {
            Log.LogInfo("current in story, will skip receive");
            return;
        }
        PluginManager.Instance.RunOnMainThread(() =>
        {
            var cookerController = CookManager.GetCookerControllerByIndex(GridIndex);
            if (cookerController == null)
            {
                Log.LogWarning($"Failed to find CookerController with GridIndex={GridIndex}");
                return;
            }
            CookControllerPatch.StartCookCountDown_Original(cookerController, QTEScore, false);
        });
    }

    public static void Send(int gridIndex, float qteScore)
    {
        if (MpManager.InStory)
        {
            Log.LogInfo("current in story, will skip send");
            return;
        }
        NetPacket packet = new([new QTEAction
        {
            GridIndex = gridIndex,
            QTEScore = qteScore
        }]);
        SendToHostOrBroadcast(packet);
    }
}
