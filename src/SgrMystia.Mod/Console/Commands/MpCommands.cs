using System;
using System.CommandLine;
using System.CommandLine.Invocation;
using System.Linq;

using SgrMystia.Multiplayer;
using SgrMystia.Network;
using SgrMystia.UI;

namespace SgrMystia.ConsoleSystem.Commands;

public static class MpCommands
{
    public static void Register(RootCommand root)
    {
        var call = new Command("call", TextId.PotHelp.Get());
        var pot = new Command("pot", TextId.PotHelp.Get());
        var potUid = new Argument<int>("uid");
        pot.AddArgument(potUid);
        pot.SetHandler(ctx =>
        {
            var target = ctx.ParseResult.GetValueForArgument(potUid);
            ctx.Log(Multiplayer.Messages.CookPartnerMessage.TrySend(target)
                ? TextId.PotSent.Get(target) : TextId.PotHelp.Get());
        });
        call.AddCommand(pot);
        LegacyCommands.Register(root, call);
        root.AddCommand(call);

        var mp = new Command("mp", TextId.CmdDescMp.Get());
        var start = new Command("start", TextId.MpDescStart.Get());
        var startPort = new Argument<int>("port", () => GameSession.ConfigPort, TextId.ArgDescPort.Get());
        start.AddArgument(startPort);
        start.SetHandler(ctx => Start(ctx.ParseResult.GetValueForArgument(startPort)));
        var legacyStart = new Command("server") { IsHidden = true };
        legacyStart.SetHandler(() => Start(GameSession.ConfigPort));
        start.AddCommand(legacyStart);
        mp.AddCommand(start);
        var stop = new Command("stop", TextId.MpDescStop.Get());
        stop.SetHandler(() => GameSession.Stop());
        mp.AddCommand(stop);
        var disconnect = new Command("disconnect", TextId.MpDescDisconnect.Get());
        disconnect.SetHandler(() => GameSession.Stop());
        mp.AddCommand(disconnect);
        var restart = new Command("restart", TextId.MpDescRestart.Get());
        restart.SetHandler(GameSession.Restart);
        mp.AddCommand(restart);
        var status = new Command("status", TextId.MpDescStatus.Get());
        status.SetHandler(ctx => ctx.Log(MultiplayerStatus.GetStatus()));
        mp.AddCommand(status);

        var id = new Command("id", TextId.MpDescId.Get());
        var name = new Argument<string>("name", TextId.ArgDescPlayerName.Get());
        id.AddArgument(name);
        id.SetHandler(ctx =>
        {
            ctx.Log(ChangeName(ctx.ParseResult.GetValueForArgument(name)));
        });
        mp.AddCommand(id);

        var connect = new Command("connect", TextId.MpDescConnect.Get());
        var address = new Argument<string>("address", TextId.ArgDescAddress.Get());
        var port = new Argument<int?>("port", () => null, TextId.ArgDescPort.Get());
        connect.AddArgument(address);
        connect.AddArgument(port);
        connect.SetHandler(ctx => Connect(ctx, ctx.ParseResult.GetValueForArgument(address), ctx.ParseResult.GetValueForArgument(port)));
        mp.AddCommand(connect);

        var play = new Command("play", TextId.MpDescPlay.Get());
        play.SetHandler(GameSession.ConnectLocal);
        mp.AddCommand(play);

        var leave = new Command("leave", TextId.MpDescLeave.Get());
        leave.SetHandler(() => GameSession.Stop());
        mp.AddCommand(leave);

        var kick = new Command("kick", TextId.MpDescKick.Get());
        var kickId = new Command("id", TextId.MpDescKickId.Get());
        var kickName = new Argument<string>("name", TextId.ArgDescPlayerName.Get())
            .AddCompletions(_ => PlayerManager.Peers.Values.Select(p => p.Id));
        kickId.AddArgument(kickName);
        kickId.SetHandler(ctx =>
        {
            var value = ctx.ParseResult.GetValueForArgument(kickName);
            var target = PlayerManager.Peers.Values.FirstOrDefault(p => string.Equals(p.Id, value, StringComparison.OrdinalIgnoreCase));
            Kick(ctx, target?.Uid ?? 0);
        });
        var kickUid = new Command("uid", TextId.MpDescKickUid.Get());
        var uid = new Argument<int>("uid", TextId.ArgDescUid.Get())
            .AddCompletions(_ => PlayerManager.Peers.Keys.Select(p => p.ToString()));
        kickUid.AddArgument(uid);
        kickUid.SetHandler(ctx => Kick(ctx, ctx.ParseResult.GetValueForArgument(uid)));
        kick.AddCommand(kickId);
        kick.AddCommand(kickUid);
        mp.AddCommand(kick);

        var max = new Command("maxplayers", TextId.MpDescMaxPlayers.Get());
        var maximum = new Argument<int>("count", () => -1, TextId.ArgDescPlayerCount.Get());
        max.AddArgument(maximum);
        max.SetHandler(ctx =>
        {
            int count = ctx.ParseResult.GetValueForArgument(maximum);
            if (count == -1) { ctx.Log(TextId.MpMaxPlayersCurrent.Get(GameSession.Room?.MaxPlayers ?? ConfigManager.MaxPlayers.Value)); return; }
            if (count < 1 || count > 256) { ctx.Log(TextId.NetworkLimit.Get()); return; }
            if (GameSession.IsInRoom)
            {
                if (!GameSession.IsRoomHost) { ctx.Log(TextId.MpMaxPlayersHostOnly.Get()); return; }
                GameSession.SetPlayerLimit(count);
            }
            else
            {
                ConfigManager.MaxPlayers.Value = count;
                ctx.Log(TextId.MpMaxPlayersSet.Get(count));
            }
        });
        mp.AddCommand(max);
        var next = new Command("continue", TextId.MpDescContinue.Get());
        var phase = new Argument<string>("phase").FromAmong("day", "prep");
        next.AddArgument(phase);
        next.SetHandler(ctx =>
        {
            var value = ctx.ParseResult.GetValueForArgument(phase);
            bool success = value == "prep" && PrepSceneManager.ContinuePrep();
            ctx.Log((success ? TextId.MpContinueSuccess : TextId.MpContinueFailed).Get(value));
        });
        mp.AddCommand(next);
        var ipv6 = new Command("ipv6", TextId.MpDescIpv6.Get());
        var enabled = new Argument<string>("action").FromAmong("enable", "disable");
        ipv6.AddArgument(enabled);
        ipv6.SetHandler(ctx =>
        {
            if (GameSession.HasRoomPeers) { ctx.Log(TextId.MpIpv6RejectConnected.Get()); return; }
            ConfigManager.EnableIPv6.Value = ctx.ParseResult.GetValueForArgument(enabled) == "enable";
            if (GameSession.HasLocalServer) GameSession.Restart();
        });
        mp.AddCommand(ipv6);
        root.AddCommand(mp);
    }

    internal static string ChangeName(string value)
    {
        if (!PlayerIdentity.IsValid(value)) return TextId.MpPlayerIdInvalid.Get();
        if (GameSession.State.Players.Any(p => p.Uid != GameSession.Client?.Uid && string.Equals(p.Name, value, StringComparison.OrdinalIgnoreCase)))
            return TextId.DuplicatePeerId.Get(value);
        PlayerIdentity.Name = value;
        PlayerProfile.SendProfile();
        return TextId.MpPlayerIdSet.Get(value);
    }

    internal static bool TryEndpoint(string address, int? port, out string host, out int number)
    {
        host = "";
        number = 0;
        if (!Uri.TryCreate("tcp://" + address.Trim(), UriKind.Absolute, out var endpoint)
            || string.IsNullOrEmpty(endpoint.Host) || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0
            || endpoint.Fragment.Length != 0 || endpoint.AbsolutePath is not ("" or "/") || endpoint.Port == 0)
            return false;
        host = endpoint.Host;
        number = port ?? (endpoint.Port > 0 ? endpoint.Port : GameSession.ConfigPort);
        return number is >= 1 and <= 65535;
    }

    private static void Connect(InvocationContext ctx, string address, int? port)
    {
        if (GameSession.IsConnecting) { ctx.Log(TextId.MpConnectInProgress.Get()); return; }
        if (GameSession.IsOnline) { ctx.Log(TextId.MpAlreadyConnected.Get()); return; }
        if (!TryEndpoint(address, port, out var host, out var number))
        { ctx.Log(TextId.ConnectCommandFail.Get(address)); return; }
        ctx.Log(TextId.MpConnecting.Get(host, number));
        GameSession.Connect(host, number);
    }

    private static bool ValidPort(int port)
    {
        if (port is >= 1 and <= 65535) return true;
        InGameConsole.LogError(TextId.MpPortRange.Get());
        return false;
    }
    private static void Start(int port)
    {
        if (ValidPort(port)) GameSession.StartHost(port);
    }
    private static void Kick(InvocationContext ctx, int uid)
    {
        if (!GameSession.IsRoomHost) { ctx.Log(TextId.MpKickHostOnly.Get()); return; }
        if (uid == GameSession.Client.Uid) { ctx.Log(TextId.MpKickSelf.Get()); return; }
        if (!PlayerManager.Peers.ContainsKey(uid)) { ctx.Log(TextId.MpKickNotFound.Get(uid.ToString())); return; }
        GameSession.Kick(uid);
    }
}
