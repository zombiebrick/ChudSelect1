using System;
using System.IO;
using V=System.Numerics.Vector2;
using static System.Math;

namespace ChudSelect.Frontend
{
    public sealed partial class BattlePlayer
    {
        public const int BrickLimit=20, AutoPieces=16, StormPieces=480;
        internal int StormTicks;
        public const int FullStorm=90;
        public int StormCharge,StormPower,SurfTicks;
        internal V RoadAnchor;
        public const int SurfDuration=240,HoldThreshold=10;
        public int StormCount=>StormPieces+5*StormPower;
        public float StormRadius=>4.4f+1.6f*StormPower/FullStorm;
        public V StormCenter {get; internal set;}
        public int Bricks,BrickRecall,PawTicks;
        public const int FieldLimit=4096, RecallTicks=24, FlightTicks=36, ImpactTicks=45;
        public const int PawCount=6, PawInterval=26, PawDuration=42+(PawCount-1)*PawInterval;
        public int FieldRevision; // Local invalidation only. No extra snapshot bytes.
        public int FieldCount,BoulderCount,BoulderTicks,BlastTicks;
        public V BoulderPoint,BoulderOrigin;
        public bool BoulderReady=>BoulderCount>0 && BoulderTicks==0 && BlastTicks==0 && Hp>0;
        // Radius scales with the cube root of the number of equal-volume pieces.
        float MassScale=>(float)Pow(BoulderCount,1.0/3);
        public float BoulderRadius=>.22f+.22f*MassScale;
        public float BlastRadius=>2.3f+.72f*MassScale;
        internal int SentPoints;
        internal void ClearMasonry()
        {
            SurfTicks=StormCharge=StormPower=StormTicks=FieldCount=SentPoints=BoulderCount=BoulderTicks=BlastTicks=0;
            BoulderPoint=BoulderOrigin=V.Zero;
            PointsDirty=true;
        }
        internal void Scatter(V point)
        {
            // Above capacity refresh the last slot. Keep the newest trajectory
            // available without shifting or resending the whole field.
            if(FieldCount<FieldLimit)FieldCount++;
            BrickPoints[FieldCount-1]=point;
            FieldRevision++;
            SentPoints=Min(SentPoints,FieldCount-1);
            PointsDirty=true;
        }
        public const int TabCollapseTicks=48,TabDreamTicks=600,TabGraceTicks=60;
        public int TabDown,TabDream;
        public bool TabReady=>Champion=="zombiebrick" && TabDown==0 && TabDream==0 && (Cd[2]<=0 || Buff>0);
        public bool TabGrace=>TabDream>TabDreamTicks-TabGraceTicks;
        public V PawPoint;
        public V[] BrickPoints;
        internal bool PointsDirty;
        internal V RecallStart;
        public bool Overdrive=>Champion=="zombiebrick" && Hp>0 && (Buff>0 || TabDream>0);
        public float MusicAge=>TabDream>0?(TabDreamTicks-TabDream)/60f:10-Buff;
        public float BrickFactor=>Champion=="zombiebrick"?100f/(100+3*Bricks):1;
        internal void ResetBricks()
        {
            if(BrickPoints==null)BrickPoints=new V[FieldLimit];
            else Array.Clear(BrickPoints,0,BrickLimit);
            Bricks=BrickLimit;
            TabDown=TabDream=BrickRecall=PawTicks=0;
            PawPoint=ShotPoint=V.Zero;
            ClearMasonry();
        }
    }

    public sealed partial class SharedBattle
    {
        static readonly int[] brickCosts={1,1,2,2,8};
        static readonly float[] brickTimers={.48f,8,18,10,32};

        internal static int BrickCost(int skill,int remaining)=>remaining==0 && (skill==0 || skill==1)?0:brickCosts[skill];

        // Intersect the actual camera ray with the caster's deck. A horizontal
        // or upward look still produces a well-defined forward strike.
        static V BrickTarget(BattlePlayer p,float fallback,float reach)
        {
            float pitch=p.Sight.Pitch*Rad;
            float distance=p.Sight.Pitch>0?Max(2,Min(reach,
                (p.Y*(float)Cos(pitch)+p.Sight.Lift)/(float)Sin(pitch))):fallback;
            float dx=Dx(p.Yaw),dz=Dz(p.Yaw);
            return new V(Clamp(p.X+dx*distance+dz*p.Sight.Side,p.Width),
                         Clamp(p.Z+dz*distance-dx*p.Sight.Side,p.Depth));
        }

        void SurfRoad(BattlePlayer p)
        {
            V here=new V(p.X,p.Z),delta=here-p.RoadAnchor;
            // Keep the board under the rider but don't lay floating road tiles.
            if(p.Y>.01f){p.RoadAnchor=here;return;}
            float distance=delta.Length();
            if(distance>2){p.RoadAnchor=here;return;}
            if(distance<.22f)return;
            var dir=delta/distance;
            var side=new V(dir.Y,-dir.X);
            for(;distance>=.22f;distance-=.22f)
            {
                p.RoadAnchor+=dir*.22f;
                for(int i=-2;i<=2;i++)p.Scatter(p.RoadAnchor+side*(i*.22f));
            }
        }

        // Commands are HUD slots. Presentation retains the authored Storm (1)
        // and recall (3) clips, with 6 reserved for boarding.
        void CastBrick(BattlePlayer p,int slot,bool storm=false)
        {
            if(slot==3)
            {
                if(p.PawTicks>0 || p.BrickRecall>0 || p.Bricks<2 || p.Y>.05f || p.SurfTicks>0)return;
                p.Bricks-=2;p.CanUndo=false;
                p.SurfTicks=BattlePlayer.SurfDuration;
                p.RoadAnchor=new V(p.X,p.Z);
                p.Scatter(p.RoadAnchor+new V(.18f,0));
                p.Scatter(p.RoadAnchor-new V(.18f,0));
                p.Cd[3]=brickTimers[3];p.Skill=6;p.Pose=.4f;p.Cast++;sendTimer=0;
                return;
            }
            int skill=storm?1:slot==1?3:slot;
            if(p.PawTicks>0 || p.BrickRecall>0)return;
            bool launch=skill==3 && p.BoulderReady;
            int cost=launch?0:storm?3:BrickCost(slot,p.Bricks);
            if(p.Bricks<cost || (skill==3 && !launch &&
                (p.BoulderCount>0 || p.FieldCount==0 && p.Bricks==BattlePlayer.BrickLimit)))return;
            p.CanUndo=false;
            p.AttackBuffer=0;
            sendTimer=0;
            if(skill==1)
            {
                p.StormPower=p.StormCharge;
                p.StormCharge=0;
            }
            Cue(p,slot,storm?(p.Overdrive?.72f:1f):skill==3 && !launch?0:skill==0 && p.Overdrive?.36f:brickTimers[slot]);
            if(storm || slot==1){p.Skill=skill;p.Pose=.45f;}
            V origin=new V(p.X,p.Z),forward=new V(Dx(p.Yaw),Dz(p.Yaw));
            if(launch)
            {
                p.BoulderOrigin=origin;
                p.BoulderPoint=BrickTarget(p,14,24);
                p.BoulderTicks=BattlePlayer.FlightTicks;
                p.PointsDirty=true;
                return;
            }
            if(skill==4)p.PawPoint=BrickTarget(p,8,14);
            var across=new V(forward.Y,-forward.X);
            p.Bricks-=cost;
            // Armour is the cast cost. Splinters and conjured bricks are independent.
            for(int i=0;skill!=0 && skill!=1 && i<cost;i++)
            {
                float offset=i-(cost-1)*.5f;
                V point=origin+forward*.85f+across*offset;
                if(skill==4)point=p.PawPoint+forward*(i<4?-1:1)+across*((i%4-1.5f)*1.15f);
                p.Scatter(point);
            }
            switch(skill)
            {
                case 0:
                    p.Combo++;
                    Shoot(p,false);
                    break;
                case 1:
                    p.StormCenter=BrickTarget(p,10,24);
                    p.StormTicks=84;
                    // At capacity recycle the tail as a single contiguous network update.
                    p.FieldCount=Min(p.FieldCount,BattlePlayer.FieldLimit-p.StormCount);
                    for(int i=0;i<p.StormCount;i++)
                    {
                        float a=i*2.3999632f,r=p.StormRadius*(float)Sqrt((i+.5f)/p.StormCount);
                        p.Scatter(p.StormCenter+new V(r*(float)Cos(a),r*(float)Sin(a)));
                    }
                    break;
                case 2:p.Buff=10;break;
                case 3:
                    p.SurfTicks=p.StormTicks=0;
                    p.BrickRecall=BattlePlayer.RecallTicks;
                    p.RecallStart=origin;
                    p.faultHits.Clear();
                    break;
                case 4:
                    p.PawTicks=BattlePlayer.PawDuration;
                    p.Pose=p.PawTicks*Dt;
                    break;
            }
        }

        bool CollapseBricks(BattlePlayer p)
        {
            bool saved=p.TabReady;
            p.ClearMasonry();
            p.Bricks=p.TabDream=p.RollTicks=p.AirTicks=p.GripTicks=0;
            p.Hp=p.Speed=p.Y=p.Vertical=p.Buff=p.Shield=p.Respawn=0;
            p.BriarLaunch=p.RidingTine=false;
            // Discard latched guest input while the host waits for a fresh living packet.
            p.Attack=p.Sprint=false;
            p.MoveX=p.MoveZ=p.Timeout=0;
            p.Bind=default;
            p.Mantle=0;
            sendTimer=0;
            if(!saved)return false;
            p.Stun=p.Slow=p.Burn=p.Flash=0;
            p.FireFrom=null;
            p.TabDown=BattlePlayer.TabCollapseTicks;
            p.Cd[2]=brickTimers[2];
            return true;
        }

        void AdvanceBrickDeath(BattlePlayer p)
        {
            if(p.TabDream>0)p.TabDream--;
            if(p.Hp>0)return;
            TickBricks(p);
            if(p.TabDown==0)return;
            p.Command=p.AttackBuffer=0;
            p.Jump=p.Spin=p.Click=p.RollRequested=p.BufferedQ=false;
            if(--p.TabDown!=0)return;
            p.ResetBricks();
            p.Skill=0;p.Pose=0;
            p.Hp=(float)Ceiling(p.MaxHp*.4f);
            p.TabDream=BattlePlayer.TabDreamTicks;
            sendTimer=0;
        }

        // Use the same ray and contact tick as the other ranged heroes. The
        // flying model follows this impact point without a network rigidbody.
        void ThrowBrick(BattlePlayer p,float ox,float oz,float x,float z,float height,float slope,float end)
        {
            if(tommyLine.Count>0)end=tommyLine[0].distance;
            p.ShotPoint=new V(ox+x*end,oz+z*end);
            p.Scatter(p.ShotPoint);
            for(int i=1;i<BattlePlayer.AutoPieces;i++)
            {
                float a=i*2.3999632f+p.Combo*.82f,r=.38f*(float)Sqrt(i);
                p.Scatter(p.ShotPoint+new V(r*(float)Cos(a),r*(float)Sin(a)));
            }
            p.ShotHeight=height+slope*end;
            if(tommyLine.Count==0)return;
            var hit=tommyLine[0];
            var target=hit.unit;
            bool heavy=p.Combo%3==0;
            if(heavy && MovableBrickTarget(target))target.Stun=Max(target.Stun,.38f);
            Hurt(p,target,heavy?154:110,true,0,section:hit.plate,run:hit.run);
            foreach(var q in Targets)
                if(q!=target && q.Team!=p.Team && q.Hp>0 && !q.Protected &&
                   Abs(q.Deck+q.Y+1-p.ShotHeight)<2 && ContactDistance(q,p.ShotPoint.X,p.ShotPoint.Y)<1.8f)
                    Hurt(p,q,48,true,0);
        }

        static bool MovableBrickTarget(BattlePlayer q)=>q.Id!=0 && !q.Structure && q.Champion!="joint";

        void BurstBoulder(BattlePlayer p)
        {
            p.BlastTicks=BattlePlayer.ImpactTicks;
            sendTimer=0;
            V center=p.BoulderPoint;
            float radius=p.BlastRadius;
            // Use the existing authoritative court destruction and scar stream.
            // The other arenas retain walkable floors with visual debris.
            if(Titan && p.BoulderCount>=8 && HuntTick>0 &&
                Abs(center.X)<=100 && Abs(center.Y)<=100)
                Crater(center.X,center.Y,Min(8,radius));
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                float distance=ContactDistance(q,center.X,center.Y);
                if(distance>radius)continue;
                if(MovableBrickTarget(q))Launch(q,Min(72,18+(int)(4*radius)));
                float damage=(float)(120+48*Sqrt(p.BoulderCount));
                Hurt(p,q,damage*(1-.45f*distance/radius),true,3);
            }
        }

        void TickBricks(BattlePlayer p)
        {
            if(p.SurfTicks>0 && (--p.SurfTicks==0 || p.Stun>0 || p.RollTicks>0))
                p.SurfTicks=0;
            if(p.Overdrive)p.Hp=Min(p.MaxHp,p.Hp+p.MaxHp*.2f/BattlePlayer.TabDreamTicks);
            // One damage event per pulse and target, regardless of piece count.
            if(p.StormTicks>0 && --p.StormTicks<=40 && p.StormTicks%20==0)
                foreach(var victim in Targets)
                {
                    if(victim.Team==p.Team || victim.Hp<=0 || victim.Protected ||
                        ContactDistance(victim,p.StormCenter.X,p.StormCenter.Y)>p.StormRadius)continue;
                    if(Titan && victim==Claw && Trial==0 && !ReachJaw(p))continue;
                    if(MovableBrickTarget(victim) && p.StormTicks==40)victim.Stun=Max(victim.Stun,.24f);
                    Hurt(p,victim,76+p.Bricks+48*p.StormPower/BattlePlayer.FullStorm,true,1);
                }
            if(p.BoulderTicks>0)
            {
                p.PointsDirty=true;
                if(--p.BoulderTicks==0)BurstBoulder(p);
            }
            else if(p.BlastTicks>0)
            {
                p.PointsDirty=true;
                if(--p.BlastTicks==0)p.BoulderCount=0;
            }
            if(p.PawTicks>0 && --p.PawTicks<BattlePlayer.PawCount*BattlePlayer.PawInterval && p.PawTicks%BattlePlayer.PawInterval==0)
            {
                foreach(var q in Targets)
                {
                    if(q.Team==p.Team || q.Hp<=0 || q.Protected || ContactDistance(q,p.PawPoint.X,p.PawPoint.Y)>3.6f)continue;
                    if(MovableBrickTarget(q))Launch(q,p.PawTicks==0?48:12);
                    Hurt(p,q,p.PawTicks==0?190:90,true,4);
                }
            }
            if(p.BrickRecall==0)return;
            // Sweep the segment traced this tick. A victim takes one hit even
            // where thousands of return paths overlap by the caster’s feet.
            V end=new V(p.X,p.Z);
            float remaining=--p.BrickRecall/(float)BattlePlayer.RecallTicks;
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected || p.faultHits.Contains(q.Id))continue;
                V target=ContactPoint(q,p.X,p.Z);
                float radius=ContactRadius(q,.78f);
                for(int i=0;i<p.FieldCount;i++)
                {
                    V a=V.Lerp(p.RecallStart,p.BrickPoints[i],remaining+1f/BattlePlayer.RecallTicks);
                    V delta=V.Lerp(end,p.BrickPoints[i],remaining)-a;
                    float t=Max(0,Min(1,V.Dot(target-a,delta)/Max(.00001f,delta.LengthSquared())));
                    if(V.DistanceSquared(target,a+t*delta)>radius*radius)continue;
                    p.faultHits.Add(q.Id);
                    Hurt(p,q,65+5*Min(20,p.FieldCount),true,3);
                    break;
                }
            }
            p.RecallStart=end;
            if(p.BrickRecall==0 && p.Hp>0)
            {
                p.BoulderCount=p.FieldCount;
                p.Bricks=BattlePlayer.BrickLimit;
                p.FieldCount=p.SentPoints=0;
                p.PointsDirty=true;
                sendTimer=0;
            }
        }

        // Preserve the fixed 17-byte hero slot. Loose brick coordinates only
        // change on a cast and travel on the reliable ordered companion stream.
        void WriteBricks(BattlePlayer p)
        {
            int level=p.StormCharge>0?p.StormCharge:p.StormPower>0?128+p.StormPower:0;
            output.Write((byte)(p.Bricks|(level&192)));
            // Surf countdown in four-tick units uses the high bits of recall and combo.
            int ride=(p.SurfTicks+3)/4;
            output.Write((byte)(p.BrickRecall|((ride&7)<<5)));
            output.Write((byte)p.PawTicks);output.Write((byte)((p.Combo%6)|(ride&56)));output.Write(p.BriarLaunch);
            Coord(p.PawPoint.X);Coord(p.PawPoint.Y);
            output.Write((byte)p.TabDown);// The timer uses ten bits. Store the charge level across its spare
            // six bits and the two high bits of the armour byte (0..20).
            output.Write((ushort)(p.TabDream | ((level & 63)<<10)));
            output.Write((byte)p.StormTicks);Coord(p.StormCenter.X);Coord(p.StormCenter.Y);
        }

        static void ReadBricks(BattlePlayer p,BinaryReader r)
        {
            int armour=r.ReadByte();p.Bricks=Min(20,armour&31);int recall=r.ReadByte();p.BrickRecall=recall&31;
            p.PawTicks=r.ReadByte();int combo=r.ReadByte();p.Combo=combo&7;
            p.SurfTicks=4*((combo&56)|(recall>>5));p.BriarLaunch=r.ReadBoolean();
            p.PawPoint=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
            p.TabDown=r.ReadByte();int timer=r.ReadUInt16();p.TabDream=timer&1023;
            int level=(armour&192)|(timer>>10);
            p.StormCharge=level<128?level:0;
            p.StormPower=level>=128?level-128:0;
            p.StormTicks=r.ReadByte();p.StormCenter=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
        }

        // Append-only, reliable ordered chunks. An empty prefix resets a recalled
        // field. A full 128-point payload stays below the Relay envelope.
        const int BrickChunk=128,BrickHeader=31;
        void SendBricks()
        {
            foreach(var p in Players)
            {
                if(!p.PointsDirty || p.Champion!="zombiebrick")continue;
                // Bound burst size even when an entire field needs recovery.
                // PartyWire has a 32-message queue shared with all other streams.
                int budget=4;
                do
                {
                    int start=Min(p.SentPoints,p.FieldCount),end=Min(p.FieldCount,start+BrickChunk);
                    stream.Position=0;
                    output.Write((byte)8);output.Write(p.Id);
                    output.Write((ushort)start);output.Write((ushort)end);
                    output.Write((ushort)p.BoulderCount);
                    output.Write((byte)p.BoulderTicks);output.Write((byte)p.BlastTicks);
                    Coord(p.BoulderOrigin.X);Coord(p.BoulderOrigin.Y);
                    Coord(p.BoulderPoint.X);Coord(p.BoulderPoint.Y);
                    Coord(p.ShotPoint.X);Coord(p.ShotPoint.Y);Coord(p.ShotHeight);
                    Coord(p.StormCenter.X);Coord(p.StormCenter.Y);
                    for(int i=start;i<end;i++)
                    {
                        Coord(p.BrickPoints[i].X);Coord(p.BrickPoints[i].Y);
                    }
                    Send();
                    p.SentPoints=end;
                }while(p.SentPoints<p.FieldCount && --budget>0);
                p.PointsDirty=p.SentPoints<p.FieldCount;
            }
        }

        void ReadBrickPoints(int sender,BinaryReader reader,int length)
        {
            if(party.IsHost || sender!=1 || length<BrickHeader)return;
            int id=reader.ReadInt32(),start=reader.ReadUInt16(),end=reader.ReadUInt16();
            int count=reader.ReadUInt16(),flight=reader.ReadByte(),blast=reader.ReadByte();
            if(start>end || end>BattlePlayer.FieldLimit || end-start>BrickChunk ||
               length!=BrickHeader+4*(end-start) || count>BattlePlayer.FieldLimit ||
               flight>BattlePlayer.FlightTicks || blast>BattlePlayer.ImpactTicks)return;
            foreach(var p in Players)
            {
                if(p.Id!=id || p.Champion!="zombiebrick" || start>p.FieldCount)continue;
                p.FieldCount=end;
                p.FieldRevision++;
                p.BoulderCount=count;p.BoulderTicks=flight;p.BlastTicks=blast;
                p.BoulderOrigin=new V(reader.ReadInt16()*.01f,reader.ReadInt16()*.01f);
                p.BoulderPoint=new V(reader.ReadInt16()*.01f,reader.ReadInt16()*.01f);
                p.ShotPoint=new V(reader.ReadInt16()*.01f,reader.ReadInt16()*.01f);
                p.ShotHeight=reader.ReadInt16()*.01f;
                p.StormCenter=new V(reader.ReadInt16()*.01f,reader.ReadInt16()*.01f);
                for(int i=start;i<end;i++)
                    p.BrickPoints[i]=new V(reader.ReadInt16()*.01f,reader.ReadInt16()*.01f);
                return;
            }
        }
    }
}
