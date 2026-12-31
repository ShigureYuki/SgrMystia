using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

using MemoryPack;

using Common.UI;
using GameData.Core.Collections.CharacterUtility;

using SgrMystia;
using SgrMystia.Network;

try { await Checks.Run(); }
catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; }

static partial class Checks
{
    static readonly List<Client> clients = [];
    static readonly MessageRule[] rules = [new(1, [Route.Session], RoomScoped: false), new(2, [Route.Host]), new(3, [Route.Room, Route.Player], HostOnly: true), new(4, [Route.Room, Route.Player])];
    static int checks;
    static Player Player(string name, ResourceDataBase? resources = null) => new()
    {
        Name = name, Scene = Scene.DayScene, Stage = GameStage.Day, Skin = new() { SelectedType = CharacterSkinSets.SelectedType.Default },
        Resources = resources ?? new() { DlcFlags = DlcPack.Core, PackIds = ["test.pack"] },
        Motion = new() { X = 7, DirectionX = 1, Speed = 2, Map = MapLabel.Home }
    };
    static void Assert(bool value, string description)
    { if (!value) throw new Exception(description); checks++; Console.WriteLine("PASS " + description); }
    static async Task Pump(Task task, int milliseconds = 10000)
    {
        var end = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (!task.IsCompleted && DateTime.UtcNow < end)
        { foreach (var c in clients.ToArray()) c.DispatchPending(); await Task.Delay(2); }
        if (!task.IsCompleted) throw new TimeoutException("Verification pump timeout");
        await task;
        foreach (var c in clients.ToArray()) c.DispatchPending();
    }
    static async Task Until(Func<bool> condition)
    {
        var end = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < end)
        { foreach (var c in clients.ToArray()) c.DispatchPending(); await Task.Delay(2); }
        if (!condition()) throw new Exception("Condition timeout");
    }
    static async Task<Client> Connect(Server server, string name, Versions? versions = null, ResourceDataBase? resources = null)
    {
        var c = new Client(versions); clients.Add(c);
        await Pump(c.ConnectAsync(new(IPAddress.Loopback, server.Endpoint.Port), Player(name, resources)));
        return c;
    }
    static Task Attempt(Server server, string name)
    {
        var client = new Client();
        clients.Add(client);
        return client.ConnectAsync(server.Endpoint, Player(name));
    }

    static async Task<string> Failure(Task task)
    {
        try { await Pump(task); return "UnexpectedSuccess"; }
        catch (NetworkException e) { return e.Code.ToString(); }
        catch (OperationCanceledException) { return "Cancelled"; }
        catch (TimeoutException) { return "Timeout"; }
    }
    static async Task<Frame> Read(TcpClient tcp)
    {
        using var deadline = new CancellationTokenSource(3000);
        var head = new byte[4]; await Connection.ReadExactly(tcp.GetStream(), head, deadline.Token);
        var body = new byte[BinaryPrimitives.ReadInt32LittleEndian(head)];
        await Connection.ReadExactly(tcp.GetStream(), body, deadline.Token); return Protocol.Decode(body);
    }
    static async Task WaitCount(Server server, int count)
    {
        for (int n = 0; n < 500; n++)
        { if ((await server.GetSnapshotAsync()).Players.Length == count) return; await Task.Delay(2); }
        throw new Exception("Server count timeout");
    }

    internal static async Task Run()
    {
        await LatencyChecks();
        ResourceTables();
        await RoomCodes();
        await RoomExits();
        await PresenceLogs();
        await ForwardedMessageChecks();
        await ChatFiltering();
        await Administration();
        await Retirement();
        await ServerChat();
        await WelcomeAndReload();
        RegisteredResources();
        await IncrementalResources();
        await QueueDiagnostics();
        await ErrorDetails();
        await Stages();
        await StationaryHostSnapshot();
        await PlayerLocations();
        await RoomMenuChecks();
        await Lan();
        await LargeSnapshots();
        await Isolation();
        await Lifecycle();
        foreach (var c in clients) c.Dispose();
        Console.WriteLine($"ALL PASS ({checks} assertions)");
    }
}
