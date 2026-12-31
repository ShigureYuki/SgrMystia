using System.Linq;

using SgrMystia.Multiplayer;
using SgrMystia.Multiplayer.Messages;
using SgrMystia.Network;
using SgrMystia.UI;

namespace SgrMystia;

public static partial class PlayerManager
{
    public static void ApplyNetworkState(Snapshot state, bool roomChanged)
    {
        var active = state.Players.Select(p => p.Uid).ToHashSet();
        foreach (var uid in Peers.Keys.Where(uid => !active.Contains(uid)).ToArray())
            RemovePeer(uid);

        foreach (var player in state.Players)
        {
            if (player.Uid == Local.Uid) continue;
            if (!Peers.TryGetValue(player.Uid, out var peer))
                Peers[player.Uid] = peer = new PeerPlayer(player.Uid, player.Resources ?? new());
            bool joined = roomChanged || peer.NetworkState?.Membership != player.Membership;
            if (joined)
            {
                peer.ResetState();
                peer.IncrementalDataBase = player.Resources ?? new();
                peer.DataBase = peer.IncrementalDataBase.Expand();
            }
            peer.ApplyState(player);
            if (joined && GameSession.IsRoomHost) RoomInitialStateMessage.Send(player.Uid);
        }
        RefreshLocalLabel();
    }

    public static void RefreshCharacters()
    {
        foreach (var peer in Peers.Values) peer.RefreshCharacter();
        RefreshLocalLabel();
    }

    private static void RefreshLocalLabel()
    {
        if (GameSession.IsOnline && GameFlow.CharactersReady && Local.unit != null)
            FloatingTextHelper.SetPlayerLabel(Local.Uid, LiveModeManager.GetDisplayName(Local.Uid), Local.unit.transform);
    }

    public static void OnSceneUnloading()
    {
        Local.Skin.ReleaseRuntimeSkin();
        foreach (var peer in Peers.Values) peer.ReleaseCharacter(sceneUnloading: true);
        FloatingTextHelper.ForgetPlayerLabels();
    }
}
