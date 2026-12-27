using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

// What other players need in order to draw you.
public struct PlayerState
{
    public Vector3 Pos, Vel;
    public float Yaw, Height;
    public bool Sliding;
    public HookState Left, Right;

    public readonly void Write(BinaryWriter w)
    {
        Put(w, Pos); Put(w, Vel);
        w.Write(Yaw); w.Write(Height); w.Write(Sliding);
        Left.Write(w); Right.Write(w);
    }

    public static PlayerState Read(BinaryReader r) => new()
    {
        Pos = Get(r), Vel = Get(r),
        Yaw = r.ReadSingle(), Height = r.ReadSingle(), Sliding = r.ReadBoolean(),
        Left = HookState.Read(r), Right = HookState.Read(r),
    };

    public static void Put(BinaryWriter w, Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
    public static Vector3 Get(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}

public struct HookState
{
    public bool Active;
    public Vector3 Anchor;
    public float Travel;

    public readonly void Write(BinaryWriter w) { w.Write(Active); PlayerState.Put(w, Anchor); w.Write(Travel); }

    public static HookState Read(BinaryReader r) =>
        new() { Active = r.ReadBoolean(), Anchor = PlayerState.Get(r), Travel = r.ReadSingle() };
}

public class RemotePlayer
{
    public PlayerState State;       // last one received
    public Vector3 Pos;             // smoothed, for drawing
    public float Yaw, Age;
}

// LAN play over UDP. Everyone moves their own character; the host only passes states on.
// Joining needs no IP: the client broadcasts until a host answers.
public class LanSession : IDisposable
{
    const int Port = 47777, Magic = 0x3154564E;   // "NVT1": change it when the packet layout changes
    const float SendStep = 1f / 60, Timeout = 3;

    public readonly Dictionary<int, RemotePlayer> Players = new();
    public bool Hosting { get; private set; }
    public bool Active => socket != null;

    readonly int id = Random.Shared.Next();                  // tells players apart
    readonly Dictionary<int, IPEndPoint> clients = new();    // host only
    readonly List<IPEndPoint> search = new();                // client only: where to look for a host
    IPEndPoint host;                                         // client only: null while searching
    Socket socket;
    float sendTimer, hostAge;
    string error;

    public string Status => error ?? (!Active ? "H: HOST  J: JOIN"
        : Hosting ? $"HOSTING  PLAYERS {Players.Count + 1}"
        : host == null ? "SEARCHING FOR HOST..."
        : $"JOINED  PLAYERS {Players.Count + 1}");

    public void Host() => Open(true, null);

    // address is only needed when broadcast is blocked
    public void Join(string address = null) => Open(false, address);

    void Open(bool hosting, string address)
    {
        Dispose();
        try
        {
            socket = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
            if (OperatingSystem.IsWindows())     // otherwise one closed peer makes receive throw on Windows
                socket.IOControl(unchecked((int)0x9800000C), new byte[4], null);
            socket.Bind(new IPEndPoint(IPAddress.Any, hosting ? Port : 0));
            socket.EnableBroadcast = true;
            Hosting = hosting;
            if (hosting) return;
            if (address != null) search.Add(new(IPAddress.Parse(address), Port));
            else
                foreach (var a in Broadcasts()) search.Add(new(a, Port));
        }
        catch (Exception e) when (e is SocketException or FormatException)
        {
            Dispose();
            error = hosting ? $"CAN'T HOST: PORT {Port} IS BUSY" : "CAN'T JOIN";
        }
    }

    // Every adapter's broadcast address (virtual adapters can swallow 255.255.255.255),
    // plus loopback so two windows on one PC can play together.
    static IEnumerable<IPAddress> Broadcasts()
    {
        var list = new List<IPAddress> { IPAddress.Loopback, IPAddress.Broadcast };
        try
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var u in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(u.Address)) continue;
                    var ip = u.Address.GetAddressBytes();
                    var mask = u.IPv4Mask.GetAddressBytes();
                    for (int i = 0; i < 4; i++) ip[i] |= (byte)~mask[i];
                    list.Add(new(ip));
                }
            }
        }
        catch (NetworkInformationException) { }   // the plain broadcast still works
        return list;
    }

    // Once per frame: receive, forget silent players, smooth, send.
    public void Update(in PlayerState me, float dt)
    {
        if (!Active) return;
        Receive();

        foreach (var (key, p) in Players)
        {
            p.Age += dt;
            if (p.Age > Timeout) { Players.Remove(key); clients.Remove(key); continue; }
            // move at the reported speed and ease toward where they should be by now
            var goal = p.State.Pos + p.State.Vel * MathF.Min(p.Age, .1f);
            p.Pos += p.State.Vel * MathF.Min(dt, .1f);
            float k = 1 - MathF.Exp(-15 * dt);
            p.Pos = Vector3.DistanceSquared(p.Pos, goal) > 100 ? goal : Vector3.Lerp(p.Pos, goal, k);
            p.Yaw += MathHelper.WrapAngle(p.State.Yaw - p.Yaw) * k;
        }

        hostAge += dt;
        if (host != null && hostAge > Timeout) { host = null; Players.Clear(); }   // search again

        sendTimer += dt;
        if (sendTimer < SendStep) return;
        sendTimer %= SendStep;
        var data = Pack(id, me);
        if (Hosting)
            foreach (var to in clients.Values) Send(data, to);
        else if (host != null) Send(data, host);
        else
            foreach (var to in search) Send(data, to);
    }

    static byte[] Pack(int id, in PlayerState s)
    {
        var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write(Magic); w.Write(id); s.Write(w);
        return stream.ToArray();
    }

    void Receive()
    {
        var buffer = new byte[256];
        for (int n = 0; n < 500 && socket.Available > 0; n++)
        {
            EndPoint from = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                int length = socket.ReceiveFrom(buffer, ref from);
                using var r = new BinaryReader(new MemoryStream(buffer, 0, length));
                if (r.ReadInt32() != Magic) continue;
                int who = r.ReadInt32();
                if (who == id) continue;
                var state = PlayerState.Read(r);
                var sender = (IPEndPoint)from;

                if (Hosting)
                {
                    clients[who] = sender;
                    var copy = buffer.AsSpan(0, length).ToArray();
                    foreach (var (other, to) in clients)
                        if (other != who) Send(copy, to);
                }
                else
                {
                    host ??= sender;                   // the first answer wins
                    if (!host.Equals(sender)) continue;
                    hostAge = 0;
                }

                if (!Players.TryGetValue(who, out var p))
                    Players[who] = p = new() { Pos = state.Pos, Yaw = state.Yaw };
                p.State = state;
                p.Age = 0;
            }
            catch (Exception e) when (e is SocketException or EndOfStreamException) { }   // junk or a lost peer
        }
    }

    void Send(byte[] data, IPEndPoint to)
    {
        try { socket.SendTo(data, to); }
        catch (SocketException) { }   // that route is unavailable; UDP may drop anyway
    }

    public void Dispose()
    {
        socket?.Dispose();
        socket = null;
        host = null;
        error = null;
        Hosting = false;
        sendTimer = hostAge = 0;
        Players.Clear(); clients.Clear(); search.Clear();
    }
}
