using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChudSelect.Frontend
{
    public enum PartyPhase { Offline, Connecting, Lobby, Searching, Loading, Playing }

    public sealed class PartyMember
    {
        public int Id;
        public string Name;
        public string Champion = "rat";
        public bool Ready;
    }

    // Lobby authority is confined to the host. Clients submit actions against the
    // host's current revision and never start the match locally.
    public sealed partial class PartySession : IDisposable
    {
        public const int Capacity = 5;
        public const float SearchTime = 4, LoadTime = 2.5f;
        public PartyPhase Phase { get; private set; }
        public float Seconds { get; private set; }
        public string Code { get; private set; } = "";
        public string Mode { get; private set; } = "training";
        public string Error { get; private set; } = "";
        public bool IsHost { get; private set; }
        public bool IsPublic { get; private set; }
        public bool Connected => Phase >= PartyPhase.Lobby;
        public readonly List<PartyMember> Members = new List<PartyMember>();
        public readonly List<string> Chat = new List<string>();
        public PartyMember Me { get; private set; }
        public List<PartyRoom> Rooms => directory?.Rooms ?? empty;

        readonly List<PartyRoom> empty = new List<PartyRoom>();
        readonly List<PartyWire> guests = new List<PartyWire>();
        readonly bool loopbackOnly;
        PartyWire upstream;
        TcpListener listener;
        PartyDirectory directory;
        int revision, nextId;
        public int Revision=>revision;
        public void RestartHunt()
        {
            if(IsHost && Phase==PartyPhase.Playing && Mode=="titan")Move(PartyPhase.Playing);
        }
        float clock, heartbeat, announce;
        string queueCode, fallbackName, fallbackMode, fallbackChampion;
        bool dirty;

        public PartySession(bool loopbackOnly = false) { this.loopbackOnly = loopbackOnly; }

        internal static string Pack(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        internal static string Unpack(string text) => Encoding.UTF8.GetString(Convert.FromBase64String(text));
        public static readonly IReadOnlyList<string> Modes=Array.AsReadOnly(new[]{"training","aram","titan"});
        public static readonly IReadOnlyList<string> Heroes=Array.AsReadOnly(new[]{"rat","burger","pickle","crab","kaiser","zombiebrick"});
        internal static bool ValidMode(string mode) => System.Linq.Enumerable.Contains(Modes,mode);
        static bool Hero(string id) => System.Linq.Enumerable.Contains(Heroes,id);

        public static bool ValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 16 || name != name.Trim()) return false;
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != ' ') return false;
            return true;
        }

        static string Clean(string text)
        {
            var result = new StringBuilder();
            foreach (char ch in text ?? "")
            {
                if (result.Length >= 120) break;
                if (!char.IsControl(ch) && ch != '<' && ch != '>') result.Append(ch);
            }
            return result.ToString().Trim();
        }

        static string NewToken() => Guid.NewGuid().ToString("N").Substring(0,5).ToUpperInvariant();

        public void Host(string name) => CreateLobby(name,true);
        public void HostSolo(string name) => CreateLobby(name,false);

        void CreateLobby(string name,bool network)
        {
            name = name?.Trim();
            if (!ValidName(name)) { Error = "Use 1–16 letters, numbers, spaces, underscores or dashes."; return; }
            Leave();
            IsHost = true;
            Mode = "training";
            Me = new PartyMember { Id = 1, Name = name };
            nextId = 2;
            Members.Add(Me);
            if (!network) { Move(PartyPhase.Lobby); return; }
            try
            {
                var ip = loopbackOnly ? IPAddress.Loopback : PartyDirectory.LocalAddress();
                listener = new TcpListener(ip, 0);
                listener.Start(8);
                Code = listener.LocalEndpoint + "-" + NewToken();
            }
            catch (SocketException)
            {
                listener?.Stop();
                listener = null;
                Error = "LAN hosting unavailable. Solo play remains available.";
            }
            Move(PartyPhase.Lobby);
        }

        public void Join(string name, string code)
        {
            name = name?.Trim();
            code = (code ?? "").Trim().ToUpperInvariant();
            if (!ValidName(name)) { Error = "Choose a valid player name."; return; }
            if (!PartyDirectory.ParseCode(code, out var address) || loopbackOnly && !IPAddress.IsLoopback(address.Address))
            { Error = "Paste the complete LAN invitation code."; return; }
            Connect(name,code,address,"rat",null);
        }

        void Connect(string name, string code, IPEndPoint address, string champion, string autoMode)
        {
            Leave();
            Code = code;
            Phase = PartyPhase.Connecting;
            fallbackMode = autoMode;
            fallbackName = name;
            fallbackChampion = champion;
            try
            {
                upstream = new PartyWire(address);
                upstream.Send("HELLO2 " + code + " " + Pack(name) + " " + champion + " " + (autoMode ?? "private"));
            }
            catch (SocketException) { Lost(); }
        }

        void Lost()
        {
            if (fallbackMode != null)
            {
                // Discovery is opportunistic. A race with a filling room must not
                // strand a solo player or repeatedly reconnect them to a dead host.
                string mode = fallbackMode, hero = fallbackChampion;
                Host(fallbackName);
                SetMode(mode);
                Pick(hero);
                Me.Ready = true;
                Move(PartyPhase.Loading,LoadTime);
                return;
            }
            bool joining = !Connected;
            Leave();
            Error = joining ? "Room unavailable. Check the invite, network and available seats." : "Disconnected from the host.";
        }

        public void Leave()
        {
            foreach (var peer in guests) peer.Dispose();
            guests.Clear();
            upstream?.Dispose();
            upstream = null;
            CloseRelay();
            listener?.Stop();
            listener = null;
            Browse(false);
            Me = null;
            Members.Clear();
            Chat.Clear();
            Phase = PartyPhase.Offline;
            IsHost = IsPublic = false;
            Code = Error = "";
            Seconds = heartbeat = 0;
            fallbackMode = null;
        }

        public void Dispose() => Leave();

        public void Browse(bool enabled)
        {
            if (!enabled)
            {
                directory?.Dispose();
                directory = null;
                return;
            }
            if (!loopbackOnly && directory == null) directory = new PartyDirectory();
        }

        public void SetPublic(bool visible)
        {
            if (!IsHost || Phase != PartyPhase.Lobby || listener == null) return;
            IsPublic = visible;
            Browse(visible);
            announce = 0;
            dirty = true;
        }

        public void Kick(int id)
        {
            if (!IsHost || id == 1 || Phase != PartyPhase.Lobby) return;
            var peer = guests.Find(p => p.MemberId == id);
            if (peer != null) Drop(peer);
        }

        void Drop(PartyWire peer)
        {
            peer.Dispose();
            guests.Remove(peer);
            if (peer.MemberId == 0) return;
            Members.RemoveAll(m => m.Id == peer.MemberId);
            if (Phase < PartyPhase.Loading) Move(PartyPhase.Lobby);
            dirty = true;
        }

        public void SetMode(string mode)
        {
            if (IsHost && Phase == PartyPhase.Lobby && ValidMode(mode) && Mode != mode)
            {
                Mode = mode;
                Move(PartyPhase.Lobby);
            }
        }

        public void Rename(string name)
        {
            name = name?.Trim();
            if (!ValidName(name)) { Error = "Choose a valid player name."; return; }
            Error = "";
            Submit("name",Pack(name));
        }

        // Commands and authoritative frames share the party's ordered connection.
        // Match revisions reject traffic buffered from a previous trip out of the lobby.
        public event Action<int,string> BattlePacket;
        public void SendBattle(string payload)
        {
            if (Phase != PartyPhase.Playing || string.IsNullOrEmpty(payload) || payload.Length > 960) return;
            string packet = "PLAY " + revision + " " + payload;
            if (!IsHost) upstream.Send(packet);
            else foreach (var peer in guests)
                if (peer.MemberId != 0) peer.Send(packet);
        }

        bool HandleBattle(int sender,string[] parts)
        {
            if (parts.Length != 3 || parts[0] != "PLAY") return false;
            if (Phase == PartyPhase.Playing && int.TryParse(parts[1],out int id) && revision == id &&
                parts[2].Length <= 960) BattlePacket?.Invoke(sender,parts[2]);
            return true;
        }

        public void Ready(bool ready) => Submit(ready ? "ready" : "cancel");
        public void Pick(string champion) { if (Hero(champion)) Submit("pick",champion); }
        public void ReturnToLobby() => Submit("back");
        public void Say(string text)
        {
            string message = Clean(text);
            if (message.Length > 0) Submit("chat", Pack(message));
        }

        void Submit(string verb, string argument = "-")
        {
            if (!Connected) return;
            if (IsHost) Apply(Me,verb,argument);
            else upstream.Send("DO " + revision + " " + verb + " " + argument);
        }

        void Apply(PartyMember member, string verb, string argument)
        {
            switch (verb)
            {
                case "name":
                    string name = Unpack(argument);
                    if (ValidName(name)) member.Name = name;
                    break;
                case "chat":
                    string message = Clean(Unpack(argument));
                    if (message.Length == 0) return;
                    Append(member.Name + ": " + message);
                    foreach (var peer in guests)
                        if (peer.MemberId != 0) peer.Send("CHAT " + Pack(Chat[Chat.Count - 1]));
                    return;
                case "pick":
                    if (Hero(argument) && Phase == PartyPhase.Lobby && !member.Ready) member.Champion = argument;
                    break;
                case "ready":
                    if (Phase != PartyPhase.Lobby) return;
                    member.Ready = true;
                    if (!Members.TrueForAll(p => p.Ready)) break;
                    // Only an open LAN seat can take a late match from discovery.
                    if (!loopbackOnly && !ViaRelay && Mode != "training" && Members.Count < Capacity &&
                        listener != null && !IPAddress.IsLoopback(((IPEndPoint)listener.LocalEndpoint).Address))
                    {
                        Move(PartyPhase.Searching);
                        if (directory != null && directory.Available) break;
                    }
                    Move(PartyPhase.Loading,LoadTime);
                    break;
                case "cancel":
                    if (Phase == PartyPhase.Searching) Move(PartyPhase.Lobby);
                    else if (Phase == PartyPhase.Lobby) member.Ready = false;
                    break;
                case "back":
                    if (Phase >= PartyPhase.Searching) Move(PartyPhase.Lobby);
                    break;
                default: return;
            }
            dirty = true;
        }

        void Append(string message)
        {
            if (Chat.Count >= 50) Chat.RemoveAt(0);
            Chat.Add(message);
        }

        void Move(PartyPhase phase, float time = 0)
        {
            Phase = phase;
            Seconds = time;
            revision++;
            dirty = true;
            announce = 0;
            if (phase == PartyPhase.Lobby)
                foreach (var member in Members) member.Ready = false;
            if (phase == PartyPhase.Searching && listener != null)
                queueCode = listener.LocalEndpoint + "-" + NewToken();
            Browse(listener != null && (phase == PartyPhase.Lobby && IsPublic ||
                                         phase == PartyPhase.Searching && Mode != "training"));
            directory?.Rooms.Clear();
        }

        void ReceiveGuest(PartyWire peer, string line)
        {
            if (line.Length > 1024) { peer.Dispose(); return; }
            string[] parts = line.Split(' ');
            if (peer.MemberId == 0)
            {
                bool searching = Phase == PartyPhase.Searching && Mode != "training";
                if (parts.Length != 5 || parts[0] != "HELLO2" || Members.Count >= Capacity ||
                    !(searching ? parts[1] == queueCode && parts[4] == Mode :
                      Phase == PartyPhase.Lobby && parts[1] == Code && parts[4] == "private"))
                { peer.Dispose(); return; }
                string name = Unpack(parts[2]);
                if (!ValidName(name) || !Hero(parts[3])) { peer.Dispose(); return; }
                peer.MemberId = nextId++;
                Members.Add(new PartyMember { Id = peer.MemberId, Name = name, Champion = parts[3], Ready = searching });
                if (!searching) Move(PartyPhase.Lobby);
                else if (Members.Count == Capacity) Move(PartyPhase.Loading,LoadTime);
                dirty = true;
            }
            else if (HandleBattle(peer.MemberId,parts)) return;
            else if (parts.Length == 4 && parts[0] == "DO" && int.TryParse(parts[1],out int version) &&
                     (version == revision || parts[2] == "chat"))
                Apply(Members.Find(p => p.Id == peer.MemberId),parts[2],parts[3]);
        }

        void Broadcast()
        {
            dirty = false;
            heartbeat = clock + (Phase == PartyPhase.Lobby || Phase == PartyPhase.Playing ? 2f : .25f);
            if (guests.Count == 0) return;
            var state = new StringBuilder();
            state.Append(revision).Append(' ').Append((int)Phase).Append(' ').Append(Mode).Append(' ')
                 .Append((int)(Seconds * 1000)).Append(IsPublic ? " 1" : " 0");
            foreach (var m in Members)
                state.Append(' ').Append(m.Id).Append(',').Append(Pack(m.Name)).Append(',').Append(m.Champion)
                     .Append(m.Ready ? ",1" : ",0");
            foreach (var peer in guests)
                if (peer.MemberId != 0) peer.Send("STATE2 " + peer.MemberId + " " + state);
        }

        void ReceiveHost(PartyWire peer, string line)
        {
            var fields = line.Split(' ');
            if (HandleBattle(1,fields)) return;
            if (fields.Length == 2 && fields[0] == "CHAT")
            {
                Append(Clean(Unpack(fields[1])));
                return;
            }
            if (fields.Length < 8 || fields.Length > 7 + Capacity || fields[0] != "STATE2")
                throw new FormatException();
            int id = int.Parse(fields[1]);
            revision = int.Parse(fields[2]);
            Phase = (PartyPhase)int.Parse(fields[3]);
            Mode = fields[4];
            Seconds = int.Parse(fields[5]) * .001f;
            IsPublic = fields[6] == "1";
            if (!Connected || Phase > PartyPhase.Playing || !ValidMode(Mode) || Seconds < 0 || Seconds > SearchTime)
                throw new FormatException();
            Members.Clear();
            Me = null;
            for (int i = 7; i < fields.Length; i++)
            {
                string[] parts = fields[i].Split(',');
                if (parts.Length != 4) throw new FormatException();
                var m = new PartyMember { Id = int.Parse(parts[0]), Name = Unpack(parts[1]), Champion = parts[2],
                    Ready = parts[3] == "1" };
                if (!ValidName(m.Name) || !Hero(m.Champion) || Members.Exists(p => p.Id == m.Id)) throw new FormatException();
                Members.Add(m);
                if (id == m.Id) Me = m;
            }
            if (Me == null || id <= 1 || Members[0].Id != 1) throw new FormatException();
            peer.MemberId = id;
            fallbackMode = null;
        }

        void Search()
        {
            if (directory == null || Mode == "training" || Members.Count >= Capacity) return;
            directory.Poll(clock,true);
            if (announce <= clock)
            {
                directory.Publish(queueCode,Me.Name,Mode,Members.Count,true);
                announce = clock + .5f;
            }
            // A solo may fill an existing party. When two solos meet, only the
            // higher invitation joins, keeping them from leaving simultaneously.
            if (Members.Count != 1 || Seconds < .6f || Seconds > SearchTime - 1) return;
            foreach (var room in Rooms)
            {
                if (room.Mode != Mode || room.Code == queueCode ||
                    room.Count == 1 && string.CompareOrdinal(room.Code,queueCode) >= 0) continue;
                if (!PartyDirectory.ParseCode(room.Code,out var endpoint)) continue;
                Connect(Me.Name,room.Code,endpoint,Me.Champion,Mode);
                return;
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            float dt = Math.Max(0,unscaledDeltaTime);
            clock += dt;
            if (ViaRelay && !TickRelay(dt)) return;
            if (!IsHost)
            {
                if (upstream == null) { directory?.Poll(clock,false); return; }
                if (Phase == PartyPhase.Searching) Seconds += dt;
                else if (Phase == PartyPhase.Loading) Seconds = Math.Max(0,Seconds-dt);
                if (Connected && heartbeat <= clock) { upstream.Send("PING"); heartbeat = clock + 2; }
                upstream.Pump(dt, ReceiveHost);
                if (upstream.Closed) Lost();
                return;
            }

            if (listener != null)
            {
                try
                {
                    if (guests.Count < Capacity + 3 && listener.Pending())
                        guests.Add(new PartyWire(listener.AcceptSocket()));
                }
                catch (SocketException) { Error = "Unable to accept LAN connection."; }
            }
            // Advance timers before processing commands so a new load gets the full interval.
            switch (Phase)
            {
                case PartyPhase.Lobby:
                    if (IsPublic && announce <= clock && Members.Count < Capacity)
                    {
                        directory?.Publish(Code,Me.Name,Mode,Members.Count,false);
                        announce = clock + .75f;
                    }
                    break;
                case PartyPhase.Searching:
                    Seconds += dt;
                    if (Seconds >= SearchTime) Move(PartyPhase.Loading,LoadTime);
                    else Search();
                    if (!IsHost) return;
                    break;
                case PartyPhase.Loading:
                    Seconds -= dt;
                    if (Seconds <= 0) Move(PartyPhase.Playing);
                    break;
            }
            for (int i = guests.Count - 1; i >= 0; i--)
            {
                var peer = guests[i];
                peer.Pump(dt, ReceiveGuest);
                if (peer.Closed) Drop(peer);
            }
            if (dirty || clock >= heartbeat) Broadcast();
        }
    }
}
