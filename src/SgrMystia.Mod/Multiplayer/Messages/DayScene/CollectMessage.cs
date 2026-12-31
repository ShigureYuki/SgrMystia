using DayScene.Interactables.Collections.ConditionComponents;
using GameData.RunTime.DaySceneUtility;
using MemoryPack;
using SgrMystia.Patch;

namespace SgrMystia.Multiplayer.Messages;

[MemoryPackable]
public partial class CollectMessage : MultiplayerMessage
{
    public string Key { get; set; }

    [CheckScene(Common.UI.Scene.DayScene)]
    public override void OnReceivedDerived()
    {
        if (!IsCurrent || string.IsNullOrWhiteSpace(Key) || Key.Length > 128 ||
            !PlayerManager.Peers.TryGetValue(SenderUid, out var peer) || peer.Scene != Common.UI.Scene.DayScene) return;
        var tracked = RunTimeDayScene.trackedCollectables;
        if (tracked == null || !tracked.TryGetValue(Key, out var item) || item == null) return;
        CollectablePatch.Replay(item);
        EntityConditionComponent.TryUpdateConditionComponent<CollectableConditionComponent>();
    }

    public static void Send(string key) => new CollectMessage { Key = key }.Enqueue();
}
