#if CHUD_RELAY && CHUD_UTP
#define RELAY_ENABLED
#endif
using System;
#if RELAY_ENABLED
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
#endif

namespace ChudSelect.Frontend
{
    public sealed partial class PartySession
    {
        public bool ViaRelay { get; private set; }
        public void HostRelay(string name) => StartRelay(name, null);
        public void JoinRelay(string name,string code) => StartRelay(name, (code ?? "").Trim().ToUpperInvariant());

#if RELAY_ENABLED
        public static bool RelayAvailable => true;
        NetworkDriver driver;
        NetworkPipeline reliable;
        int generation;
        bool hostingRelay;
        string relayName;
        float connectingSince;

        void StartRelay(string name, string code)
        {
            name = name?.Trim();
            if (!ValidName(name)) { Error = "Choose a valid player name."; return; }
            if (code != null && (code.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9]{6}$")))
            { Error = "Enter the six-character Relay code."; return; }
            Leave();
            Phase = PartyPhase.Connecting;
            ViaRelay = true;
            hostingRelay = code == null;
            relayName = name;
            connectingSince = clock;
            _ = Allocate(code,generation);
        }

        // Only reached on an explicit request to host or join an online party.
        // Leaving invalidates pending continuations, including after a Play mode stop.
        async Task Allocate(string code, int ticket)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (generation != ticket) return;
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                if (generation != ticket) return;
                RelayServerData data;
                if (code == null)
                {
                    var allocation = await RelayService.Instance.CreateAllocationAsync(Capacity - 1);
                    if (generation != ticket) return;
                    data = new RelayServerData(allocation, "dtls");
                    code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                }
                else
                {
                    var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                    if (generation != ticket) return;
                    data = new RelayServerData(allocation, "dtls");
                }
                if (generation != ticket) return;
                Code = code;
                var settings = new NetworkSettings(Allocator.Temp);
                try
                {
                    settings.WithRelayParameters(ref data);
                    driver = NetworkDriver.Create(settings);
                }
                finally { settings.Dispose(); }
                reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
                if (hostingRelay)
                {
                    if (driver.Bind(NetworkEndPoint.AnyIpv4) != 0 || driver.Listen() != 0)
                        throw new InvalidOperationException();
                }
                else
                {
                    var connection = driver.Connect();
                    if (!connection.IsCreated) throw new InvalidOperationException();
                    upstream = new RelayWire(this, connection, false);
                    upstream.Send("HELLO2 " + Code + " " + Pack(relayName) + " rat private");
                }
            }
            catch (Exception ex)
            {
                if (generation == ticket)
                {
                    Leave();
                    // Don't put service payloads or credentials in party messages.
                    Error = "Relay unavailable (" + ex.GetType().Name + "). Check network, project services or invite.";
                }
            }
        }

        void CloseRelay()
        {
            generation++;
            ViaRelay = false;
            if (driver.IsCreated)
            {
                try { driver.ScheduleFlushSend(default).Complete(); }
                finally { driver.Dispose(); driver = default; }
            }
        }

        bool TickRelay(float dt)
        {
            if (Phase == PartyPhase.Connecting && clock - connectingSince > 30)
            {
                Leave();
                Error = "Relay connection timed out.";
                return false;
            }
            if (!driver.IsCreated) return false;
            driver.ScheduleUpdate().Complete();
            var status = driver.GetRelayConnectionStatus();
            if (status == RelayConnectionStatus.AllocationInvalid)
            {
                Leave();
                Error = "Relay room expired. Host a new room or use a fresh invite.";
                return false;
            }
            if (hostingRelay)
            {
                if (Phase == PartyPhase.Connecting)
                {
                    if (status != RelayConnectionStatus.Established) return false;
                    IsHost = true;
                    Me = new PartyMember { Id = 1, Name = relayName };
                    nextId = 2;
                    Members.Add(Me);
                    Mode = "training";
                    Move(PartyPhase.Lobby);
                }
                NetworkConnection accepted;
                while ((accepted = driver.Accept()).IsCreated)
                {
                    if (guests.Count < Capacity - 1 && Phase == PartyPhase.Lobby)
                        guests.Add(new RelayWire(this, accepted, true));
                    else driver.Disconnect(accepted);
                }
            }
            return true;
        }

        sealed class RelayWire : PartyWire
        {
            const int MessageLimit = 1024;
            readonly PartySession session;
            readonly NetworkConnection connection;
            readonly Queue<byte[]> packets = new Queue<byte[]>();
            readonly byte[] buffer = new byte[MessageLimit];
            bool established;

            public RelayWire(PartySession owner, NetworkConnection peer, bool accepted)
            {
                session = owner;
                connection = peer;
                established = accepted;
            }

            public override void Send(string line)
            {
                if (Closed) return;
                if (packets.Count >= 32 || line.Length > MessageLimit) { Dispose(); return; }
                packets.Enqueue(Encoding.ASCII.GetBytes(line));
            }

            public override void Pump(float dt, Action<PartyWire,string> receive)
            {
                if (Closed) return;
                Age += dt;
                Idle += dt;
                if (Idle > 18 || MemberId == 0 && Age > 15) { Dispose(); return; }
                try
                {
                    for (int i = 0; i <= 32 && !Closed; i++)
                    {
                        NetworkEvent.Type type = session.driver.PopEventForConnection(connection, out var stream);
                        if (type == NetworkEvent.Type.Empty) break;
                        if (type == NetworkEvent.Type.Disconnect || i == 32) { Dispose(); return; }
                        if (type == NetworkEvent.Type.Connect) established = true;
                        if (type != NetworkEvent.Type.Data) continue;
                        if (stream.Length > MessageLimit) { Dispose(); return; }
                        for (int j = 0; j < stream.Length; j++) buffer[j] = stream.ReadByte();
                        Idle = 0;
                        receive(this,Encoding.ASCII.GetString(buffer,0,stream.Length));
                    }
                    if (!established || Closed) return;
                    while (packets.Count > 0)
                    {
                        var packet = packets.Peek();
                        if (session.driver.BeginSend(session.reliable,connection,out var writer,packet.Length) != 0) break;
                        foreach (byte b in packet) writer.WriteByte(b);
                        if (session.driver.EndSend(writer) < 0) break;
                        packets.Dequeue();
                    }
                }
                catch (FormatException) { Dispose(); }
                catch (OverflowException) { Dispose(); }
            }

            public override void Dispose()
            {
                if (!Closed && session.driver.IsCreated) session.driver.Disconnect(connection);
                Closed = true;
            }
        }
#else
        public static bool RelayAvailable => false;
        void StartRelay(string name, string code) { Error = "Unity Relay packages unavailable."; }
        void CloseRelay() {}
        bool TickRelay(float dt) => false;
#endif
    }
}
