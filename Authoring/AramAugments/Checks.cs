using System;
using System.IO;
using System.Collections.Generic;

namespace ChudSelect.Frontend
{
    // Keep isolated from Unity. The host owns cooldowns, targets and banked attacks.
    public class BattlePlayer
    {
        public object Build=new object();
        public string Champion;
        public int Combo,Life,Team;
        public float Hp=800,MaxHp=1000,X,Y,Z,Yaw,Shield,ShieldTime,Slow,Chill,Burn,Stun,Buff;
        public BattlePlayer FireFrom;
    }
    static class Checks
    {
        static void Verify(bool condition) {if(!condition) throw new Exception("Augment regression");}
        static AramAugments Grant(int id)
        {
            var a=new AramAugments(0);
            var packet=new MemoryStream(new byte[18]);
            packet.Position=4;
            new BinaryWriter(packet).Write((ushort)id);
            packet.Position=0;
            a.Read(new BinaryReader(packet));
            return a;
        }
        static void Main()
        {
            var names=new HashSet<string>();
            var mechanics=new HashSet<string>();
            var tiers=new HashSet<string>();
            var p=new BattlePlayer();
            var q=new BattlePlayer();
            for(int id=1;id<=AramAugments.Total;id++)
            {
                var c=AramAugments.Lookup(id);
                Verify(names.Add(c.Name));
                Verify(mechanics.Add(c.Trigger+"/"+c.First+"/"+c.Second));
                if(c.Trigger==0)
                {
                    var a=Grant(id);
                    p=new BattlePlayer{Slow=1};
                    q=new BattlePlayer{Shield=300};
                    float amount=a.Hit(p,q,0,100);
                    Verify(amount>100 || p.Hp>800 || p.Shield>0 || p.Slow==0 || q.Slow>0 || q.Burn>0 || q.Stun>0 || q.Shield<300 || c.First>=10);
                }
            }
            var seen=new HashSet<int>();
            foreach(string hero in AramAugments.Heroes)
            for(uint seed=0;seed<12000;seed++)
            {
                p.Champion=hero;
                var a=new AramAugments(seed);
                var guest=new AramAugments();
                for(int n=1;n<=7;n++)
                {
                    Verify(a.Offer(p,AramAugments.Unlock(n-1)-1,0)==null);
                    var packet=new MemoryStream();
                    a.Write(new BinaryWriter(packet));
                    Verify(packet.Length==18);
                    packet.Position=0;
                    guest.Read(new BinaryReader(packet));
                    bool special=false;
                    for(int i=0;i<3;i++)
                    {
                        var card=a.Offer(p,AramAugments.Unlock(n-1),i);
                        Verify(card!=null && card==guest.Offer(p,18,i));
                        Verify(card.Exclusive==null || card.Exclusive==hero);
                        tiers.Add(card.Tier);
                        seen.Add(card.Id);
                        special|=card.Exclusive!=null;
                        for(int j=0;j<i;j++) Verify(card.Trigger!=a.Offer(p,18,j).Trigger && card.Tier==a.Offer(p,18,j).Tier);
                        for(int j=0;j<a.Count;j++) Verify(card!=a.Owned(j));
                    }
                    if(n==1 || n==2 || n==5) Verify(special);
                    int slot=(int)(seed%3);
                    int id=a.Offer(p,18,slot).Id;
                    Verify(a.Pick(p,18,slot,id) && !a.Pick(p,18,slot,id));
                    a.Spawn();
                    Verify(a.Count==n);
                }
                Verify(a.Offer(p,18,0)==null);
            }
            Verify(tiers.Count==6 && seen.Count==AramAugments.Total);
            for(int i=0;i<5;i++)
            {
                var hero=Grant((25+i)*105+1);
                int skill=i==0?1:0;
                p=new BattlePlayer{Champion=AramAugments.Heroes[i],Combo=1};
                q=new BattlePlayer();
                Verify(hero.Hit(p,q,skill,200)==200);
                p.Life=100; p.Buff=9; p.Combo=6;
                Verify(hero.Hit(p,q,skill,250)>250);
            }
            // Auto + charged skill. Repeated attacks cannot bank unbounded damage.
            p=new BattlePlayer();
            q=new BattlePlayer();
            var charge=Grant(12);
            float bonus=charge.Owned(0).Power*14;
            for(int i=0;i<4;i++)
            {
                charge.Hit(p,q,0,100);
                for(int j=0;j<300;j++) charge.Tick(p);
            }
            Verify(charge.Hit(p,q,1,100)==100+bonus);
            Verify(charge.Hit(p,q,1,100)==100);
            charge.Hit(p,q,0,100);
            charge.Spawn();
            Verify(charge.Hit(p,q,1,100)==100);
            var heal=Grant(10);
            heal.Hit(p,q,0,100);
            for(int i=0;i<300;i++) heal.Tick(p);
            Verify(p.Hp==800+8*heal.Owned(0).Power);
            p=new BattlePlayer();
            q=new BattlePlayer();
            var sample=Grant(1);
            var npc=new BattlePlayer{Build=null};
            Verify(sample.Hit(p,npc,0,100)==100);
            Verify(sample.Hit(p,q,0,100)==144);
            for(int i=0;i<299;i++) sample.Tick(p);
            Verify(sample.Hit(p,q,0,100)==100);
            sample.Tick(p);
            Verify(sample.Hit(p,q,0,100)==144);
            Console.WriteLine("PASS: {0} unique mechanics, {1} seen in 420,000 drafts, six tiers, cooldown, NPC exclusion, replication.",mechanics.Count,seen.Count);
        }
    }
}


