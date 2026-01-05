using DayScene.Interactables.Collections.ConditionComponents;
using MemoryPack;
namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GetCollectableAction : NetAction
{
    public override ActionType Type => ActionType.GET_COLLECTABLE;
    public string Collectable;
    public override void OnReceivedDerived()
    {
        if (MpManager.LocalScene == Common.UI.Scene.DayScene)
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
    }

    public static void Send(string collectable)
    {
        NetPacket packet = new([new GetCollectableAction{
            Collectable = collectable
        }]);
        SendToHostOrBroadcast(packet);
    }
}
