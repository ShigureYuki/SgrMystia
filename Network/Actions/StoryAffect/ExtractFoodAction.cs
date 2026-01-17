using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class ExtractFoodAction : AffectStoryAction
{
    public override ActionType Type => ActionType.EXTRACT_FOOD;
    public SellableFood Food { get; set; }

    public override void LogActionReceived(bool onlyAction = true, string prefix = "") => base.LogActionReceived(onlyAction, prefix);

    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        PluginManager.Instance.RunOnMainThread(() =>
        {
            GameData.RunTime.NightSceneUtility.IzakayaConfigure.Instance?.RemoveStoredFood(Food.GetFromLocal());
            WorkSceneStoragePannelPatch.instanceRef?.UpdateFoodField();
            WorkSceneStoragePannelPatch.instanceRef?.m_FoodsGroup?.UpdateElements();
        });
    }

    public static void Send(SellableFood food)
    {
        var action = new ExtractFoodAction
        {
            Food = food
        };
        action.SendToHostOrBroadcast();
    }
}
