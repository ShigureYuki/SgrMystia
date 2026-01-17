using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class StoreFoodAction : AffectStoryAction
{
    public override ActionType Type => ActionType.STORE_FOOD;
    public SellableFood Food { get; set; }

    public override void LogActionReceived(bool onlyAction = true, string prefix = "") => base.LogActionReceived(onlyAction, prefix);
    
    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        PluginManager.Instance.RunOnMainThread(() =>
        {
            IzakayaConfigurePatch.StoreFood_Original(Food.ToSellable());
            WorkSceneStoragePannelPatch.instanceRef?.UpdateFoodField();
            WorkSceneStoragePannelPatch.instanceRef?.m_FoodsGroup?.UpdateElements();
        });
    }

    public static void Send(SellableFood food)
    {
        var action = new StoreFoodAction
        {
            Food = food
        };
        action.SendToHostOrBroadcast();
    }
}
