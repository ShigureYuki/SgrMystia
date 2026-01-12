using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class ExtractFoodAction : NetAction
{
    public override ActionType Type => ActionType.EXTRACT_FOOD;
    public SellableFood Food { get; set; }

    public override void LogActionReceived(bool onlyAction = true, string prefix = "") => base.LogActionReceived(onlyAction, prefix);

    public override void OnReceivedDerived()
    {
        if (MpManager.InStory || MpManager.LocalScene != Common.UI.Scene.WorkScene)
        {
            Log.LogInfo("current in story, will skip receive");
            return;
        }
        PluginManager.Instance.RunOnMainThread(() =>
        {
            GameData.RunTime.NightSceneUtility.IzakayaConfigure.Instance?.RemoveStoredFood(Food.GetFromLocal());
            WorkSceneStoragePannelPatch.instanceRef?.UpdateFoodField();
            WorkSceneStoragePannelPatch.instanceRef?.m_FoodsGroup?.UpdateElements();
        });
    }

    public static void Send(SellableFood food)
    {
        if (MpManager.InStory)
        {
            Log.LogInfo("current in story, will skip send");
            return;
        }
        NetPacket packet = new([new ExtractFoodAction
        {
            Food = food
        }]);
        SendToHostOrBroadcast(packet);
    }
}
