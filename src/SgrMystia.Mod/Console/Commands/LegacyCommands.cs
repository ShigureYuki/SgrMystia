using System;
using System.CommandLine;
using System.CommandLine.Invocation;
using System.Globalization;
using System.Linq;
using GameData.RunTime.DaySceneUtility;
using SgrMystia.Multiplayer.Messages;
using SgrMystia.Patch;
using UnityEngine;

namespace SgrMystia.ConsoleSystem.Commands;

internal static class LegacyCommands
{
    internal static void Register(RootCommand root, Command call)
    {
        void Add(Command parent, string name, int min, int max, Action<InvocationContext, string[]> run)
        {
            var cmd = new Command(name);
            var args = new Argument<string[]>("args") { Arity = new ArgumentArity(min, max) };
            if (max > 0) cmd.AddArgument(args);
            cmd.SetHandler(ctx =>
            {
                try { run(ctx, max == 0 ? [] : ctx.ParseResult.GetValueForArgument(args) ?? []); }
                catch (Exception ex) { ctx.Log(ex.Message); }
            });
            parent.AddCommand(cmd);
        }
        Add(root, "tp", 1, 1, (ctx, a) => Teleport(ctx, a[0]));
        Add(root, "enable_bepin_console", 0, 0, (_, _) => BepInEx.ConsoleManager.CreateConsole());
        Add(root, "webdebug", 2, 2, (ctx, a) =>
        {
            if (a[0] == "start" && a[1] == "我已知晓风险并同意启动Web调试器") PluginManager.OpenDebugger();
            else ctx.Log("/webdebug start 我已知晓风险并同意启动Web调试器");
        });
        Add(call, "try_close_izakaya", 0, 0, (_, _) => IzakayaCloseMessage.TryForceLocalClose());
        Add(call, "getmapsnpcs", 0, 1, (ctx, a) =>
        {
            var npcs = RunTimeDayScene.GetMapNPCs(a.FirstOrDefault() ?? PlayerManager.LocalMapLabel.ToMapKey());
            foreach (var npc in npcs) ctx.Log(npc.Key);
            ctx.Log($"NPCs: {npcs.Count}");
        });
        Add(call, "movecharacter", 5, 5, (_, a) => RunTimeDayScene.MoveCharacter(a[0], a[1],
            Position(a[2], a[3]), int.Parse(a[4], CultureInfo.InvariantCulture), out var oldNpc));
        Add(call, "scene_move", 3, 3, (_, a) =>
        {
            var path = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2>(1);
            path[0] = Position(a[1], a[2]);
            Common.SceneDirector.Instance.MoveCharacter(a[0], path, 1.48f, new Action(() => { }));
        });
    }

    private static Vector2 Position(string x, string y)
    {
        Vector2 point = new(float.Parse(x, CultureInfo.InvariantCulture), float.Parse(y, CultureInfo.InvariantCulture));
        if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) throw new FormatException();
        return point;
    }

    private static void Teleport(InvocationContext ctx, string name) => Teleport(name, text => ctx.Log(text));

    internal static void Teleport(string name, Action<string> report)
    {
        if (!GameFlow.IsPureDay) { report("仅限白天自由行动时传送"); return; }
        var peers = PlayerManager.Peers.Values;
        var matches = peers.Where(p => p.Uid.ToString() == name).ToArray();
        if (matches.Length == 0) matches = peers.Where(p => p.Id == name).ToArray();
        if (matches.Length == 0) matches = peers.Where(p => p.Skin?.MatchesName(name) == true).ToArray();
        if (matches.Length != 1 || !matches[0].HasMotion || matches[0].Scene != Common.UI.Scene.DayScene)
        { report("请指定白天在线队友的 UID"); return; }
        var peer = matches[0];
        var target = peer.NetworkState.Motion.Map;
        if (target == MapLabel.Unknown) return;
        void Finish()
        {
            if (!PlayerManager.Peers.TryGetValue(peer.Uid, out var current) || current != peer ||
                !peer.HasMotion || peer.Scene != Common.UI.Scene.DayScene || peer.NetworkState.Motion.Map != target ||
                PlayerManager.LocalMapLabel != target || PlayerManager.Local.rb2d == null) return;
            var motion = peer.NetworkState.Motion;
            PlayerManager.Local.rb2d.position = new Vector2(motion.X, motion.Y);
        }
        if (PlayerManager.LocalMapLabel == target) { Finish(); return; }
        var map = target.ToMapKey();
        var travel = GuideMapControllerPatch.GetTravelCount(PlayerManager.LocalMapLabel.ToMapKey(), map);
        if (travel == null) { report("请先打开一次地图页面"); return; }
        DayScene.SceneManager.Instance.SwapMap(map, map, travel.Value, false, false, onSwapFinish: (Action)Finish);
    }
}
