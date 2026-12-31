using System;
using System.Linq;


using SgrMystia.Multiplayer;
using SgrMystia.Network;

namespace SgrMystia.UI;

public static class MultiplayerStatus
{
    public static string RoleTag => GameSession.IsRoomHost ? "[H]" : GameSession.IsRoomClient ? "[C]" : "[O]";
    public static string RoleName => GameSession.IsRoomHost ? "Host" : GameSession.IsRoomClient ? "Client" : "Offline";
    public static string BriefStatus => !Plugin.AllPatched ? TextId.ModPatchFailure.Get()
        : GameSession.IsConnecting ? TextId.NetworkConnecting.Get()
        : !GameSession.IsOnline ? TextId.NetworkOffline.Get()
        : TextId.NetworkStatus.Get(RoleTag, GameSession.Client.Uid, GameSession.State.Players.Length, GameSession.Room?.MaxPlayers ?? GameSession.State.MaxPlayers, GameSession.Client.Latency);
    public static string DebugText => $"{Plugin.GameVersion}: {Plugin.ModVersion}, {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {DateTimeOffset.Now}\n{BriefStatus}";
    public static string GetStatus()
    {
        if (!GameSession.IsOnline) return BriefStatus;
        var members = GameSession.State.Players;
        string header = TextId.MpStatusOnlinePlayers.Get(members.Length);
        return members.Length == 0
            ? $"{BriefStatus}\n{header}"
            : $"{BriefStatus}\n{header}\n{string.Join("\n", members.Select(p => $"  {p.Uid}: {p.Name} ({p.Scene})"))}";
    }
}
