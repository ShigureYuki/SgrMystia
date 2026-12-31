using System;
using System.Linq;
using TMPro;
using UnityEngine;
using SgrMystia.ConsoleSystem.Commands;
using SgrMystia.Multiplayer;
using SgrMystia.Multiplayer.Messages;
using LanDiscovery = SgrMystia.Network.LanDiscovery;
using Player = SgrMystia.Network.Player;
using GameStage = SgrMystia.Network.GameStage;
using static SgrMystia.Multiplayer.GameSession;

namespace SgrMystia.UI;

internal static partial class RoomMenu
{
    private enum Page { Start, Connecting, Room, Sub, Search, Player }
    private static Page page;
    private static int first, inspected, advertised;
    private static long membership;
    private static string roster, lastAttempt, lastError, discovered;
    private static string[] found = [];
    private static bool scanning;
    private static string Summary => (IsRoomHost ? "房主" : "成员") + "    " + (Room.Joinable ? "可加入" : "暂不接受加入") + $"    延迟 {Client.Latency} ms";
    private static LanDiscovery beacon, search;
    private static float until;
    private static Action back;
    private static string[] History => ConfigManager.RecentHosts.Value.Split('|', StringSplitOptions.RemoveEmptyEntries);
    public static void Remember(string host, int port)
    {
        lastAttempt = $"{host}:{port}";
        ConfigManager.RecentHosts.Value = string.Join("|", History.Prepend(lastAttempt).Distinct(StringComparer.OrdinalIgnoreCase).Take(5));
    }

    private static void StopSearch() { search?.Dispose(); search = null; }
    private static void Back() => (back ?? Close)();
    private static void Show(Page state, string title, Action parent = null)
    {
        page = state;
        back = parent;
        if (page != Page.Search) StopSearch();
        Layout(title);
    }

    private static void Home()
    {
        membership = RoomMembershipId;
        lastError = LastNotice;
        first = 0;
        if (IsConnecting)
        {
            Show(Page.Connecting, "正在连接");
            Line(HasLocalServer ? "正在创建本地房间…" : "正在加入服务器…", 285, 80, 940, 36, true);
            Option("Cancel", "取消连接", 350, 450, 400, () => { Stop(); Home(); });
            return;
        }
        if (IsInRoom) { Members(); return; }
        Show(Page.Start, "多人联机");
        Line($"玩家   {LiveModeManager.GetLocalDisplayName()}", 171, 106, 586, 36);
        Option("Rename", "修改昵称", 700, 164, 290, Rename);
        Option("Host", "创建本地房间", 104, 270, 430, () => Connect(null), 92);
        Option("Join", "加入服务器", 566, 270, 430, Join, 92);
        Option("Search", "局域网搜索", 104, 378, 430, Search, 92);
        Option("History", "最近连接", 566, 378, 430, () => Servers(false, 0), 92);
        Option("Options", "联机设置", 104, 498, 270, Settings);
        if (!string.IsNullOrEmpty(lastAttempt ?? History.FirstOrDefault()))
            Option("Retry", "重新连接", 414, 498, 270, () => Connect(lastAttempt ?? History.FirstOrDefault()));
        Option("Close", "返回游戏", 722, 498, 270, Close);
        hint.text = !GameFlow.CanJoin ? "主菜单或白天自由活动时可以加入房间。" : !string.IsNullOrEmpty(LastNotice) ? LastNotice : "创建房间邀请朋友，或加入朋友的房间。";
    }

    private static void Connect(string address)
    {
        if (!GameFlow.CanJoin) { hint.text = "主菜单或白天自由活动时可以加入房间。"; return; }
        if (!Plugin.AllPatched) { hint.text = "联机插件尚未加载完成。"; return; }
        if (address == null) StartHost(ConfigPort);
        else
        {
            if (string.IsNullOrWhiteSpace(address) || !MpCommands.TryEndpoint(address, null, out var host, out var port))
            { hint.text = "请填写服务器地址，端口范围为 1 至 65535"; return; }
            lastAttempt = $"{host}:{port}";
            GameSession.Connect(host, port);
        }
        if (IsConnectingOrOnline) Home();
        else hint.text = "尚未连接，请等待游戏资源加载完成后重试";
    }

    private static void Join()
    {
        Show(Page.Sub, "加入服务器", Home);
        Line("地址或域名，可在末尾加上端口", 180);
        Edit("Address", LiveModeManager.IsActive ? "" : lastAttempt ?? History.FirstOrDefault() ?? "", 256);
        Line($"示例   192.168.1.20:{ConfigPort}      默认端口   {ConfigPort}", 348, 82, 936, 28);
        Option("Connect", "连接", 90, 481, 285, () => Connect(field.text));
        Option("Paste", "粘贴地址", 403, 481, 290, () => field.text = (GUIUtility.systemCopyBuffer ?? "").Trim());
        Option("Back", "返回", 720, 481, 290, Home);
        hint.text = "可使用域名、IPv4 或带方括号的 IPv6 地址";
    }

    private static void Rename()
    {
        Show(Page.Sub, "修改昵称", Home);
        Line("玩家名称", 190);
        Edit("Name", LiveModeManager.IsActive ? "" : PlayerIdentity.Name, 270, 64);
        Option("SaveName", "保存", 140, 475, 370, () =>
        {
            var value = field.text.Trim();
            var result = MpCommands.ChangeName(value);
            if (PlayerIdentity.Name == value) Home(); else hint.text = result;
        });
        Option("Back", "返回", 590, 475, 370, Home);
        hint.text = "最多 64 个字符，不含空格和尖括号。房间内不能重名。";
    }

    private static void Settings()
    {
        Show(Page.Sub, "联机设置", Home);
        int ceiling = IsRoomHost && !HasLocalServer ? State.MaxPlayers : 256;
        Line(IsRoomHost && !HasLocalServer ? $"人数上限（服务器 {ceiling} 人）" : "人数上限（包括房主）", 165, 84, 480);
        int count = Room?.MaxPlayers ?? ConfigManager.MaxPlayers.Value;
        var amount = Line(count.ToString(), 165, 720, 110, 36, true);
        Option("Less", "−", 580, 154, 130, () => amount.text = (count = Math.Max(Room?.Members.Length ?? 1, count - 1)).ToString());
        Option("More", "＋", 853, 154, 130, () => amount.text = (count = Math.Min(ceiling, count + 1)).ToString());
        Line("默认端口", 248);
        Edit("Port", ConfigPort.ToString(), 306, 5);
        bool ipv6 = EnableIPv6, discover = ConfigManager.Advertise.Value;
        string Toggle(string name, bool on) => name + (on ? "   开" : "   关");
        if (!IsInRoom)
        {
            TextMeshProUGUI v6 = null, discoverable = null;
            v6 = Option("V6", Toggle("IPv6", ipv6), 86, 405, 450, () => v6.text = Toggle("IPv6", ipv6 = !ipv6));
            discoverable = Option("Discoverable", Toggle("允许局域网发现", discover), 552, 405, 460, () => discoverable.text = Toggle("允许局域网发现", discover = !discover));
        }
        else Line("端口下次连接生效。退出房间后可修改发现和 IPv6 设置。", 408, 82, 935, 28);
        Option("Apply", "保存设置", 86, 510, 450, () =>
        {
            if (!ushort.TryParse(field.text, out var port) || port == 0) { hint.text = "端口范围为 1 至 65535"; return; }
            if (IsRoomHost && (count < Room.Members.Length || !HasLocalServer && count > State.MaxPlayers))
            {
                hint.text = "在线人数或服务器上限已变化，请返回重新设置";
                return;
            }
            ConfigManager.DefaultPort.Value = port;
            ConfigManager.Advertise.Value = discover;
            ConfigManager.EnableIPv6.Value = ipv6;
            if (IsRoomHost && count != Room.MaxPlayers) SetPlayerLimit(count);
            else if (!IsInRoom) ConfigManager.MaxPlayers.Value = count;
            Home();
        });
        Option("Back", "取消", 552, 510, 460, Home);
        hint.text = IsInRoom ? "人数上限包括房主，不能少于当前人数。" : "局域网发现使用 UDP 40816。直连只需游戏 TCP 端口。";
    }

    private static void Search()
    {
        StopSearch();
        try
        {
            search = new LanDiscovery();
            until = Time.unscaledTime + 3;
            discovered = "";
            found = [];
            scanning = true;
            Servers(true, 0);
        }
        catch (Exception e) { hint.text = "无法搜索局域网，请尝试直接连接"; Log.Warning(e.Message); }
    }

    private static void Servers(bool lan, int offset)
    {
        Show(lan ? Page.Search : Page.Sub, lan ? "局域网房间" : "最近连接", Home);
        var addresses = lan ? found : History;
        int i = 0;
        foreach (string address in addresses.Skip(offset).Take(5))
        {
            Option("Server" + i, LiveModeManager.IsActive ? "服务器 " + (offset + i + 1) : address, 102, 160 + i * 70, 886, () => Connect(address), 66);
            ++i;
        }
        if (addresses.Length == 0) Line(lan ? (scanning ? "正在查找本地房间…" : "未找到房间，请重试或直接连接") : "尚未成功连接过服务器", 274, 86, 928, 36, true);
        if (lan) Option("Refresh", "重新搜索", 95, 530, 260, Search);
        else Option("Clear", "清空记录", 95, 530, 260, () => { ConfigManager.RecentHosts.Value = ""; lastAttempt = null; Home(); });
        if (addresses.Length > 5) Option("MoreRooms", "下一页", 420, 530, 260, () => Servers(lan, offset + 5 >= addresses.Length ? 0 : offset + 5));
        Option("Back", "返回", 741, 530, 260, Home);
        hint.text = lan ? "只显示开启了局域网发现的本地主机，也可以直接输入服务器地址。" : "选择地址即可重新加入。";
    }

    private static string Name(Player p) => LiveModeManager.GetDisplayName(p.Uid, p.Name);
    private static bool Ready(Player p) => p.Progress.Ready ||
        (p.Uid == Client.Uid ? PlayerManager.LocalIsPrepOver :
        PlayerManager.Peers.TryGetValue(p.Uid, out var peer) && peer.IsPrepOver);

    private static string Status(Player p)
    {
        if (p.Progress.Story) return "剧情中";
        if (p.Stage == GameStage.Day && p.Progress.Day <= 0) return "白天 · 未报日期";
        if (p.Stage == GameStage.Day && DayDestinationManager.GetIntent(p.Uid) is var intent && intent != DayDestination.None)
            return intent == DayDestination.Business ? "等待营业" : "等待试炼";
        return p.Stage switch
        {
            GameStage.MainMenu => "主菜单",
            GameStage.Day => p.Progress.Day > 0 ? $"第 {p.Progress.Day} 天" : "白天",
            GameStage.DayEnd => "选店中",
            GameStage.Preparation => Ready(p) ? "准备完毕" : "备菜中",
            GameStage.Work => "营业中",
            GameStage.Result => "结算中",
            GameStage.Loading => "读档中",
            _ => "过场中"
        };
    }

    private static string Compare(Player p)
    {
        var me = State.Players.FirstOrDefault(x => x.Uid == Client.Uid);
        if (p.Uid == Client.Uid) return "本机";
        if (me?.Resources == null || p.Resources == null) return "暂无信息";
        if (me.Resources.DlcFlags != p.Resources.DlcFlags) return "DLC 不同";
        if (!me.Resources.PackIds.OrderBy(x => x).SequenceEqual(p.Resources.PackIds.OrderBy(x => x))) return "扩展不同";
        if (p.Progress.Day > 0 && me.Progress.Day > 0 && me.Progress.Day != p.Progress.Day) return "日期不同";
        return "扩展一致";
    }

    private static string Key() => $"{Room.MaxPlayers}/{Room.Joinable}/" + string.Join("|", Room.Members.Select(p => $"{p.Uid},{p.Name},{p.Stage},{p.Progress},{Status(p)}"));
    private static void Members()
    {
        Show(Page.Room, $"联机房间    {Room.Members.Length} / {Room.MaxPlayers}");
        roster = Key();
        var players = Room.Members;
        if (first >= players.Length) first = 0;
        roomStatus = Line(Summary, 163, 82, 670, 30);
        roomStatus.color = Tea;
        Option("Copy", "房间地址", 760, 150, 250, Addresses, 70);
        int row = 0;
        foreach (var p in players.Skip(first).Take(4))
        {
            int y = 237 + row++ * 69;
            Line((p.Uid == Room.Host ? "房主  " : "成员  ") + Name(p), y, 80, 330, 30);
            Line(Status(p), y, 405, 222, 28).color = Tea;
            Line(Compare(p), y, 620, 184, 28);
            Option("Member" + p.Uid, p.Uid == Client.Uid ? "自己" : "详情", 827, y, 176, () => Member(p.Uid), 60);
        }
        if (players.Length > 4) Option("Page", "换页", 806, 58, 190, () => { first = first + 4 >= players.Length ? 0 : first + 4; Members(); }, 64);
        if (IsRoomHost && GameFlow.LocalScene == Common.UI.Scene.IzakayaPrepScene && PlayerManager.LocalIsPrepOver && !PrepSceneManager.IsYuyukoChallenge)
            Option("Continue", "继续营业", 84, 530, 270, () => Confirm("不等其余成员备菜，直接开始营业？", () =>
            {
                if (PrepSceneManager.ContinuePrep()) Close(); else Home();
            }));
        else if (IsRoomHost) Option("Options", "房间设置", 84, 530, 270, Settings);
        else Option("Packs", "资源包", 84, 530, 270, () => Packs(Client.Uid));
        Option("Leave", "退出房间", 411, 530, 280, () => Confirm(IsRoomHost ? "关闭房间并断开所有成员？" : "断开与房间的连接？", () => { Stop(); Home(); }));
        Option("Close", "返回游戏", 743, 530, 268, Close);
        hint.text = GameFlow.Stage == GameStage.MainMenu
            ? "返回游戏后可各自读档，读档期间会保持连接。"
            : "点击「详情」查看队友的地图和资源包。联机菜单不会暂停营业。";
    }

    private static void Addresses()
    {
        Show(Page.Sub, "房间地址", Home);
        string[] endpoints;
        try { endpoints = HasLocalServer ? LanDiscovery.Addresses().Select(ip => $"{ip}:{CurrentPort}").ToArray() : new[] { $"{Address}:{CurrentPort}" }; }
        catch (Exception ex) { Log.Warning(ex.Message); endpoints = []; }
        if (endpoints.Length == 0) endpoints = [$"127.0.0.1:{CurrentPort}"];
        int i = 0;
        foreach (string addr in endpoints.Take(5))
            Option("Copy" + i, LiveModeManager.IsActive ? "复制地址" : addr + "     复制", 102, 178 + i++ * 68, 890, () => { GUIUtility.systemCopyBuffer = addr; hint.text = "地址已复制"; }, 64);
        Option("Back", "返回", 355, 532, 390, Home);
        hint.text = HasLocalServer ? "选择与队友同一局域网的地址。127.0.0.1 仅适用于本机。" : "点击地址复制，发送给同伴即可。";
    }

    private static void Member(int uid)
    {

        var p = Room.Members.FirstOrDefault(x => x.Uid == uid);
        if (p == null) { Home(); return; }
        inspected = uid;
        Show(Page.Player, "成员详情", Home);
        Line(Name(p) + "    UID " + uid, 180);
        Line(Status(p) + "    " + (p.Map == MapLabel.Unknown ? "" : p.Map.GetDisplayName()) + "    " + Compare(p), 256);
        Option("Packs", "资源包", 89, 372, 283, () => Packs(uid));
        if (uid == Client.Uid)
        {
            Option("Rename", "修改昵称", 402, 372, 295, Rename);
            Option("Back", "返回", 346, 506, 408, Home);
            return;
        }
        if (GameFlow.IsPureDay)
            Option("Travel", "传送到队友", 402, 372, 295, () => { bool ok = true; LegacyCommands.Teleport(uid.ToString(), s => { ok = false; hint.text = s; }); if (ok) Close(); });
        if (GameFlow.Stage == GameStage.Work) Option("Pot", "扔锅", 402, 372, 295, () => hint.text = CookPartnerMessage.TrySend(uid) ? "已扔锅" : "当前无法扔锅");
        if (IsRoomHost) Option("Kick", "移出房间", 723, 372, 287, () => Confirm("确认移出 " + Name(p) + "？", () => { if (IsRoomHost && PlayerManager.Peers.ContainsKey(uid)) Kick(uid); Home(); }));
        Option("Back", "返回", 346, 506, 408, Home);
    }

    private static void Packs(int uid, int offset = 0)
    {
        Show(Page.Sub, "资源包版本", Home);
        var p = Room.Members.FirstOrDefault(x => x.Uid == uid);
        var packs = p?.Resources?.PackIds ?? [];
        Line(p == null ? "成员已离开" : Name(p) + "   DLC   " + p.Resources?.DlcFlags, 165, 80, 940, 28);
        int i = 0;
        foreach (var pack in packs.Skip(offset).Take(5)) Line(pack, 236 + i++ * 54, 82, 940, 28);
        if (packs.Length == 0) Line("未登记扩展包", 272);
        if (packs.Length > 5) Option("Next", "下一页", 110, 519, 383, () => Packs(uid, offset + 5 >= packs.Length ? 0 : offset + 5));
        Option("Back", "返回", 550, 519, 405, Home);
    }

    private static void Confirm(string prompt, Action yes)
    {
        Show(Page.Sub, "请确认", Home);
        Line(prompt, 270, 88, 924, 37, true);
        Option("Back", "取消", 130, 463, 390, Home);
        Option("Confirm", "确定", 580, 463, 390, yes);
    }

    private static void Tick()
    {
        int port = HasLocalServer && IsRoomHost && ConfigManager.Advertise.Value ? CurrentPort : 0;
        try
        {
            if (advertised != port)
            {
                advertised = port; beacon?.Dispose(); beacon = null;
                if (port != 0) beacon = new(port);
            }
            beacon?.Poll();
        }
        catch (Exception e) { beacon?.Dispose(); beacon = null; Log.Warning($"LAN discovery: {e.Message}"); }
        if (badge != null && IsInRoom)
        {
            int waiting = State.Players.Count(p => p.Progress.Story || GameFlow.Stage == GameStage.Preparation && !Ready(p));
            badge.text = waiting > 0 ? $"等待 {waiting} 人" : $"联机  {Room.Members.Length} 人";
        }
        if (badge != null && !IsInRoom) badge.text = IsConnecting ? "连接中" : "多人联机";
        if (!Visible) return;
        if (membership != RoomMembershipId || page == Page.Connecting && !IsConnecting ||
            page == Page.Player && !Room.Members.Any(p => p.Uid == inspected)) { Home(); return; }
        if (lastError != LastNotice) { lastError = LastNotice; hint.text = lastError; }
        if (page == Page.Room && roomStatus != null) roomStatus.text = Summary;
        if (page == Page.Room && roster != Key()) { int index = selected; Members(); selected = Math.Min(index, choices.Count - 1); }
        if (search != null)
        {
            try
            {
                search.Poll();
                string key = string.Join("|", search.Rooms);
                if (key != discovered) { discovered = key; found = search.Rooms.ToArray(); Servers(true, 0); }
                if (Time.unscaledTime >= until) { scanning = false; StopSearch(); if (key == "") Servers(true, 0); }
            }
            catch (Exception e) { StopSearch(); hint.text = "局域网搜索失败，请直接连接"; Log.Warning(e.Message); }
        }
    }
}
