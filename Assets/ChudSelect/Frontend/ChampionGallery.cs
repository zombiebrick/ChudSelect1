using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        int preview;
        static readonly string[] abilityNames={
            "Chomp","Sewer Dive","Small Cig","Niccy Rush",
            "Burger Boke","Chud Mode","Gem Alarm","Spaceglider",
            "Upheaval","Vinehook","Leafburst","Heartwood",
            "Bober Kurwa","Polish Literature","Kawaii Overload","Polska Gurom",
            "Fault Line","Monster Shield","Divine Mog","",
            "Brick Recall","Pickle Tab","Brick Surf","Kawaii Catastrophe"};
        static readonly string[] tips={
            "Bite forward. Cheese amplifies damage.","Dive under the ground and erupt.","Press C again or click when the bar turns green.","Inhale for 2s, then rush for 10s and refresh Q and E.",
            "Hold to spew fat then HP to 50%. No cooldown.","18.75s of rapid fire. Every third shot fires a blue bolt.","Bell stun + shield. 4s of +25% speed, +15% shots and R at 20/s.","Hold fire for 7s of piercing rounds at 15/s.",
            "Tap LMB to chain strikes. Q launches foes.","Throw up to 40 m. Recast to pull. Click to vault.","Shield yourself for 3 seconds, then blast nearby enemies.","Transform into the Warden and gain a new set of abilities.",
            "Send Bober out and back.","Draw enemies toward the open book.","Heal allies and damage nearby foes.","Call down a diving eagle.",
            "Chain a slam after either swing.","Spend Mog on a shield and swing faster.","Full Mog unlocks empowered attacks.","",
            "Recall every brick including the road. Press Q again to launch.","10s of speed, damage, healing and distortion. Revive if ready or active.",
            "Surf for 4s. Tap LMB to throw or hold for Brick Storm. Jump with the board.","8 bricks. Six paw slams hit the aimed area."};
        static readonly Texture2D[] strips=new Texture2D[PartySession.Heroes.Count];
        static Texture2D picklePrint;
        static Material pickleSpin;
        internal static void DrawTab(Rect rect,bool icon=false,float turn=0)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(!picklePrint)picklePrint=Resources.Load<Texture2D>("ZombieBrick/PickleRick");
            if(!pickleSpin)pickleSpin=new Material(Resources.Load<Shader>("ZombieBrick/FX/Spinner")){hideFlags=HideFlags.HideAndDontSave};
            pickleSpin.SetFloat("_Turn",turn);
            pickleSpin.SetFloat("_Icon",icon?1:0);
            pickleSpin.SetColor("_Tint",GUI.color);
            Graphics.DrawTexture(rect,picklePrint,pickleSpin);
        }
        internal static void DrawAbility(int hero,int slot,Rect rect,bool form=false)
        {
            if(hero==5 && slot==1){DrawTab(rect,true);return;}
            if(hero==5)slot=slot==0?2:slot==2?0:slot;
            if(hero==2 && (form || slot>=2))
            {
                GUI.DrawTexture(rect,Champions.Broccosloan.BriarMeter.Crest(form && slot<3?slot+2:slot-2));
                return;
            }
            if(!strips[hero])strips[hero]=Resources.Load<Texture2D>(hero==2?"BriarDials":"Aram/Hud/Glyphs"+ids[hero]);
            if(strips[hero])GUI.DrawTextureWithTexCoords(rect,strips[hero],new Rect(slot*.25f,0,.25f,1));
        }
        public void PreviewAbility(int j)
        {
            if(stage==null || j<0 || j>3)return;
            preview=j;stage.ActionPose(j);sound.PlayOneShot(turn,.47f);
        }
        void Gallery(bool ready)
        {
            float x=28-80*Exp(-sceneAge*9),y=99;
            Inlay(x,y,298,400);
            Text(x+18,y+5,220,38,"Champions",25,ivory,-1,true);
            Pic(new Rect(x+250,y+8,32,32),rose,Color.white);
            for(int i=0;i<ids.Length;i++)
            {
                float top=y+48+i*57;
                bool selected=i==featured;
                var rect=new Rect(x+6,top,286,54);
                bool locked=LockedPick(i);
                bool hover=!locked && !ready && Hot(rect);
                if(selected||hover)
                {
                    Fill(x+6,top,286,54,selected?new Color(.35f,.16f,.05f,.94f):new Color(.12f,.26f,.34f,.82f));
                    Pic(rect,metal,A(gold,selected?.13f:.05f));
                    Fill(x+6,top,4,54,selected?gold:dim);
                }
                Fill(x+76,top+54,206,1,A(line,selected?.85f:.39f));
                Face(i,x+19,top+4,46,selected);
                Text(x+82,top+1,205,30,names[i],i==2?19:21,ivory,-1,true);
                Text(x+82,top+28,204,23,locked?"LOCKED   /   REWORK":roles[i],14,selected?gold:dim,-1);
                if(!locked && !ready && Press(rect)) Feature(i);
            }
            x=w-326+80*Exp(-sceneAge*9);
            Inlay(x,y,300,310);
            Text(x+14,y+18,272,22,roles[featured],15,gold);
            Text(x+10,y+41,280,47,names[featured],featured==2?25:29,ivory,0,true);
            Trim(x+19,y+100,262);
            int current=featured==4?Min(2,preview):preview;
            for(int j=0;j<(featured==4?3:4);j++)
            {
                var r=new Rect(x+(featured==4?53:19)+j*68,y+122,57,57);
                if(Hot(r))current=j;
                if(Press(r))PreviewAbility(j);
                Color edge=current==j?ivory:gold;
                if(current==j)Fill(r.x+8,r.y+74,41,2,gold);
                RatHud.Stamp(1,r.x,r.y,57,57,ink);
                RatHud.Stamp(2,r.x,r.y,57,57,edge);
                var tint=GUI.color;
                GUI.color=ivory;
                DrawAbility(featured,j,new Rect(r.x+13,r.y+12,31,31));
                GUI.color=tint;
                RatHud.Stamp(5,r.x+18,r.y+46,21,21,ink);
                RatHud.Stamp(6,r.x+18,r.y+46,21,21,edge);
                Text(r.x,r.y+45,57,24,"QECR"[j].ToString(),14,ivory);
            }
            int index=featured*4+current;
            Text(x+10,y+203,280,32,abilityNames[index],20,gold,0,true);
            if(index==8)
            {
                Text(x+7,y+231,286,18,tips[index],13,ivory);
                Text(x+7,y+249,286,18,"Hold LMB on any swing to charge.",13,ivory);
                Text(x+7,y+267,286,18,"Q while planted hits a rectangle ahead.",12,gold);
                Text(x+9,y+285,282,20,"8 s cooldown    •    Click to preview",12,dim);
                return;
            }
            label.wordWrap=true;
            Text(x+13,y+233,274,43,tips[index],16,ivory,0,false,false);
            label.wordWrap=false;
            Text(x+9,y+277,282,25,featured==5?"VOICEVOX: Kasukabe Tsumugi":"Click an ability to preview",14,dim);
        }
    }
}
