using DayScene.Interactables.Collections.ConditionComponents;
using MemoryPack;
namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GetCollectableAction : NetAction
{
    public override ActionType Type => ActionType.GET_COLLECTABLE;
    public string Collectable;

    [CheckScene(Common.UI.Scene.DayScene)]
    public override void OnReceivedDerived()
    {
        PluginManager.Instance.RunOnMainThread(() =>
        {
            var item = GameData.RunTime.DaySceneUtility.RunTimeDayScene.GetTrackedCollectable(Collectable);
            if (item == null)
            {
                Log.Warning($"{Collectable} is null, skip");
                return;
            }
            DaySceneUtilityPatch.Collect_Original(item);
            EntityConditionComponent.TryUpdateConditionComponent<CollectableConditionComponent>();
            Log.Message($"collected {Collectable}");
        });
    }

    public static void Send(string collectable)
    {
        var action = new GetCollectableAction{
            Collectable = collectable
        };
        action.SendToHostOrBroadcast();
    }
}
