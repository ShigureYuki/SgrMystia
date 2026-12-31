using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace SgrMystia.Network;

// LAN hosts answer a small, fixed discovery query. No player or save data leaves the host.
public sealed class LanDiscovery : IDisposable
{
    private const int Port = 40816;
    private const string Query = "SgrMystia/2 find";
    private const string Reply = "SgrMystia/2 ";
    private readonly UdpClient socket = new(AddressFamily.InterNetwork);
    private readonly int gamePort;
    private long lastReply;
    public List<string> Rooms { get; } = [];

    public static IEnumerable<string> Addresses() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork && Private(a))
            .Select(a => a.ToString()).Distinct();

    private static bool Private(IPAddress a)
    {
        var b = a.GetAddressBytes();
        return b[0] is 10 or 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and < 32;
    }

    public LanDiscovery(int hostPort = 0)
    {
        gamePort = hostPort;
        try
        {
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, hostPort == 0 ? 0 : Port));
            socket.Client.Blocking = false;
            if (hostPort != 0) return;
            socket.EnableBroadcast = true;
            var query = Encoding.ASCII.GetBytes(Query);
            socket.Send(query, query.Length, new IPEndPoint(IPAddress.Broadcast, Port));
            socket.Send(query, query.Length, new IPEndPoint(IPAddress.Loopback, Port));
        }
        catch { Dispose(); throw; }
    }

    public void Poll()
    {
        IPEndPoint? source = null;
        for (int i = 0; i < 8 && socket.Client.Poll(0, SelectMode.SelectRead); i++)
        {
            var data = socket.Receive(ref source);
            if (source == null || !Private(source.Address) || data.Length > 32) continue;
            string line = Encoding.ASCII.GetString(data);
            if (gamePort != 0)
            {
                if (line != Query || Environment.TickCount64 - lastReply < 25) continue;
                lastReply = Environment.TickCount64;
                var answer = Encoding.ASCII.GetBytes(Reply + gamePort);
                socket.Send(answer, answer.Length, source);
            }
            else if (Rooms.Count < 32 && source.Port == Port && line.StartsWith(Reply, StringComparison.Ordinal)
                && ushort.TryParse(line[Reply.Length..], out var port) && port > 0)
            {
                string address = $"{source.Address}:{port}";
                if (!Rooms.Contains(address)) Rooms.Add(address);
            }
        }
    }

    public void Dispose() => socket.Dispose();
}
