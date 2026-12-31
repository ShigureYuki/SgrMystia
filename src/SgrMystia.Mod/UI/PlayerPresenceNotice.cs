using System.Linq;

using SgrMystia.Network;

namespace SgrMystia.UI;

/// <summary>根据前后成员列表显示进出提示，不把首次同步和资料更新当作加入。</summary>
public static class PlayerPresenceNotice
{
    public static void ShowChanges(Snapshot previous, Snapshot current, int localUid)
    {
        if (current.Room == null) return;
        var local = current.Players.FirstOrDefault(p => p.Uid == localUid)?.Resources;
        if (local != null)
        {
            var packages = local.PackIds.ToHashSet();
            foreach (var peer in current.Players.Where(p => p.Uid != localUid && p.Resources != null &&
                !previous.Players.Any(old => old.Membership == p.Membership && old.Resources != null)))
                if (!packages.SetEquals(peer.Resources.PackIds)) Show(TextId.ContentMismatch, peer);
        }
        if (previous.Room == null) return;
        var before = previous.Players.Select(p => p.Membership).ToHashSet();
        var after = current.Players.Select(p => p.Membership).ToHashSet();
        foreach (var player in previous.Players.Where(p => p.Uid != localUid && !after.Contains(p.Membership)))
            Show(TextId.PeerLeft, player);
        foreach (var player in current.Players.Where(p => p.Uid != localUid && !before.Contains(p.Membership)))
            Show(TextId.PeerJoined, player);
    }

    private static void Show(TextId text, Player player)
    {
        var name = LiveModeManager.GetDisplayName(player.Uid, player.Name)
            .Replace("<", "＜").Replace(">", "＞");
        InGameConsole.ShowPassive(text.Get(name));
    }
}
