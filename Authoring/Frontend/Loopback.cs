using System;
using System.Threading;
using ChudSelect.Frontend;
class Loopback
{
    static void Check(bool result,string label)
    {
        if (!result) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static void Pump(params PartySession[] parties)
    {
        for(int i=0;i<24;i++)
        {
            foreach(var party in parties) party.Tick(.01f);
            Thread.Sleep(3);
        }
    }
    static void Main()
    {
        using(var host=new PartySession(true))
        using(var a=new PartySession(true))
        using(var b=new PartySession(true))
        {
            host.Host("Party Host");
            a.Join("Joël", host.Code.ToLowerInvariant());
            Pump(host,a);
            Check(host.Members.Count==2 && a.Connected && a.Me.Name=="Joël" && a.Me.Id==2, "host and guest");
            a.Say("Go <red>!");
            Pump(host,a);
            Check(host.Chat[0]=="Joël: Go red!" && a.Chat[0]==host.Chat[0],"UTF8 and chat sanitization");
            a.Ready(true); host.SetMode("aram");
            Pump(host,a);
            Check(a.Mode=="aram" && !a.Me.Ready, "ignore stale ready after mode change");
            host.SetMode("retired");
            Check(host.Mode=="aram" && string.Join(",",PartySession.Modes)=="training,aram,titan","only supported modes are accepted");
            a.SetMode("titan");
            a.Ready(true);
            Pump(host,a);
            Check(a.Me.Ready && a.Mode=="aram" && a.Phase==PartyPhase.Lobby, "host authority");
            a.Ready(false);
            Pump(host,a);
            Check(!host.Me.Ready && a.Phase==PartyPhase.Lobby, "guest unready");
            b.Join("Ben",host.Code);
            Pump(host,a,b);
            Check(host.Members.Count==3 && a.Members.Count==3 && b.Me.Id==3,"three players");
            host.Kick(b.Me.Id);
            Pump(host,a,b);
            Check(host.Members.Count==2 && !b.Connected && b.Error!="", "kick");
            a.Pick("crab"); a.Ready(true); a.Pick("burger");
            host.Pick("kaiser");
            Pump(host,a);
            Check(a.Me.Ready && a.Me.Champion=="crab" && host.Phase==PartyPhase.Lobby, "ready freezes lobby champion");
            host.Ready(true);
            Check(host.Phase==PartyPhase.Loading && host.Seconds==2.5f, "last ready starts loading immediately");
            Pump(host,a);
            Check(a.Phase==PartyPhase.Loading && a.Members[0].Champion=="kaiser" && a.Me.Champion=="crab",
                  "guest loads both lobby choices");
            b.Join("Ben",host.Code);
            Pump(host,a,b);
            Check(!b.Connected && !String.IsNullOrEmpty(b.Error), "reject late join");
            host.Tick(host.Seconds-.1f);
            Check(host.Phase==PartyPhase.Loading, "still loading at 2.4s");
            Pump(host,a);
            Check(a.Phase==PartyPhase.Playing && host.Phase==PartyPhase.Playing, "play without another input");
            a.ReturnToLobby();
            Pump(host,a);
            Check(a.Me.Champion=="crab" && !a.Me.Ready && host.Phase==PartyPhase.Lobby,"return");
            host.Leave();
            Pump(a);
            Check(!a.Connected && a.Error!="", "host loss");
            a.Host("Alone");
            foreach(string mode in PartySession.Modes)
            {
                a.SetMode(mode); a.Pick("pickle"); a.Ready(true);
                Check(a.Phase==PartyPhase.Loading && a.Seconds==2.5f,"solo skips search in " + mode);
                a.Tick(2.5f);
                Check(a.Phase==PartyPhase.Playing && a.Me.Champion=="pickle","solo plays " + mode);
                a.ReturnToLobby();
            }
            // Check search cancellation only when an active LAN interface exists.
            // Cancel synchronously before Tick could send discovery announcements.
            using(var lan = new PartySession())
            {
                lan.Host("LAN");
                lan.Ready(true);
                Check(lan.Phase==PartyPhase.Loading, "training skips LAN search");
                lan.ReturnToLobby();
                lan.SetMode("aram"); lan.Ready(true);
                if (lan.Phase == PartyPhase.Searching)
                {
                    lan.Ready(false);
                    Check(lan.Phase==PartyPhase.Lobby && !lan.Me.Ready, "cancel LAN search");
                }
                else Check(lan.Phase==PartyPhase.Loading, "offline LAN fallback");
            }
        }
    }
}
