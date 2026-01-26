using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SgrYuki.Utils;

namespace MetaMystia;

[AutoLog]
public static partial class MpManager
{
    public enum ROLE
    {
        Host,
        Client,
        Both
    }

    #region Const Values
    private const int TCP_PORT = 40815;
    public const long SERVER_ID = 0;
    public const long NOT_CONNECTED_CLIENT_ID = -1;
    private const string SyncActionCommandID = "SyncAction";
    #endregion

    #region Multiplayer Related Values
    public static string PlayerId { get; set { field = value; Log.Info($"Player ID set to: {value}"); } } = Environment.MachineName;
    public static long ClientId => IsHost ? SERVER_ID : client?.ClientId ?? NOT_CONNECTED_CLIENT_ID;
    public static PlayerCharacter.Type CharacterType = PlayerCharacter.Type.Mystia;
    public static ConcurrentDictionary<long, PeerManager> Peers = [];    // ClientId => PeerManager
    public static List<PeerManager> PeerList => [.. Peers.Values];
    public static int ConnectedPlayersCount => Peers.Count;
    public static int AllPlayersCount => Peers.Count + 1;
    private static ConcurrentHashSet<PlayerCharacter.Type> PeerCharacterSet = new();

    public static string GetIdentifierCHS() => GetIdentifierCHS(ClientId);
    public static string GetIdentifier(long clientId) => Peers.ContainsKey(clientId) ? Peers[clientId].Identifier : $"{CharacterType.GetCharacter().Name}-{PlayerId}";
    public static string GetIdentifierCHS(long clientId) => Peers.ContainsKey(clientId) ? Peers[clientId].CharacterNameCHS : CharacterType.GetCharacter().NameCHS;

    #endregion

    private static TcpServer server = null;
    private static TcpClientWrapper client = null;
    private static ROLE Role;
    public static bool IsRunning { get; private set; }
    public static bool IsHost => Role == ROLE.Host || Role == ROLE.Both;
    public static bool IsClient => Role == ROLE.Client;
    private static bool IsConnecting = false;
    public static bool IsConnected => (IsHost ? server?.HasAliveClient : client?.IsConnected) ?? false;
    public static bool IsConnectedClient => IsConnected && IsClient;
    public static bool IsConnectedHost => IsConnected && IsHost;
    public static string RoleTag => IsHost ? "[S]" : "[C]";
    public static string RoleName => IsHost ? "Host" : "Client";

    private static ConcurrentDictionary<int, long> pingSendTimes = new();
    public static long TimestampNow => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public static long TimeOffset = 0;
    public static long GetSynchronizedTimestampNow => TimestampNow - TimeOffset;
    private static int _pingId = 0;

    #region SinglePlay GamePlay Getters
    public static Common.UI.Scene LocalScene => MystiaManager.Scene;
    public static List<string> ActiveDLCLabel => DLCManager.ActiveDLCLabel;
    public static bool InStory => Common.SceneDirector.Instance.playableDirector.state == UnityEngine.Playables.PlayState.Playing || Common.SceneDirector.Instance.playableDirector.state == UnityEngine.Playables.PlayState.Delayed;
    public static bool ShouldSkipAction => !IsConnected || InStory || IsSwappingMap;
    public static bool InputAvailable => Common.UI.UniversalGameManager.IsInputEnabled;
    public static string GameVersion => Common.LoadingSceneManager.VersionData;
    public static string ModVersion => MyPluginInfo.PLUGIN_VERSION;
    public static Language Language => Common.UI.EscapeUtility.EscConfigPannel.CurrentSettings.CurrentLanguage.GetLanguage();

    public static bool IsSwappingMap => DaySceneManagerPatch.SwappingMap;
    #endregion

    #region Multiplayer GamePlay Getters
    public static bool PeerServerOutWorkScene => IsConnectedClient
        && (Peers[SERVER_ID].ExtraScene == ExtraScene.HakugyokurouChallenge_IzakayaConfig
            || Peers[SERVER_ID].ExtraScene == ExtraScene.HakugyokurouChallenge_Finished
            || Peers[SERVER_ID].Scene != Common.UI.Scene.WorkScene);
    public static float MultiplayerTipModifier => AllPlayersCount switch
    {
        1 => 1.0f,  // 4 min = 4 + time pause
        2 => 0.8f,  // 9 min = 7.2
        3 => 0.75f, // 11 min = 8.25
        4 => 0.68f, // 13 min = 8.84
        _ => 0.6f
    };
    public static float MultiplayerFundModifier => AllPlayersCount switch
    {
        1 => 1.0f,  // 4 min = 4 + time pause
        2 => 0.9f,  // 9 min = 8.1
        3 => 0.85f, // 11 min = 9.35
        4 => 0.8f,  // 13 min = 10.4
        _ => 0.7f
    };
    public static int WorkTimeModifier => AllPlayersCount switch
    {
        1 => 4 * 60,
        2 => 9 * 60,
        3 => 11 * 60,
        4 => 13 * 60,
        _ => 15
    };

    #endregion

    private static readonly ConcurrentDictionary<MapVote, int> izakayaVotes = [];
    private static readonly ConcurrentHashSet<long> dayOverSet = new();


    public static PlayerCharacter.Type GetPeerAvailableCharacter()
    {
        var cha = PlayerCharacter.CharacterTypeList
            .Where(PeerCharacterAvailable)
            .ToList()[0];
        PeerCharacterSet.Add(cha);
        return cha;
    }

    // Do not allow Kyouko to be selected because always allocate Kyouko to the host
    public static bool PeerCharacterAvailable(PlayerCharacter.Type type) => !PeerCharacterSet.Contains(type) && type != PlayerCharacter.Type.Kyouko;

    public static void SwitchRole()
    {
        Log.Message($"Switching role from {Role} to {(IsHost ? "Client" : "Host")}");
        if (IsHost)
        {
            server?.Stop();
            server = null;
            Role = ROLE.Client;
        }
        else
        {
            client?.Close();
            server = new(TCP_PORT);
            server.Start();
            Role = ROLE.Host;
        }
    }

    public static bool Start(ROLE r = ROLE.Host)
    {
        if (!Plugin.AllPatched)
        {
            PluginManager.Console.LogToConsole($"Cannot start multiplayer, patch failure!\n{DumpDebugText()}");
            Log.Fatal($"Cannot start multiplayer, patch failure!\n{DumpDebugText()}");
            return false;
        }

        if (IsRunning)
        {
            Log.LogWarning("MpManager is already running");
            return true;
        }

        IsRunning = true;
        Role = r;
        Log.Info(DumpDebugText());
        switch (r)
        {
            case ROLE.Host:
                server = new(TCP_PORT);
                server.Start();
                Log.LogInfo("Starting MpManager as host");
                break;
            case ROLE.Client:
                Log.LogInfo("Starting MpManager as client");
                break;
            default:
                server = new(TCP_PORT);
                server.Start();
                Log.LogInfo("Starting MpManager as host");
                break;
        }
        Notify.ShowOnNextAvailableScene($"联机系统：已启动");
        return true;
    }

    public static void Stop()
    {
        if (!IsRunning)
            return;

        Log.LogInfo("Stopping MpManager");
        IsRunning = false;

        try
        {
            server?.Stop();
            server = null;
            client?.Close();
            client = null;
            Peers.Clear();
            Initialize();
        }
        catch (Exception e)
        {
            Log.LogError($"Error stopping: {e.Message}");
        }
        Log.LogInfo("MpManager has stopped");
    }

    public static void Initialize()
    {
        Log.LogInfo($"MpManager initialized");
        MystiaManager.Initialize();
        izakayaVotes.Clear();
        dayOverSet.Clear();
        foreach (var (_, v) in Peers)
        {
            v.Initialize();
        }
    }

    public static bool Restart()
    {
        Stop();
        return Start(Role);
    }

    public static async Task<bool> ConnectToPeerAsync(string peerIp, int port = TCP_PORT)
    {
        if (!IsRunning && !Start(ROLE.Client))
        {
            return false;
        }

        if (IsConnected)
        {
            Log.LogWarning("[C] Already connected to a peer. Please disconnect first.");
            return false;
        }

        if (IsConnecting)
        {
            Log.LogWarning("[C] Now try connecting to a peer, please wait..");
            return false;
        }

        try
        {
            IsConnecting = true;
            if (IsHost && Role != ROLE.Both)
            {
                SwitchRole();
            }
            client?.Close();

            PluginManager.Console.LogToConsole(TextId.MpConnecting.Get(peerIp, port));
            Notify.ShowOnMainThread(TextId.MpConnecting.Get(peerIp, port));
            Log.LogInfo($"[C] Connecting to {peerIp}:{port}...");

            client = new(peerIp, port);
            await client.StartAsync();
            Log.LogMessage($"[C] Successfully connected to peer {peerIp}:{port}");

            return true;
        }
        catch (Exception e)
        {
            Log.LogError($"[C] Error connecting to peer: {e.Message}");
            return false;
        }
        finally
        {
            IsConnecting = false;
        }
    }

    public static void OnConnected(long peerId, PeerManager peer)
    {
        // Notify this player who already in the server
        if (IsConnectedHost)
        {
            foreach (var (pid, peerMgr) in Peers)
            {
                SendToPeer(peerId, NetPacket.FromSingleAction(new ClientJoinAction(GameInfo.FromPeerManager(peerMgr), pid)));
            }
        }
        if (IsClient && peerId == SERVER_ID)
        {
            CommandScheduler.Enqueue(
                executeWhen: () => LocalScene == Common.UI.Scene.DayScene,
                executeInfo: $"update character on connected",
                execute: () =>
                {
                    MystiaManager.StoreOriginalCharacterSprite();
                    MystiaManager.UpdateCharacterSprite();
                },
                timeoutSeconds: 120
            );
        }
        Log.Message($"Peer id {peerId}, {peer.Identifier} connected");
        CommandScheduler.Enqueue(
            executeWhen: () => peer.GetCharacterUnit() != null,
            execute: () =>
            {
                if (!InStory)
                {
                    peer.EnableCollision(true);
                }
                peer.GetCharacterComponent()?.UpdateIcon(false);
            });

        // PeerList.ForEach((existed) => PeerManager.IgnoreCollision(existed.GetCharacterUnit(), peer.GetCharacterUnit(), true));
        Peers[peerId] = peer;
        PeerCharacterSet.Add(peer.CharacterType);

        SceneTransitAction.Send(LocalScene);
        CommandScheduler.EnqueueInterval(SyncActionCommandID, 0.5f, SyncAction.Send);
        Notify.ShowExternOnMainThread($"联机系统：已连接到 {peer.Identifier}！");

        // Notify everyone already connected
        BroadcastExcept(peerId, NetPacket.FromSingleAction(new ClientJoinAction(GameInfo.FromPeerManager(peer), peerId)));
    }

    public static void OnReconnected(long id, PeerManager peer) => OnConnected(id, peer);

    public static void OnDisconnectedFromHost()
    {
        Log.Message($"OnDisconnectedFromHost called");
        if (Peers.IsEmpty) return;
        foreach (var (id, peer) in Peers)
        {
            Notify.ShowExternOnMainThread($"联机系统：与 {GetIdentifier(id)} 的连接已断开！");
            CommandScheduler.Enqueue(
                executeWhen: () => peer.GetCharacterUnit() != null,
                execute: () =>
                {
                    peer.EnableCollision(false);
                    peer.GetCharacterComponent()?.UpdateIcon(true);
                }
            );
        }
        CommandScheduler.EnqueueWithNoCondition(() =>
        {
            MystiaManager.RestoreCharacterSprite();
            PeerManager.RestoreKyoukoSprite();
            MystiaManager.RestoreWorkScenePortrayal();
            NightScene.EventUtility.EventManager.Instance?.GetWholeNightTime = WorkSceneManager.GetWholeNightTimeOriginal;
        });
        CommandScheduler.CancelInterval(SyncActionCommandID);

        Peers.Clear();
    }

    public static void OnDisconnectedFromClient(long id)
    {
        Log.Message($"OnDisconnectedFromClient called with id={id}");

        Notify.ShowExternOnMainThread($"联机系统：与 {GetIdentifier(id)} 的连接已断开！");
        BroadcastExcept(id, NetPacket.FromSingleAction(new ClientLeftAction(id)));
        PeerCharacterSet.Remove(Peers[id].CharacterType);
        Peers.Remove(id, out _);
        if (Peers.IsEmpty)
        {
            CommandScheduler.CancelInterval(SyncActionCommandID);
            NightScene.EventUtility.EventManager.Instance?.GetWholeNightTime = WorkSceneManager.GetWholeNightTimeOriginal;
        }
    }

    public static void OnAction(NetAction action) => action.OnReceived();
    public static void OnAction(long clientId, NetAction action)
    {
        OnAction(action);
        if (action is PingAction or PongAction or ClientJoinAction or ClientLeftAction)
        {
            return;
        }
        BroadcastExcept(clientId, NetPacket.FromSingleAction(action));
    }

    public static void SendToHostOrBroadcast(NetPacket packet)
    {
        if (IsConnected)
        {
            packet.GetFirstAction().LogActionSend(false);
            if (Role == ROLE.Both)
            {
                server.Broadcast(packet);
                client.Send(packet);
                return;
            }
            if (IsHost)
            {
                server.Broadcast(packet);
            }
            else
            {
                client.Send(packet);
            }
        }
    }

    public static void SendToPeer(long clientId, NetPacket packet)
    {
        if (IsConnected)
        {
            packet.GetFirstAction().LogActionSend(false);
            if (Role == ROLE.Both)
            {
                server.Send(clientId, packet);
                client.Send(packet);
                return;
            }
            if (IsHost)
            {
                server.Send(clientId, packet);
            }
            else
            {
                client.Send(packet);
            }
        }
    }

    /// <summary>
    /// Broadcast the packet to all peers except senderId. If the caller is client, nothing will happen.
    /// </summary>
    /// <param name="senderId"></param>
    /// <param name="packet"></param>
    public static void BroadcastExcept(long senderId, NetPacket packet)
    {
        if (IsConnectedHost)
        {
            server.SendWhere((session) => session.ClientId != senderId, packet);
        }
    }

    public static void DisconnectPeer(long clientId)
    {
        if (IsConnectedHost)
        {
            server.CloseSession(clientId);
            Log.LogMessage($"Disconnected with client {clientId}");
        }
    }
    public static void DisconnectPeer()
    {
        if (IsConnectedClient)
        {
            client.Close();
            Log.LogMessage("Disconnected with server");
        }
    }

    /// <summary>
    /// Peer A -> Ping -> Peer B
    /// Peer A <- Pong <- Peer B
    /// Peer A calculates latency
    /// </summary>
    public static void SendPing(long clientId)
    {
        if (!IsConnected) return;
        var t = TimestampNow;
        int id = _pingId++;
        pingSendTimes[id] = t;
        SendToPeer(clientId, PingAction.CreatePingPacket(id));
    }

    public static void SendPong(long clientId, int id)
    {
        SendToPeer(clientId, PongAction.CreatePongPacket(id));
    }

    public static void UpdateLatency(long clientId, int id)
    {
        if (!pingSendTimes.TryRemove(id, out long t)) return;
        Peers[clientId].Latency = (TimestampNow - t) / 2;
    }

    public static string GetStatus()
    {
        StringBuilder status = new();
        status.AppendLine($"Mystia ID: {PlayerId}");
        status.AppendLine($"Local Port: {TCP_PORT}");
        status.AppendLine($"Running: {(IsRunning ? "Yes" : "No")}");
        status.AppendLine($"Connected: {(IsConnected ? "Yes" : "No")}");
        if (IsConnected)
        {
            foreach (var (_, peer) in Peers)
            {
                status.AppendLine();
                status.AppendLine($"{peer.CharacterName} ID: {peer.MachineId}");
                status.AppendLine($"Address: {peer.IPAddress ?? "<Unknown>"}");
                status.AppendLine($"Latency: {peer.Latency} ms");
            }
        }

        return status.ToString();
    }

    public static string GetBriefStatus()
    {
        if (!Plugin.AllPatched)
        {
            return "Patch failure!!! The game will not function normally! Please remove the mod or contact mod developer!";
        }
        if (!IsRunning)
        {
            return "Multiplayer: Off";
        }
        if (IsConnected)
        {
            StringBuilder sb = new();
            sb.Append($"Multiplayer: {RoleTag} Connected to ");
            foreach (var (id, peer) in Peers)
            {
                sb.AppendLine($"[{id}] {peer.Identifier}({peer.IPAddress}) [{peer.GameplayStatus}] [{peer.MapLabel.GetMapLabelNameCN()}] {peer.Latency} ms");
            }
            return sb.ToString();
        }
        else
        {
            return $"Multiplayer: On (Not connected) as {RoleName}";
        }
    }

    public static string DumpDebugText()
    {
        StringBuilder sb = new();
        sb.AppendLine($"{DateTimeOffset.Now}, {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}");
        sb.AppendLine($"{GameVersion}, {PluginManager.Label}");
        sb.AppendLine(GetBriefStatus());
        sb.AppendLine($"DLC: {string.Join(", ", ActiveDLCLabel)}");
        return sb.ToString();
    }

    public static void OnSceneTransit(Common.UI.Scene newScene)
    {
        Log.Message($"LocalScene transit from {LocalScene} -> {newScene}");
        SceneTransitAction.Send(newScene);
        MystiaManager.Status.Scene = newScene;
    }

    public static int MapVote(MapVote vote, long clientId)
    {
        var previousVote = Peers.ContainsKey(clientId) ? Peers[clientId].IzakayaVote : MystiaManager.IzakayaVote;
        Log.Message($"{GetIdentifier(clientId)} voted {vote}, previous vote {previousVote}");
        if (previousVote != null)
        {
            izakayaVotes.AddOrUpdate(previousVote, 1, (_, old) => old - 1);
            if (izakayaVotes[previousVote] == 0)
            {
                izakayaVotes.TryRemove(previousVote, out int _);
            }
        }
        var res = izakayaVotes.AddOrUpdate(vote, 1, (_, old) => old + 1);
        return res;
    }

    public static void IfDecidedMapThenTransit()
    {
        if (!IsConnectedHost) return;
        foreach (var (v, count) in izakayaVotes)
        {
            Log.Info($"map {v}, votes {count}");
            if (count == Peers.Count + 1)
            {
                MapDecidedAction.Broadcast(v);

                // For host who will not receive map decided
                MapDecidedAction.ShowDialogAndEnterPrepSceneOnMainThread(v);
                izakayaVotes.Clear();
                return;
            }
        }
    }

    public static void DayOver(long clientId)
    {
        if (!IsConnectedHost) return;
        Log.Message($"{GetIdentifier(clientId)} dayover");
        dayOverSet.Add(clientId);
        if (dayOverSet.Count == Peers.Count + 1)
        {
            ReadyAction.Broadcast(ReadyType.DayOver);

            // For host who will not receive DayOver allready
            CommandScheduler.EnqueueWithNoCondition(() => Dialog.ShowReadyDialog(true, DaySceneManagerPatch.OnDayOver));
            dayOverSet.Clear();
        }
    }

    public static void PrepOver(long clientId)
    {
        if (!IsConnectedHost) return;
        Log.Message($"{GetIdentifier(clientId)} prep over");
        if (clientId == SERVER_ID)
        {
            MystiaManager.Status.IsPrepOver = true;
        }
        else
        {
            Peers[clientId].Status.IsPrepOver = true;
        }

        if (PeerList.All((peer) => peer.IsPrepOver) && MystiaManager.IsPrepOver)
        {
            ReadyAction.Broadcast(ReadyType.PrepOver);

            // For host who will not receive PrepOver allready
            CommandScheduler.EnqueueWithNoCondition(IzakayaConfigPannelPatch.PrepOver);
            MystiaManager.Status.IsPrepOver = false;
            PeerList.ForEach((peer) => peer.Status.IsPrepOver = false);
        }
    }
}
