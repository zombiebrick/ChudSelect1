using System;
using ChudSelect.Frontend;

class HuntClimb
{
    static void Main()
    {
        foreach(string id in PartySession.Heroes)
        {
            Route(id,"gallery",32,-10.5f,1,0,0,6);
            Route(id,"shaft",32,-9,1,0,0,6);
            Route(id,"north",-48,24,1,0,0,10);
            Route(id,"keep",-11,-14,-1,0,0,6);
            Route(id,"choir",7,23,-1,0,0,6);
            Route(id,"gable",3.5f,23,0,1,6,21);
            Route(id,"ruin",9.18f,27,0,1,0,9.27f);
            Route(id,"arch",32,-10.5f,1,0,0,0);
            Route(id,"stairs",0,9,0,1,0,6,false);
            Route(id,"collapse",32,-10.5f,1,0,0,6,true,8);
            Console.WriteLine(id+" traversal passed");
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
