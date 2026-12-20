using System;
using ChudSelect.Frontend;

static partial class OnlineChecks
{
    // Exercise actual guest input and authoritative snapshots on the same
    // connection through repeated match transitions, including locked picks.
    static void GuestCoverage()
    {
        foreach(var hero in PartySession.Heroes)
        foreach(var mode in PartySession.Modes)
        {
            string label="guest / "+hero+" / "+mode;
            try
            {
                Start(mode,hero=="rat"?"pickle":"rat",hero);
                var remote=a.Players.Find(p=>p.Id==b.Me.Id);
                Check(host.Mode==mode && guest.Mode==mode && remote.Champion==hero &&
                      remote.Hp>0 && remote.RollCooldown==0 && b.Me.RollCooldown==0,
                      label+" spawn");
                float initial=remote.Z;
                Pump(12,z:1,guestYaw:0);
                Pump(10,guestYaw:0);
                Check(remote.Z>initial && Math.Abs(remote.Z-b.Me.Z)<.05f,label+" movement snapshot");
                Pump(10,guard:true);
                Check(remote.Evading && b.Me.Evading && a.Me.RollTicks==0,label+" roll");
                Pump(28);
                Check(remote.RollTicks==0 && b.Me.RollTicks==0 && b.Me.RollCooldown>0,label+" recovery");
                int before=remote.Cast;
                // Daniel now resolves on press. Sample before his 145 ms recovery expires.
                Pump(hero=="rat"?7:12,skill:1);
                bool primary=hero=="pickle"?remote.Combo==5 && b.Me.Combo==5:remote.Skill==1;
                Check(remote.Cast>before && primary && b.Me.Cast==remote.Cast &&
                      b.Me.Skill==remote.Skill,label+" Q snapshot");
                End();
                Check(host.Phase==PartyPhase.Lobby && guest.Phase==PartyPhase.Lobby,label+" reset");
            }
            catch(Exception e){throw new InvalidOperationException(label,e);}
        }
    }
}
