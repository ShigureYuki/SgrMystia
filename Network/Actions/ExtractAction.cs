using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class ExtractAction : NetAction
{
    public override ActionType Type => ActionType.EXTRACT;
    public int GridIndex { get; set; }
    public override void OnReceivedDerived()
    {
        if (MpManager.InStory)
        {
            Log.LogInfo("current in story, will skip receive");
            return;
        }
        if (MpManager.LocalScene == Common.UI.Scene.ResultScene || MpManager.LocalScene == Common.UI.Scene.LoadScene)
        {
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
            CookControllerPatch.Extract_Original(cookerController, null);
        });
    }

    public static void Send(int gridIndex)
    {
        if (MpManager.InStory)
        {
            Log.LogInfo("current in story, will skip send");
            return;
        }
        NetPacket packet = new([new ExtractAction
        {
            GridIndex = gridIndex
        }]);
        SendToHostOrBroadcast(packet);
    }
}
