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
                a.InspectHunt(true,true,true);
                b.InspectHunt(true,true,true);
                Check(!a.HuntPaused && !a.Flying && !a.GodMode &&
                      !b.HuntPaused && !b.Flying && !b.GodMode,label+" inspection stays offline");
                float initial=remote.Z;
                Pump(12,z:1,guestYaw:0);
                Pump(10,guestYaw:0);
                Check(remote.Z>initial && Math.Abs(remote.Z-b.Me.Z)<.05f,label+" movement snapshot");
                Pump(10,guard:true);
                Check(remote.Evading && b.Me.Evading && a.Me.RollTicks==0,label+" roll");
                int preRollCast=remote.Cast;
                // One sub-tick tap. The next guest packet releases LMB before
                // the host necessarily simulates, so the edge must survive.
                b.Step(0,0,1,0,true,true,false,0,click:true);
                Pump(8,guestYaw:0);
                Check(!remote.Evading && !b.Me.Evading && remote.RollTicks==0 && b.Me.RollTicks==0 &&
                      remote.Cast==preRollCast+1 && b.Me.Cast==remote.Cast && b.Me.RollCooldown>0,
                      label+" fresh tap leaves roll and replicates one auto");
                Pump(20);
                Check(remote.RollTicks==0 && b.Me.RollTicks==0 && b.Me.RollCooldown>0,label+" recovery");
                Pump(36);
                int before=remote.Cast;
                // Daniel now resolves on press. Sample before his 145 ms recovery expires.
                Pump(hero=="rat"?7:16,skill:hero=="zombiebrick"?0:1,guestQ:hero=="burger" || hero=="zombiebrick");
                if(hero=="zombiebrick")
                {
                    Check(remote.StormCharge>0 && b.Me.StormCharge>0 && remote.Cast==before,label+" hold");
                    Pump(8);
                    Check(remote.StormPower>0 && remote.StormPower==b.Me.StormPower,label+" release");
                }
                if(hero=="burger")Check(remote.Spewing && b.Me.Spewing,label+" sustained Q");
                bool primary=hero=="pickle"?remote.Combo==5 && b.Me.Combo==5:remote.Skill==1;
                Check(remote.Cast>before && primary && b.Me.Cast==remote.Cast &&
                      b.Me.Skill==remote.Skill,label+" Q snapshot");
                if(hero=="burger")
                {
                    int during=remote.Cast;
                    Pump(7,attack:true,guestQ:true);
                    Check(remote.Cast==during+1 && remote.Skill==5 && b.Me.Cast==remote.Cast &&
                        remote.Spewing && b.Me.Spewing,label+" Tommy and Q together");
                }
                if(hero=="zombiebrick")
                {
                    int count=16+remote.StormCount;
                    Check(remote.Bricks==16 && b.Me.Bricks==16 &&
                        b.Me.FieldCount==count && System.Numerics.Vector2.Distance(remote.StormCenter,b.Me.StormCenter)<.02f &&
                        System.Numerics.Vector2.Distance(remote.BrickPoints[count-1],b.Me.BrickPoints[count-1])<.02f,label+" replicated brick destinations");
                    Pump(7,skill:1);
                    Check(remote.Bricks==15 && b.Me.BrickRecall>0,label+" recall accepted");
                    Pump(30);
                    Check(remote.Bricks==20 && b.Me.Bricks==20 && b.Me.BrickRecall==0,label+" rebuilt");
                    Check(b.Me.BoulderReady && b.Me.BoulderCount==count+1 && b.Me.FieldCount==0,label+" assembled");
                    Pump(8,skill:1);
                    Check(b.Me.BoulderTicks>0 && !b.Me.BoulderReady &&
                        System.Numerics.Vector2.Distance(remote.BoulderPoint,b.Me.BoulderPoint)<.02f,label+" meteor flight");
                    Pump(32);
                    Check(b.Me.BlastTicks>0 && b.Me.BoulderCount==count+1,label+" meteor impact");
                    Pump(46);
                    Check(b.Me.BlastTicks==0 && b.Me.BoulderCount==0,label+" meteor cleared");
                    Pump(14,skill:2);
                    Check(remote.Overdrive && b.Me.Overdrive && Math.Abs(remote.MusicAge-b.Me.MusicAge)<.16f,label+" replicated dream clock");
                    Pump(14,skill:3,z:.4f,guestQ:true);
                    Check(remote.SurfTicks>0 && b.Me.SurfTicks>0 && b.Me.StormCharge>0,label+" surf charge");
                    Pump(12,guestQ:true,hop:true,z:.4f);
                    Check(remote.SurfTicks>0 && b.Me.SurfTicks>0 && remote.Y>0 && b.Me.Y>0 &&
                        b.Me.StormCharge>0,label+" airborne surf charge");
                    Pump(8);
                    Check(b.Me.FieldCount>500,label+" surf road released");
                    remote.SurfTicks=0;
                    remote.Bricks=1;remote.Cd[0]=0;
                    Pump(8,attack:true);
                    Check(remote.TabDown==0 && b.Me.TabDown==0 && b.Me.Hp>0 && b.Me.Bricks==0 && remote.Deaths==0,label+" last brick safe");
                    // Force a burst spanning many reliable packets, then replace
                    // the final slot to verify the saturated delta stream.
                    for(int i=1;i<BattlePlayer.FieldLimit;i++)
                        remote.Scatter(new System.Numerics.Vector2(i%17,i%19));
                    Pump(32);
                    Check(b.Me.FieldCount==BattlePlayer.FieldLimit &&
                        System.Numerics.Vector2.Distance(b.Me.BrickPoints[129],remote.BrickPoints[129])<.02f &&
                        b.Me.BrickPoints[4095]==remote.BrickPoints[4095],label+" full field chunks "+b.Me.FieldCount);
                    remote.Scatter(new System.Numerics.Vector2(-7,11));
                    Pump(8);
                    Check(b.Me.BrickPoints[4095]==remote.BrickPoints[4095] &&
                        b.Me.FieldCount==BattlePlayer.FieldLimit,label+" saturated field delta");
                    remote.Cd[1]=0;
                    Pump(8,skill:1);
                    Check(remote.BrickRecall>0 && b.Me.BrickRecall>0,label+" free recall at zero");
                    Pump(30);
                    Check(remote.Bricks==20 && b.Me.Bricks==20 && b.Me.FieldCount==0 &&
                        b.Me.BoulderCount==BattlePlayer.FieldLimit,label+" zero recovery replicated");
                    remote.Cd[4]=0;
                    Pump(8,skill:4);
                    Check(b.Me.PawTicks>130 && b.Me.FieldCount==8,label+" paw sequence");
                    remote.Buff=0;remote.TabDream=0;remote.Cd[2]=0;remote.Hp=.1f;
                    remote.FireFrom=a.Me;remote.Burn=.7f;
                    if(a.Lane)remote.Z=0;
                    Pump(10);
                    Check(remote.TabDown>0 && b.Me.TabDown>0 && remote.Deaths==0 && remote.Burn==0 && !remote.Attack && !remote.Sprint,label+" lethal burn saved");
                    Check(b.Me.PawTicks==0 && b.Me.BoulderCount==0 && b.Me.FieldCount==0,label+" death cancels powers");
                    Pump(50);
                    Check(remote.TabGrace && b.Me.TabGrace && b.Me.TabDream>540 && b.Me.Overdrive && b.Me.Bricks==20,label+" lethal revive");
                    remote.AirDuration=remote.AirTicks=30;
                    remote.BriarLaunch=true;
                    Pump(8);
                    Check(remote.BriarLaunch && b.Me.BriarLaunch && b.Me.Airborne,label+" launch flag survives pose decode");
                    remote.TabDream=0;remote.Hp=.1f;remote.Burn=.7f;
                    remote.FireFrom=a.Me;
                    int kills=a.Me.Kills;
                    Pump(10);
                    Check(remote.Hp==0 && remote.Deaths==1 && b.Me.Hp==0 && b.Me.TabDown==0 &&
                        b.Me.TabDream==0 && b.Me.Bricks==0,label+" spent tab stays dead");
                    Check(a.Me.Kills==kills+(a.Titan?0:1),label+" ordinary kill credit once");
                }
                End();
                Check(host.Phase==PartyPhase.Lobby && guest.Phase==PartyPhase.Lobby,label+" reset");
            }
            catch(Exception e){throw new InvalidOperationException(label,e);}
        }
    }
}
