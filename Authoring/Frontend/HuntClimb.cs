using System;
using ChudSelect.Frontend;

class HuntClimb
{
    static void Main()
    {
        foreach(string id in PartySession.Heroes)
        {
            // z=-10.5 cuts through the newly solid link shaft. Traverse the
            // clear gallery rim for mantles and the actual arch for crossing.
            foreach(bool roll in new[]{false,true})
            {
                Traverse(id,"lamp",0,10.5f,1,0,.3f,roll,2);
                Traverse(id,"keep pier",0,20.53f,1,0,0,roll,3.3f);
                Traverse(id,"choir vault",0,22,1,0,0,roll,4.2f);
                Traverse(id,"link shaft",19,-11.36f,1,0,0,roll,3.2f);
                Traverse(id,"ramp side",36,-31,1,0,0,roll,.72f);
                Traverse(id,"north turret",40,19,-1,0,10,roll,3.75f);
                Traverse(id,"shrine",3.5f,23,0,1,6,roll,2.7f);
                Traverse(id,"choir edge",0,9,.27f,1,0,roll);
                Traverse(id,"ward edge",40,-35,.27f,1,0,roll);
                Traverse(id,"bridge edge",13,24,1,.27f,0,roll);
            }
            Route(id,"gallery",32,-7,1,0,0,6);
            Route(id,"shaft",32,-9,1,0,0,6);
            Route(id,"north",-48,24,1,0,0,10);
            Route(id,"keep",-11,-14,-1,0,0,6);
            Route(id,"choir",7,23,-1,0,0,6);
            Route(id,"gable",3.5f,23,0,1,6,21);
            Route(id,"ruin",9.18f,27,0,1,0,9.27f);
            Route(id,"arch",32,-14,1,0,0,0);
            Route(id,"stairs",0,9,0,1,0,6,false);
            Bank(id,-1);
            Bank(id,1);
            Crossing(id,false);
            Crossing(id,true);
            Stair(id,0,24,1,2);
            Stair(id,18,-14,-1,1);
            Stair(id,-18,-14,-1,0);
            Towers(id);
            Route(id,"collapse",32,-7,1,0,0,6,true,8);
            Console.WriteLine(id+" traversal passed");
        }
    }

    static void Towers(string id)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Belfry");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            foreach(float tower in new[]{13f,-23f})
            foreach(int side in new[]{-1,1})
            for(int i=0;i<24;i++)
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                b.Step(1f/60,0,0,0,false,false,false,0);
                float x=(float)Math.Sin(i*Math.PI/12),z=(float)Math.Cos(i*Math.PI/12);
                float sx=tower+3.46f*x,sz=13+3.46f*z;
                p.X=sx;p.Z=sz;p.Deck=b.ScarHeight(sx,sz);
                for(int t=0;t<16;t++)
                {
                    b.Step(1f/60,(-x+side*z)*.707f,(-z-side*x)*.707f,0,false,true,false,0);
                    float dx=p.X-tower,dz=p.Z-13;
                    if(dx*dx+dz*dz<3.449f*3.449f)
                        throw new Exception($"{id} entered tower {tower} at angle {i*15} side {side}");
                }
                if(Math.Abs(p.X-sx)+Math.Abs(p.Z-sz)<.15f)
                    throw new Exception($"{id} snagged on tower {tower} at angle {i*15} side {side}");
            }
        }
    }

    static void Traverse(string id,string label,float x,float z,float dx,float dz,float deck,bool roll,float wall=0)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Court");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                b.Step(1f/60,0,0,0,false,false,false,0);
                p.X=x;p.Z=z;p.Deck=deck;
                for(int i=0;i<(wall==0?116:48);i++)
                {
                    b.Step(1f/60,dx,dz,(float)(Math.Atan2(dx,dz)*180/Math.PI),false,true,false,0,guard:roll && i==2);
                    float distance=(p.X-x)*dx+(p.Z-z)*dz;
                    if(wall>0 && distance>wall || b.CourtSolid(p.X,p.Z,p.Deck+p.Y,1.65f,.32f))
                        throw new Exception($"{id} {label} penetration roll={roll} tick={i} at {p.X},{p.Z}@{p.Deck+p.Y}");
                    if(i==40 && distance<.2f)throw new Exception($"{id} {label} no movement");
                }
            }
        }
    }

    static void Bank(string id,int side)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Shoulder");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                b.Step(1f/60,0,0,0,false,false,false,0);
                // Follow the dry
                // inside bank then swing wide to join the head of the choir.
                p.X=side*4;p.Z=-3;p.Deck=b.WalkingFloor(p.X,p.Z);
                for(int i=0;i<220 && p.Z<20;i++)
                {
                    float steer=Math.Max(-1,Math.Min(1,(side*(p.Z<11?4:6)-p.X)*.54f));
                    b.Step(1f/60,steer,1,0,false,true,false,0);
                }
                if(p.Deck<5.75f || p.Z<20)throw new Exception($"{id} uphill route {side} at {p.X},{p.Z} deck {p.Deck}");
                // Hop the crenellated crown at the bank's upper corner.
                for(int i=0;i<32;i++)b.Step(1f/60,-side,0,0,false,true,i==0,0);
                if(p.Deck<5.9f || Math.Abs(p.X)>5)throw new Exception($"{id} failed to reach choir from hill {p.X} {p.Z} {p.Deck}");
            }
        }
    }

    static void Crossing(string id,bool jump)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Ravine");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                p.X=-4.95f;p.Z=4;p.Deck=b.WalkingFloor(p.X,p.Z);
                for(int i=0;i<80 && b.Winner<0;i++)
                    b.Step(1f/60,-1,0,-90,false,true,jump && i==0,0);
                if(p.Hp<=0 || p.X> -10 || Math.Abs(p.Z-4)>.01f || b.Winner>=0)
                    throw new Exception($"{id} hollow crossing jump={jump} x={p.X} deck={p.Deck}");
            }
        }
    }

    // Walk onto a surviving flight from a crater, descend, enter from the
    // side, cross the undercroft, and lose footing during a collapse.
    static void Stair(string id,float x,float center,int dir,int site)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Stairs");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                Action<float,float> move=(dx,dz)=>b.Step(1f/60,dx,dz*dir,0,false,true,false,0);
                move(0,0);
                float toe=center-14*dir;
                b.Scars.Add(new SharedBattle.Scar{X=x,Z=toe,Radius=5,Tick=b.HuntTick});
                p.X=x;p.Z=toe-dir;p.Deck=b.ScarHeight(x,p.Z);
                for(int i=0;i<110 && p.Deck<6;i++)move(0,1);
                if(p.Deck!=6)throw new Exception($"{id} {site} crater approach sank at z={p.Z} deck={p.Deck}");
                for(int i=0;i<100 && (p.Z-toe)*dir>=0;i++)move(0,-1);
                for(int i=0;i<8;i++)move(0,0);
                if(Math.Abs(p.Deck-b.ScarHeight(x,p.Z))>.01f)throw new Exception(id+" floating on descent");
                b.Scars.Clear();
                p.X=x-3;p.Z=toe+3*dir;p.Deck=0;
                for(int i=0;i<12;i++)move(1,0);
                if(Math.Abs(p.X-x)<2.5f && p.Deck<1.5f)throw new Exception(id+" entered a solid riser sideways");
                p.X=x;p.Z=toe+3*dir;p.Deck=0;
                for(int i=0;i<10;i++)move(0,1);
                if(p.Deck<1.8f)throw new Exception(id+" did not recover from an embedded stair position");
                p.X=x-6;p.Z=center;p.Deck=0;
                for(int i=0;i<36;i++)move(1,0);
                if(p.X<x-2 || p.Deck>.05f)throw new Exception(id+" undercroft blocked");
                p.X=x;p.Z=toe+6*dir;p.Deck=3.6f;
                b.RuinTick[site]=b.HuntTick;
                for(int i=0;i<24;i++)move(0,0);
                if(p.Deck!=0)throw new Exception(id+" invisible stair after collapse");
            }
        }
    }

    static void Route(string id,string label,float x,float z,float dx,float dz,float start,float goal,
        bool jump=true,int destroy=-1)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Hunt");
            party.SetMode("titan");
            party.Pick(id);
            party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                b.Step(1f/60,0,0,0,false,false,false,0);
                p.X=x;p.Z=z;p.Deck=start;
                bool broken=false;
                for(int i=0;i<150;i++)
                {
                    bool move=goal==0?i<42:!broken && p.Deck<goal;
                    b.Step(1f/60,move?dx:0,move?dz:0,0,false,true,jump && i==6 && goal>0,0);
                    if(destroy>=0 && !broken && p.Deck>2)
                    {
                        b.RuinTick[destroy]=b.HuntTick;
                        broken=true;
                    }
                    if((p.Deck>=goal || broken) && i>60 && p.Y==0)break;
                }
                if(destroy>=0 ? !broken || p.Deck>0 : p.Deck<goal || goal==0 && (p.Deck>0 || p.X<=34))
                    throw new Exception($"{id} {label} stopped at {p.X},{p.Z} deck {p.Deck}");
            }
        }
    }
}
