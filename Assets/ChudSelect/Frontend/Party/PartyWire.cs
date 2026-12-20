using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace ChudSelect.Frontend
{
    // One connection, pumped by the owner on the game thread. TCP preserves event order.
    // Limit work, buffers and idle time per peer. Partial sends resume on the next tick.
    internal class PartyWire : IDisposable
    {
        readonly Socket socket;
        readonly byte[] input = new byte[16384];
        readonly Queue<byte[]> output = new Queue<byte[]>();
        IAsyncResult connecting;
        int used, offset;
        public int MemberId;
        public bool Closed;
        public float Idle;
        public float Age;

        protected PartyWire() {}

        public PartyWire(Socket accepted)
        {
            socket = accepted;
            Configure();
        }

        public PartyWire(IPEndPoint endpoint)
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try { connecting = socket.BeginConnect(endpoint, null, null); }
            catch { socket.Close(); throw; }
        }

        void Configure()
        {
            socket.Blocking = false;
            socket.NoDelay = true;
        }

        public virtual void Send(string line)
        {
            if (Closed) return;
            if (output.Count >= 32 || line.Length >= input.Length) { Dispose(); return; }
            output.Enqueue(Encoding.ASCII.GetBytes(line + "\n"));
        }

        public virtual void Pump(float dt, Action<PartyWire,string> receive)
        {
            if (Closed) return;
            Idle += dt;
            Age += dt;
            if (Idle > 18 || MemberId == 0 && Age > 7) { Dispose(); return; }
            try
            {
                if (connecting != null)
                {
                    if (!connecting.IsCompleted) return;
                    socket.EndConnect(connecting);
                    connecting = null;
                    Configure();
                }
                for (int n = 0; n < 16 && output.Count > 0 && socket.Poll(0, SelectMode.SelectWrite); n++)
                {
                    byte[] bytes = output.Peek();
                    int sent = socket.Send(bytes, offset, bytes.Length - offset, SocketFlags.None);
                    if (sent <= 0) { Dispose(); return; }
                    offset += sent;
                    if (offset < bytes.Length) break;
                    output.Dequeue();
                    offset = 0;
                }
                if (socket.Poll(0, SelectMode.SelectRead))
                {
                    int count = socket.Receive(input, used, input.Length - used, SocketFlags.None);
                    if (count <= 0) { Dispose(); return; }
                    used += count;
                }
                for (int i = 0; i < 12 && !Closed; i++)
                {
                    int end = Array.IndexOf(input, (byte)10, 0, used);
                    if (end < 0) break;
                    string line = Encoding.ASCII.GetString(input, 0, end);
                    used -= end + 1;
                    Buffer.BlockCopy(input, end + 1, input, 0, used);
                    Idle = 0;
                    receive(this, line);
                }
                if (used == input.Length) Dispose();
            }
            catch (SocketException ex) { if (ex.SocketErrorCode != SocketError.WouldBlock) Dispose(); }
            catch (FormatException) { Dispose(); }
            catch (OverflowException) { Dispose(); }
        }

        public virtual void Dispose()
        {
            Closed = true;
            socket.Close();
        }
    }

    public sealed class PartyRoom
    {
        public string Code, Name, Mode;
        public int Count;
        internal float Time;
    }

    // Invitations use a private IPv4 endpoint + nonce. Discovery is optional and LAN-only.
    internal sealed class PartyDirectory : IDisposable
    {
        const int Port = 48972;
        readonly byte[] input = new byte[512];
        Socket socket;
        public readonly List<PartyRoom> Rooms = new List<PartyRoom>();

        public static bool Private(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] ip = address.GetAddressBytes();
            return ip[0] == 10 || ip[0] == 127 || ip[0] == 192 && ip[1] == 168 ||
                ip[0] == 172 && ip[1] >= 16 && ip[1] <= 31;
        }

        public static IPAddress LocalAddress()
        {
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    var props = nic.GetIPProperties();
                    if (props.GatewayAddresses.Count == 0) continue;
                    foreach (var item in props.UnicastAddresses)
                        if (Private(item.Address) && !IPAddress.IsLoopback(item.Address)) return item.Address;
                }
            }
            catch (NetworkInformationException) { }
            catch (NotImplementedException) { }
            return IPAddress.Loopback;
        }

        public static bool ParseCode(string code, out IPEndPoint endpoint)
        {
            endpoint = null;
            var fields = code.Split(':','-');
            if (fields.Length != 3 || fields[2].Length != 5 ||
                !IPAddress.TryParse(fields[0], out var ip) || !Private(ip) ||
                !int.TryParse(fields[1], out int port) || port < 1024 || port > 65535) return false;
            endpoint = new IPEndPoint(ip, port);
            return true;
        }

        public bool Available => socket != null;
        public PartyDirectory()
        {
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.EnableBroadcast = true;
                socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                socket.Bind(new IPEndPoint(IPAddress.Any, Port));
                socket.Blocking = false;
            }
            catch (SocketException) { Dispose(); }
        }

        public void Publish(string code, string name, string mode, int count, bool searching)
        {
            if (socket == null || code.StartsWith("127.")) return;
            string packet = (searching ? "CSQ2 " : "CSL2 ") + code + " " +
                PartySession.Pack(name) + " " + mode + " " + count;
            try { socket.SendTo(Encoding.ASCII.GetBytes(packet), new IPEndPoint(IPAddress.Broadcast, Port)); }
            catch (SocketException) { }
        }

        public void Poll(float now, bool searching)
        {
            Rooms.RemoveAll(room => now - room.Time > 3);
            if (socket == null) return;
            try
            {
                for (int i = 0; i < 12 && socket.Poll(0,SelectMode.SelectRead); i++)
                {
                    EndPoint source = new IPEndPoint(IPAddress.Any, 0);
                    int count = socket.ReceiveFrom(input, ref source);
                    var fields = Encoding.ASCII.GetString(input, 0, count).Split(' ');
                    if (fields.Length != 5 || fields[0] != (searching ? "CSQ2" : "CSL2") ||
                        !ParseCode(fields[1], out var destination) ||
                        !destination.Address.Equals(((IPEndPoint)source).Address) ||
                        !PartySession.ValidMode(fields[3]) ||
                        !int.TryParse(fields[4], out int size) || size < 1 || size >= PartySession.Capacity) continue;
                    string name = PartySession.Unpack(fields[2]);
                    if (!PartySession.ValidName(name)) continue;
                    var room = Rooms.Find(r => r.Code == fields[1]);
                    if (room == null)
                    {
                        if (Rooms.Count >= 32) continue;
                        room = new PartyRoom { Code = fields[1] };
                        Rooms.Add(room);
                    }
                    room.Name = name;
                    room.Count = size;
                    room.Mode = fields[3];
                    room.Time = now;
                }
            }
            catch (SocketException) { }
            catch (FormatException) { }
        }

        public void Dispose()
        {
            socket?.Close();
            socket = null;
            Rooms.Clear();
        }
    }
}
