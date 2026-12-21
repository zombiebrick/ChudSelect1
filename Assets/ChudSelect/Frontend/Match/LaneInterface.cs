using UnityEngine;
using static UnityEngine.Mathf;
using Briar=ChudSelect.Champions.Broccosloan.BriarMeter;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        static readonly Color Parchment=new Color(1,.97f,.84f), Slate=new Color(.025f,.072f,.082f,.94f),
            Brass=new Color(.61f,.5f,.29f), Azure=new Color(.32f,.68f,1);
        static readonly string[][] abilities={
            new[]{"Chomp","Sewer Dive","Small Cig","Niccy Rush"},
            new[]{"Burger Boke","Chud Mode","Gem Alarm","Spaceglider"},
            new[]{"Upheaval","Vinehook","Leafburst","Heartwood"},
            new[]{"Bober Kurwa","Literature","Kawaii","Polska Gurom"},
            new[]{"Fault Line","Monster Shield","Divine Mog"},
            new[]{"Brick Recall","Pickle Tab","Brick Surf","Catastrophe"},
            new[]{"Earthfall","Stonecast","Bough Leap","Return"}
        };
        void Caption(float x,float y,float width,string s,Color c,int size=13)
        {
            Label(x+1,y+1,width,s,Color.black,size);
            Label(x,y,width,s,c,size);
        }
        static void Jewel(float x,float y,float d,Color c)
        {
            RatHud.Stamp(1,x-d/2,y-d/2,d,d,c);
            RatHud.Stamp(2,x-d/2,y-d/2,d,d,Gold);
        }
        static void Strip(float x,float y,float width,float height)
        {
            RatHud.Stamp(0,x-width*.64f,y-8,width*1.28f,height+16,Slate);
            RatHud.Stamp(3,x-width*.5f,y+height,width,1.4f,Brass);
            Jewel(x-width*.5f,y+height,7,Gold);
            Jewel(x+width*.5f,y+height,7,Gold);
        }
        void ScoreStrip(float x,BattlePlayer p,string objective)
        {
            Strip(x,2,278,35);
            Caption(x-112,6,54,battle.Scores[p.Team].ToString(),Ally,18);
            Caption(x+112,6,54,battle.Scores[1-p.Team].ToString(),Enemy,18);
            Caption(x,9,178,battle.Ready?objective:"Synchronizing…",Parchment,14);
        }
        string MatchGoal=>battle.Titan?"Slay Chuddle":battle.Lane?"Destroy the nexus":"Training    •    Sparring";
        void ArenaTarget(float x,BattlePlayer p)
        {
            foreach(var npc in battle.Players)
            {
                if(npc.Build!=null || npc.Team==p.Team)continue;
                Caption(x,7,204,npc.Name,Parchment,14);
                Box(x,29,196,16,Ink);
                float hp=192*Clamp01(npc.Hp/Max(1,npc.MaxHp));
                Box(x-96+hp/2,31,hp,12,new Color(.65f,.17f,.12f));
                Caption(x,27,196,CeilToInt(npc.Hp)+" / "+CeilToInt(npc.MaxHp)+" HP",Parchment,12);
                return;
            }
            Caption(x,8,204,"Hits    "+p.Hits,Gold,14);
            Caption(x,28,204,"Damage    "+FloorToInt(p.Damage).ToString("N0"),Parchment,13);
        }
        void TradingStrip(BattlePlayer p)
        {
            bool offer=p.Augments.Available(p.Level);
            Strip(130,5,211,48);
            Caption(64,9,92,"B    Shop",Parchment);
            Caption(183,9,126,p.Build.Gold+" gold",Gold);
            Caption(130,29,220,offer?"G    Choose an augment":"G    Augments    "+p.Augments.Count+" / 7",offer?Ally:Parchment);
            bool atShop=SharedBattle.Market(p);
            if(atShop && p.Build.Gold>=350)
            {
                bool affordable=false;
                for(int id=1;id<AramItems.All.Length;id++)
                {
                    int cost=p.Build.Price(id);
                    if(cost>=0 && cost<=p.Build.Gold){affordable=true;break;}
                }
                if(affordable)
                {
                    RatHud.Stamp(0,5,60,250,31,Slate);
                    Caption(130,64,231,p.Hp<=0?"B    Shop before respawn":battle.Lane?"B    Equip before leaving":"B    Buy equipment",Gold,13);
                }
            }
            if(!battle.Lane && !atShop && p.Build.Gold>=350)
            {
                float distance=Vector2.Distance(new Vector2(p.X,p.Z),new Vector2(p.BaseX,p.BaseZ));
                Caption(130,59,250,"Spawn "+CeilToInt(distance)+" m away    •    Shop within 4 m",Parchment,12);
            }
        }
        void TopStrip(float w,float h,float scale,BattlePlayer p)
        {
            if(battle.Practice)
            {
                Strip(130,5,211,48);
                Caption(130,9,202,FrontDoor.ScoreHero(p.Champion),Gold,14);
                Caption(130,29,202,"Kills   "+p.Kills+"     •     Deaths   "+p.Deaths,Parchment,12);
            }
            else TradingStrip(p);
            ScoreStrip(w/2,p,MatchGoal);
            Caption(w/2,41,170,"TAB    Scoreboard",Parchment,11);
            float x=w-133;
            Strip(x,5,213,48);
            if(!battle.Lane)
            {
                ArenaTarget(x,p);
                return;
            }
            var goal=battle.Objective(1-p.Team);
            Caption(x,9,220,(goal.Champion=="nexus"?"Nexus":Abs(goal.Z)==30?"Outer tower":"Inhibitor")+"     "+RoundToInt(Vector2.Distance(new Vector2(p.X,p.Z),new Vector2(goal.X,goal.Z)))+" m",Gold);
            Box(x,38,196,2,Brass);
            for(int i=0;i<6;i++)
            {
                var u=battle.Units[i];
                Jewel(x+u.Z*(p.Team==0?1:-1),39,i%3==2?16:12,u.Hp<=0?Slate:u.Team==p.Team?Ally:Enemy);
            }
            Box(x+p.Z*(p.Team==0?1:-1),30,3,17,Color.white);
            if(inSights)
            {
                RatHud.Stamp(0,w/2-130,81,260,32,new Color(.31f,.025f,.01f,.94f));
                Caption(w/2,85,245,"UNDER TOWER FIRE",Color.Lerp(Gold,Color.white,.5f+.5f*Sin(Time.unscaledTime*14)),15);
            }
            float side=p.Team==0?-1:1;
            var stall=lens.WorldToScreenPoint(new Vector3(5*side,3.55f,101*side));
            if(stall.z>0 && stall.z<25 && h-stall.y/scale>68)
                Caption(stall.x/scale,h-stall.y/scale,225,p.Team==0?"B    Mushroom merchant":"B    Plague doctor",Gold,15);
        }
        static string ControlState(BattlePlayer p)
        {
            if(p.Stun>0)return (p.Airborne?"Airborne":"Stunned")+"   "+(Ceil(p.Stun*10)/10).ToString("0.0")+"s";
            if(p.RootTicks>0)return "Rooted   "+(Ceil(p.RootTicks/6f)/10).ToString("0.0")+"s";
            return "";
        }
        // Both bars use the same scale. A full-health shield expands the scale so
        // its entire value remains visible without spilling into the frame.
        static float HealthScale(BattlePlayer p)=>Max(1,Max(p.MaxHp,p.Hp+p.Shield+p.Bark+p.Fat));
        static void ShieldSegment(BattlePlayer p,float left,float top,float width,float height)
        {
            float amount=p.Shield+p.Bark+p.Fat;
            if(amount<=0)return;
            float scale=width/HealthScale(p);
            float start=left+p.Hp*scale,length=amount*scale;
            float x=start+.5f*length;
            Box(x,top,length,height,new Color(.53f,.81f,.91f));
            Box(x,top,length,height*.5f,new Color(.85f,.97f,1));
            Box(x,top,length,1,Color.white);
            if(p.Fat>0)
            {
                float size=p.Fat*scale;
                Box(start+size*.5f,top,size,height,new Color(.95f,.55f,.08f));
                Box(start+size*.5f,top,size,2,new Color(1,.86f,.44f));
            }
            if(length>2)Box(start+.5f,top,1,height,Ink);
        }
        void HealthPlate(BattleActor actor,float x,float y)
        {
            var p=actor.State;
            Color hp=actor==own?new Color(.49f,.76f,.36f):p.Team==battle.Me.Team?Ally:new Color(.83f,.19f,.13f);
            string control=ControlState(p);
            if(control!="")
            {
                RatHud.Stamp(0,x-72,y-23,144,24,Slate);
                Caption(x,y-22,146,control,p.Stun>0?Gold:Ally,12);
                Box(x,y-2,85*Clamp01(p.Stun>0?p.Stun:p.RootTicks/60f),1.5f,p.Stun>0?Gold:Ally);
            }
            // The bottom HUD already identifies the local player.
            if(actor!=own)Caption(x,y-4,190,p.Name+(p.Build!=null?"":"    "+CeilToInt(p.Hp)),Parchment,12);
            const float width=112;
            float left=x-width/2,top=y+15;
            float full=HealthScale(p);
            float fill=Clamp01(p.Hp/full)*width;
            Color iron=new Color(.045f,.037f,.035f,.98f);
            Color silver=new Color(.69f,.66f,.57f);
            Box(x,top-2,width+6,12,iron);
            Box(x,top-1,width+3,10,silver);
            Box(x,top,width+2,8,iron);
            if(actor.HitTime>0)
            {
                float loss=Min(width-fill,width*actor.Damage/full)*SmoothStep(0,1,actor.HitTime/.55f);
                Box(left+fill+loss/2,top+1,loss,6,Gold);
            }
            Box(left+fill/2,top+1,fill,6,hp);
            Box(left+fill/2,top+1,fill,1,new Color(1,.97f,.81f,.52f));
            Box(left+fill/2,top+5,fill,2,new Color(.07f,.02f,.02f,.39f));
            ShieldSegment(p,left,top+1,width,6);
            if(p.Champion=="kaiser")
            {
                float amount=width*p.MogPercent*.01f;
                Box(x,top+10,width+2,4,iron);Box(left+amount*.5f,top+10,amount,2,p.Divine?Color.white:Gold);
                bool active=p.AuraTicks>0;
                float row=top+20;
                RatHud.Stamp(3,x-27,row-1,54,2,Brass);
                for(int i=0;i<3;i++)
                {
                    float u=x+15*(i-1);
                    if(active)RatHud.Stamp(4,u-10,row-10,20,20,Azure);
                    Jewel(u,row,12,iron);
                    if(i<p.AuraStacks)
                        RatHud.Stamp(1,u-4,row-4,8,8,active?new Color(.6f,.96f,1):Gold);
                }
            }
            else if(p.Champion=="zombiebrick")
            {
                float amount=width*p.Bricks/BattlePlayer.BrickLimit;
                Box(x,top+10,width+2,4,iron);
                Box(left+amount*.5f,top+10,amount,2,new Color(1,.51f,.74f));
            }
            else if(p.Build!=null && p.Build.MaxMana>0)
            {
                float mana=width*p.Build.Mana/p.Build.MaxMana;
                Box(x,top+10,width+2,4,iron);
                Box(left+mana/2,top+10, mana,2,Azure);
            }
            Jewel(x+59,top+4,10,iron);
            if(p.Build==null)
            {
                Jewel(x-59,top+4,10,iron);
                return;
            }
            Jewel(x-65,top+4,21,iron);
            Caption(x-65,top-5,24,p.Level.ToString(),Parchment,10);
        }

        void Stats(float x,float y,BattlePlayer p,Color tone)
        {
            Box(x+14,y+16,162,104,Slate);
            for(int edge=16;edge<=119;edge+=103)
            {
                Box(x+12,y+edge,160,1,Brass);
                Jewel(x-67,y+edge,10,tone);
            }
            void Stat(int index,string name,string value,Color color)
            {
                float v=y+20+18*index;
                Caption(x-26,v,72,name,color,12);
                Caption(x+32,v,49,value,Parchment,12);
            }
            int physical=0,magic=0,essence=0,ward=0;
            foreach(byte id in p.Build.Slots)
            {
                var t=AramItems.All[id];
                physical+=t.Physical;magic+=t.Magic;essence+=t.Essence;ward+=t.Ward;
            }
            Stat(0,"Physical",physical+"%",new Color(1,.66f,.42f));
            Stat(1,"Magic",magic+"%",Azure);
            Stat(2,"Essence",essence+"%",new Color(.84f,.65f,1));
            Stat(3,"Ward",ward.ToString(),Ally);
            Stat(4,"K / D",p.Kills+" / "+p.Deaths,Gold);
        }
        static string SloanStatus(BattlePlayer p)
        {
            if(p.Life>0)return "R   •   Return early";
            if(p.Return>0)return "Returning to Sloan";
            if(p.Ritual>0)return "Ritual";
            if(p.Stun>0 || p.Hp<=0)return "";
            string prompt=p.VaultWindow>0?"Click to vault":p.EFrame>=22 && p.EFrame<=37?"E to recall":"";
            if(p.Charges==1)prompt=Briar.SlamHint(p.SlamTicks);
            if(p.Charges==2)prompt=p.Cd[1]<=0?"Q now    •    Rectangular eruption":"Blade planted";
            if(p.Canopy>0)prompt+=(prompt!=""?"     •     ":"")+"Burst in "+(Ceil(p.Canopy*10)*.1f).ToString("0.0")+" s";
            if(prompt!="")return prompt;
            return "LMB  Slash   •   Hold  Charge   •   RMB  "+(p.SpinTicks>0?(Ceil(p.SpinTicks/6f)*.1f).ToString("0.0")+" s":"Spin");
        }
        void SloanHint(float center,float y,int i)
        {
            string detail=i==0?"Launch foes. Q while planted cancels recovery and erupts in a rectangle. 8 s.":
                i==1?"Aim at the ground up to 40 m away. Click during the vault window to follow.":
                "Gain 15% max HP as a shield. After 3 s, deal 180 damage within 4.5 m.";
            Box(center,y-39,514,33,Slate);
            Box(center,y-7,514,1,Brass);
            Caption(center,y-33,508,detail,Parchment,12);
        }
        static readonly Color HuntWine=new Color32(65,13,17,245);
        void PickleBurst(float w,float h,float age,bool revive=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float t=Clamp01(age);
            float scale=SmoothStep(.06f,1,Clamp01(t*9))*(1-SmoothStep(0,1,InverseLerp(.78f,1,t)));
            if(scale<.01f)return;
            float side=h*(revive?.46f:.29f)*scale*(1+.12f*Sin(17*t)*Exp(-2*t));
            var pivot=new Vector2(w*.5f,h*(.46f+.04f*(1-scale)));
            var matrix=GUI.matrix;
            var color=GUI.color;
            try
            {
                GUIUtility.RotateAroundPivot(-17+24*Sin(12*t)*Exp(-2*t),pivot);
                GUI.color=Color.white;
                float spin=1-Pow(1-t,1.55f);
                FrontDoor.DrawTab(new Rect(pivot.x-side*.5f,pivot.y-side*.5f,side,side),false,8*PI*spin);
            }
            finally{GUI.matrix=matrix;GUI.color=color;}
        }

        void DrawLoadout(float w,float h,BattlePlayer p)
        {
            var b=p.Build;
            int hero=FrontDoor.Hero(p.Champion);
            float x=Round(w*.5f-(battle.Practice?360:310)),y=h-142;
            Color tone=hero==5?new Color(1,.51f,.74f):hero==2?new Color(.59f,.89f,.42f):hero==0?new Color(1,.68f,.34f):
                hero==1?new Color(1,.49f,.27f):hero==3?new Color(.51f,.81f,1):Gold;
            string control=ControlState(p);
            if(control!="" && p.Hp>0)
            {
                RatHud.Stamp(0,w*.5f-164,y-31,328,36,Slate);
                Caption(w*.5f,y-24,305,control+(p.Stun>0?(p.Champion=="pickle" && (p.Cd[0]>0 || p.Stage>0 || p.EFrame>=0 || p.Heavy>0 || p.Smash>0 || p.Hurl>0 || p.Leap>0)?"    •    Cast paused":"    •    Cannot cast"):"    •    Can still cast"),p.Stun>0?Gold:Ally,14);
            }
            if(!battle.Practice)Stats(x-58,y,p,tone);
            if(frameArt)GUI.DrawTexture(new Rect(x,y,720,136),frameArt);
            inventory.Draw(new Rect(x+20,y+12,112,112));
            RatHud.Stamp(5,x+95,y+87,36,36,Ink);
            RatHud.Stamp(6,x+95,y+87,36,36,Gold);
            Caption(x+113,y+94,33,p.Level.ToString(),Gold,15);
            float center=x+320;
            void Bar(float top,float fraction,Color tint,string title,bool health=false)
            {
                Box(center,y+top,356,15,Ink);
                float length=352*Clamp01(fraction);
                Box(center-176+length*.5f,y+top+1,length,13,tint);
                Box(center-176+length*.5f,y+top+1,length,2,new Color(1,1,1,.26f));
                if(health && p.Shield+p.Bark+p.Fat>0)
                {
                    ShieldSegment(p,center-176,y+top+1,352,13);
                    Label(center-1,y+top-3,350,title,Color.black,12);
                    Label(center,y+top-4,350,title,Color.black,12);
                    Label(center+1,y+top-3,350,title,Color.black,12);
                    Label(center,y+top-2,350,title,Color.black,12);
                }
                Caption(center,y+top-3,350,title,Color.white,12);
            }
            float shield=p.Shield+p.Bark;
            Bar(15,p.Hp/HealthScale(p),new Color(.09f,.54f,.28f),CeilToInt(p.Hp)+" / "+CeilToInt(p.MaxHp)+" HP"+(shield>0?"    +"+CeilToInt(shield)+" shield":"")+(p.Fat>0?"   +"+CeilToInt(p.Fat)+" fat":""),true);
            if(hero==0)
            {
                var k=p.Rat;
                var n=k.N;
                if(n.Drag>0)
                {
                    float left=RatNicotine.IgniteAt-(RatNicotine.LightDuration-n.Drag);
                    bool ready=Abs(left)<=RatNicotine.Window;
                    Bar(31,1-n.Drag/RatNicotine.LightDuration,ready?new Color(.09f,.54f,.28f):Brass,
                        ready?"Light now    •    C or left click":left>0?"C or left click in "+left.ToString("0.0")+" s":"Too late");
                }
                else if(n.Channel>0)Bar(31,1-n.Channel/2,Brass,"Niccy Rush    •    Inhaling");
                else Caption(center,y+28,356,k.Dig>0?"Space to erupt    •    E to surface":
                    n.Misfire>0?"Missed the light":n.Rush>0?"Niccy Rush    "+n.Rush.ToString("0.0")+" s":
                    n.Nicotine>0?(n.Perfect?"Perfect light":"Lit")+"    "+n.Nicotine.ToString("0.0")+" s":
                    n.Withdrawal?"Withdrawal    •    Light with C or use R":
                    "Chomp consumes up to 3 cheese",tone,12);
            }
            else if(hero==1 && p.GlideTicks>0)
                Bar(31,p.GlideTicks/420f,new Color(.45f,.24f,.72f),"SPACEGLIDER    "+(p.GlideTicks/60f).ToString("0.0")+" s    •    "+p.DrumRate+" shots/s");
            else if(hero==1 && p.ChudTicks>0)
                Bar(31,p.ChudTicks/(float)BattlePlayer.ChudDuration,new Color(.67f,.12f,.12f),"MAXIMUM CHUD    "+(p.ChudTicks/60f).ToString("0.0")+" s    •    "+p.ShotsToHeavy+" to blue bolt");
            else if(hero==5)
            {
                string state=p.FieldCount+" on field";
                if(p.TabDown>0)state="Pickle Tab reviving…";
                else if(p.StormCharge>0)state=p.StormCharge>=BattlePlayer.FullStorm?"STORM!   Release":"Charging   "+(100*p.StormCharge/BattlePlayer.FullStorm)+"%";
                else if(p.PawTicks>0)state="Paw barrage  "+(p.PawTicks/60f).ToString("0.0")+"s";
                else if(p.BrickRecall>0)state="Gathering "+p.FieldCount;
                else if(p.BoulderReady)state="Q   Launch   ×"+p.BoulderCount;
                else if(p.BoulderTicks>0)state="In flight   ×"+p.BoulderCount;
                else if(p.BlastTicks>0)state="Impact   ×"+p.BoulderCount;
                else if(p.SurfTicks>0)state="Surf "+(p.SurfTicks/60f).ToString("0.0")+"s   •   "+p.FieldCount+" bricks";
                else if(p.TabDream>0)state="Dream  "+(p.TabDream/60f).ToString("0.0")+"s";
                else if(p.Bricks==0 && p.Hp>0 && p.Cd[1]<=0)state=p.FieldCount+" on field   •   Q";
                else if(p.Buff>0)state+="   •   Tab "+p.Buff.ToString("0.0")+"s";
                else if(p.TabReady)state+="   •   Tab armed";
                Bar(31,p.Bricks/(float)BattlePlayer.BrickLimit,new Color(.69f,.17f,.31f),$"{p.Bricks}/20   +{p.Bricks*3} DEF   •   {state}");
                if(p.Hp>0 && p.Buff>7)PickleBurst(w,h,(10-p.Buff)/3);
            }
            else if(hero==4)Bar(31,p.MogPercent*.01f,p.Divine?new Color(.12f,.56f,.69f):new Color(.61f,.37f,.07f),p.Divine?"DIVINE MOG   "+(p.MogTicks/60f).ToString("0.0")+"s":p.CanFlex?"MOG  100 / 100     •     C   DIVINE MOG":"MOG   "+CeilToInt(p.MogPercent)+" / 100"+(p.AuraTicks>0?"     •     Aura "+(p.AuraTicks/60f).ToString("0.0")+" s":""));
            else if(b.MaxMana>0)Bar(31,b.Mana/b.MaxMana,new Color(.08f,.34f,.69f),FloorToInt(b.Mana)+" / "+b.MaxMana+" mana");
            else Caption(center,y+28,356,hero==2?SloanStatus(p):
                p.Buff>0?"Empowered   "+p.Buff.ToString("0.0")+" s":
                hero==1?"Bulk "+CeilToInt(p.Fat)+"/"+CeilToInt(p.MaxHp)+"  •  Q spew   •  RMB + fire: missile":hero==3?"Every third hit slows":"Every third strike stuns",tone,12);
            bool form=hero==2 && p.Life>0;
            if(form)Briar.WardenClock(w*.5f,y-(control==""?34:66),p.Life);
            int planted=hero==2 && !form && p.Charges==2 && p.Hp>0?Clamp(RoundToInt(p.Cd[0]*60)-13,0,39):0;
            for(int i=0;i<(hero==4?3:4);i++)
            {
                float u=x+(hero==4?230:185)+90*i,v=y+70;
                int cost=b.Cost(i+1);
                float cd=p.Cd[i+1];
                bool lighting=hero==0 && p.Rat.N.Drag>0;
                if(lighting && i==2 || hero==0 && i==1 && p.Rat.Dig>0)cd=0;
                bool blocked=p.Stun>0 || hero==0 && (p.Rat.N.Channel>0 || lighting && i!=2 || p.Rat.Dig>0 && i!=1 || p.Rat.N.Rush>0 && i>=2) || (form && i==2 && p.RootTicks>0);
                bool needsMog=hero==4 && i==2 && !p.CanFlex;
                bool launch=hero==5 && i==0 && p.BoulderReady;
                int bricks=hero==5 && !launch?SharedBattle.BrickCost(i+1,p.Bricks):0;
                bool unavailable=hero==5 && (p.StormCharge>0 && i!=2 || p.Bricks<bricks || p.BrickRecall>0 || p.PawTicks>0 ||
                    i==0 && !launch && (p.BoulderCount>0 || p.Bricks==20 && p.FieldCount==0));
                bool ready=!unavailable && !blocked && !needsMog && cd<=0 && b.Mana>=cost;
                bool erupt=i==0 && planted>0 && ready;
                if(i>0)Jewel(u-45,v,7,tone);
                if(erupt)RatHud.Stamp(4,u-39,v-39,78,78,Gold);
                RatHud.Stamp(1,u-27,v-27,54,54,erupt?new Color(.68f,.34f,.04f):Slate);
                RatHud.Stamp(2,u-27,v-27,54,54,ready?tone:Color.gray);
                GUI.color=erupt?Color.white:ready?Parchment:new Color(.5f,.52f,.56f,.4f);
                var rect=new Rect(u-15,v-16,30,30);
                FrontDoor.DrawAbility(hero,i,rect,form);
                GUI.color=Color.white;
                if(!ready)Caption(u,v-12,70,cd>0?cd.ToString("0.0"):blocked?"×":unavailable?(p.StormCharge>0 || p.BrickRecall>0 || p.PawTicks>0?"…":i==0?"Full":"Low"):needsMog?(p.Divine?"ON":"MOG"):"Mana",Color.white,14);
                RatHud.Stamp(5,u-10,v+11,20,20,Ink);
                RatHud.Stamp(6,u-10,v+11,20,20,tone);
                Caption(u,v+11,20,"QECR"[i].ToString(),Parchment,11);
                if(hero==2 && !form && i<3)
                {
                    if(i==0 && planted>0)Briar.EruptionTimer(u,v,28,planted,ready);
                    if(i==2 && p.Canopy>0)
                    {
                        float time=42*Clamp01(p.Canopy/3f);
                        Box(u+30,v-21,4,42,Ink);
                        Box(u+30,v+21-time,3,time,Ally);
                    }
                    if(control=="" && p.Hp>0 && Cursor.lockState!=CursorLockMode.Locked && !UrgentCombatCue &&
                        new Rect(u-39,v-26,78,74).Contains(Event.current.mousePosition))
                        SloanHint(center,y,i);
                }
                if(hero==4 && control=="" && p.Hp>0 && Cursor.lockState!=CursorLockMode.Locked && !UrgentCombatCue &&
                    new Rect(u-39,v-26,78,74).Contains(Event.current.mousePosition))
                {
                    string hint=i==0?"Q after a swing slams immediately. Three hits ignite a damaging aura.":
                        i==1?"Spend all Mog for "+CeilToInt(p.MonsterShield)+" shield. Drink to attack faster for 6 s.":
                        "Activate at 100 Mog to empower attacks and Q until the meter empties.";
                    RatHud.Stamp(0,center-276,y-49,552,42,Slate);
                    Caption(center,y-39,532,hint,Parchment,13);
                }
                if(hero==5)Caption(u+25,v+4,32,launch?"GO":bricks.ToString(),launch?Gold:tone,12);
                if(cost>0)Caption(u+26,v+4,32,cost.ToString(),Azure,11);
                string name=hero==4 && i==0?(p.Charging?"RELEASE":p.Divine?"Divine Fault":"Fault Line"):erupt?"ERUPT NOW":abilities[form?6:hero][i];
                Caption(u,v+29,92,name,erupt?Gold:ready?Parchment:Color.gray,name.Length>12?10:11);
            }
            RatHud.Stamp(3,x+144,y+119,352,3,Gold,0,p.Level>=18?1:p.Xp/(90f+17*p.Level));
            if(battle.Practice)
            {
                float u=x+604;
                Box(u,y+18,162,101,Slate);
                Box(u,y+18,162,1,Brass);
                Box(u,y+118,162,1,Brass);
                Caption(u,y+27,152,"Damage dealt",Gold,12);
                Caption(u,y+46,152,FloorToInt(p.Damage).ToString("N0"),Parchment,20);
                Caption(u,y+78,156,p.Hits+" hits",Parchment,12);
                Caption(u,y+95,156,(p.Hits>0?RoundToInt(p.Damage/p.Hits):0)+" average per hit",Parchment,11);
            }
            else for(int i=0;i<6;i++)
            {
                int id=b.Slots[i];
                float u=x+548+i%3*56,top=y+18+i/3*51;
                Box(u,top,48,48,id==0?Brass:tone);
                Box(u,top+1,46,46,Slate);
                if(id!=0)AramMarket.Icon(new Rect(u-22,top+2,44,44),id);
                else RatHud.Stamp(2,u-9,top+15,18,18,Brass);
            }

        }
    }
}
