using System.Linq;
using MemoryPack;
using SgrMystia.Network;
using SgrMystia.UI;
using UnityEngine;

namespace SgrMystia.Multiplayer.Messages;

[MemoryPackable]
public partial class CookPartnerMessage : MultiplayerMessage
{
    private const int Duration = 10;
    private static float stunnedUntil;

    private static bool CanTarget(int uid) =>
        GameFlow.Stage == GameStage.Work && !GameFlow.InStory &&
        PlayerManager.Peers.TryGetValue(uid, out var peer) && peer.Scene == Common.UI.Scene.WorkScene;

    [DiscardOnStory]
    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        if (!IsCurrent || !CanTarget(SenderUid) || Time.time < stunnedUntil) return;
        var manager = NightScene.EventUtility.EventManager.Instance;
        if (manager == null) return;
        manager.Stun(Duration, null, out _);
        stunnedUntil = Time.time + Duration;
        FloatingTextHelper.ShowFloatingTextSelfOnMainThread(TextId.PotReceived.Get(LiveModeManager.GetDisplayName(SenderUid)));
    }

    public static void SendRandom()
    {
        var eligible = PlayerManager.Peers.Keys.Where(CanTarget).ToArray();
        if (eligible.Length > 0) TrySend(eligible[Random.Range(0, eligible.Length)]);
    }

    public static bool TrySend(int uid)
    {
        if (!GameSession.IsInRoom || !CanTarget(uid)) return false;
        new CookPartnerMessage { WireTargetUid = uid }.Enqueue();
        return true;
    }
}
