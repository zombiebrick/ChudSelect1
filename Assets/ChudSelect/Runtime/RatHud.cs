using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    sealed partial class RatHud
    {
        static readonly Color Ink=new Color(.095f,.067f,.06f,.96f), Mint=new Color(.67f,1,.81f),
            Gold=new Color(.98f,.75f,.39f), Coral=new Color(1,.38f,.24f), White=new Color(1,.949f,.816f),
            Red=new Color(.64f,.075f,.081f), Brass=new Color(.70f,.49f,.245f), Muted=new Color(.77f,.705f,.60f);
        readonly RatPackHud pack;
        readonly ChampionStatuses statuses;
        public RatHud(RatPackHud packHud,ChampionStatuses markers) { pack=packHud; statuses=markers; }
        GUIStyle style;
        static void Box(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Label(float x,float y,float w,string text,Color c,int size=13)
        {
            style.fontSize=size;
            style.normal.textColor=new Color(0,0,0,.86f);
            GUI.Label(new Rect(x+1,y+1,w,24),text,style);
            style.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,24),text,style);
        }
        void Rush(RatNicotine n,float w,float h,float bannerY)
        {
            float duration=n.ShortRush?5:10;
            float burst=Clamp01((n.Rush-duration+.82f)/.82f);
            float f=n.Channel>0?1-n.Channel/2:n.Rush>0?n.Rush/duration:n.Crash/.74f;
            float energy=n.Channel>0?f:burst;
            var saved=GUI.matrix;
            if(energy>0)
            {
                Vector2 center=new Vector2(w/2,h*.48f);
                for(int i=0;i<46;i++)
                {
                    float travel=Repeat(Time.time*1.24f+i*.618f,1);
                    float r=n.Channel>0?1-travel:travel;
                    float a=i*2.4f;
                    Vector2 outer=new Vector2(w*.72f*Sin(a),h*.82f*Cos(a));
                    float len=outer.magnitude;
                    GUIUtility.RotateAroundPivot(Atan2(outer.y,outer.x)*Rad2Deg,center);
                    var tint=i%3==0?Gold:Coral;
                    tint.a=.65f*energy*Sin(PI*travel);
                    Box(center.x+len*(.31f+.55f*r),center.y,len*.44f,1+i%4,tint);
                    GUI.matrix=saved;
                }
            }
            float x=w/2,y=bannerY;
            string title=n.Channel>0?"INHALE   "+n.Channel.ToString("0.0"):n.Crash>0?"BURNOUT":
                (n.ShortRush?"MAX NICCY":"NICCY RUSH")+(burst>0?"":"   "+n.Rush.ToString("0.0"));
            GUIUtility.ScaleAroundPivot(Vector2.one*(1+.62f*burst),new Vector2(x,y));
            GUIUtility.RotateAroundPivot(-4*burst,new Vector2(x,y));
            Box(x-143,y-22,286,44,Ink);
            Label(x-142,y-15,284,title,Gold,21);
            Box(x-134,y+13,268*f,4,Coral);
            GUI.matrix=saved;
        }
        public void DrawArena(RatNicotine n,Texture portrait,float w,float h,bool guardVisible)
        {
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            var color=GUI.color;
            float width=Min(w*.39f,h*.68f);
            var closeup=new Rect(w-width-14,72,width,width/1.5f);
            if(n.Drag+n.Misfire+n.Exhale>0 && portrait)
            {
                float fade=n.Drag>0?SmoothStep(0,1,(RatNicotine.LightDuration-n.Drag-.13f)/.06f):
                    Clamp01((Max(n.Exhale,n.Misfire)-.04f)/.22f);
                GUI.color=new Color(1,1,1,fade);
                GUI.DrawTexture(closeup,portrait,ScaleMode.StretchToFill,true);
                GUI.color=Color.white;
            }
            if(n.Rush+n.Channel+n.Crash>0)Rush(n,w,h,157);
            if(n.Drag>0)DrawFlint(w*.5f,h-(guardVisible?295:212),n.Drag);
            float x=68;
            Veil(x,h-36,140,71);
            Label(x-62,h-62,124,n.Withdrawal?"WITHDRAWAL":"RUSH    "+n.Meter+"%",n.Withdrawal?Coral:White,12);
            for(int i=0;i<5;i++)Stamp(n.ShortRush || i<n.Meter/20?1:15,x-48+i*20,h-35,16,16,Gold);
            pack.Draw(n,new Rect(12,h-212,112,140),closeup);
            GUI.color=color;
        }

        public void Draw(RatCombat k,Camera camera,Vector3 target,Texture portrait,int targetMaxHp=1670)
        {
            if(style==null) style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            var prev=GUI.matrix;
            float scale=Min(Screen.width/990f,Screen.height/550f,Max(1,Screen.height/840f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale,x=w*.5f,y=h-105;
            var n=k.N;
            var t=k.Targets[0];
            var mark=k.Cheese[0];
            bool close=n.Drag+n.Misfire+n.Exhale>0;
            float pw=Min(w*.44f,h*.83f),ph=pw/1.5f;
            float left=w-18-pw;
            var cinematic=new Rect(left,h*.045f,pw,ph);
            if(close)
            {
                float fade=n.Drag>0?(1.8f-n.Drag>=.165f?1:0):Clamp01((Max(n.Exhale,n.Misfire)-.04f)/.22f);
                Box(0,0,w,h,new Color(.012f,.016f,.03f,.29f*fade));
                GUI.color=new Color(1,1,1,.87f*fade);
                GUI.DrawTexture(cinematic,portrait,ScaleMode.StretchToFill,true);
                GUI.color=Color.white;
            }
            if(n.Rush+n.Channel+n.Crash>0) Rush(n,w,h,h*.12f);
            bool danger=n.Withdrawal;
            float pulse=.5f+.5f*Cos(Time.time*6.283f);
            Veil(151,57,332,108);
            Label(27,18,97,"D A N I E L",White,14);
            Label(147,18,126,CeilToInt(n.Hp)+" / 1670",White,13);
            Gauge(27,44,246,11,n.Hp/RatNicotine.MaxHp,danger?Coral:Red);
            Stamp(1,19,42,14,14,Gold);
            Stamp(1,267,42,14,14,Gold);
            Gauge(37,58,226,4,n.Composure/14,Brass);
            if(n.Lungs>0) Gauge(41,64,218,3,n.Breath,Mint);
            Label(29,65,242,n.Cough>0?"COUGH":danger?"WITHDRAWAL":n.Rush>0?"NICCY RUSH   "+n.Rush.ToString("0.0"):
                n.Nicotine>0?"LIT   "+n.Nicotine.ToString("0.0")+" s":"COMPOSURE   "+n.Composure.ToString("0.0")+" s",danger?Coral:Gold,12);
            if(!close)
            {
                Veil(w-119,38,244,55);
                Label(w-219,26,200,k.Hits+(k.Hits==1?" HIT":" HITS")+"     /     "+k.Damage+" DMG",White);
            }
            Veil(93,h-43,190,75);
            Label(20,h-69,146,danger?"WITHDRAWAL":"RUSH    "+n.Meter+"%",danger?Color.Lerp(Coral,White,pulse):White,12);
            for(int i=0;i<5;i++)
                Stamp(n.ShortRush || i<n.Meter/20?1:15,39+i*23,h-44,16,16,Gold);
            Veil(x,y+29,678,157);
            for(int i=-1;i<=1;i++) Stamp(7,x+i*112-9,y-7,18,14,Brass);
            bool primed=mark.Count==3 && k.Q==0;
            Slot(0,x-168,y,"Q","CHOMP",k.Q,mark.Count==0?"Ready":mark.Count+" / 3 cheese",false,primed);
            Slot(1,x-56,y,"E","SEWER DIVE",k.Dig>0?0:k.E,k.Dig>0?"Surface":"Ready",false,k.Dig>0);
            Slot(2,x+56,y,"C","SMALL CIG",n.C,"Light",n.Rush>0 || n.Channel>0,danger && n.C==0);
            Slot(3,x+168,y,"R","NICCY RUSH",n.R,"Channel",n.Rush>0,n.Channel>0);
            Veil(x,h-18,828,42);
            Label(x-349,h-30,698,"LMB  Slash    F  Roll    SHIFT  Sprint    X / CTRL  Crouch    SPACE  Jump    RMB  Look    M  Patrol    T  Reset    ESC  Cursor",Muted,11);
            float force=DanielBeat.Compression(k);
            if(force>0)
            {
                var struck=k.Targets[k.ChompTarget];
                var at=camera.WorldToScreenPoint(new Vector3(struck.Position.x,1.45f+struck.Height,struck.Position.y));
                if(at.z>0) BiteFlash(at.x/scale,h-at.y/scale,force,k.ChompStacks);
            }
            var p=camera.WorldToScreenPoint(target);
            if(p.z>0 && n.Channel==0 && !(close && p.x/scale>w*.58f-110 && h-p.y/scale<h*.53f))
            {
                float tx=p.x/scale,ty=h-p.y/scale-54;
                if(k.LastSkill=="Chomp" && k.Feedback>0)
                    tx+=tx+270<w?164:-164;
                Veil(tx,ty+23,289,70);
                Label(tx-103,ty,206,!t.Alive?"RECOVERING":(t.Stun>0?"STUN "+t.Stun.ToString("0.0")+" s":t.Bury>0?"BURIED":t.Air>0?"AIRBORNE":t.Bait>0?"BAITED":"TARGET")+"   "+t.Hp+" / "+targetMaxHp,White);
                Gauge(tx-96,ty+23,192,5,(float)t.Hp/targetMaxHp,Coral);
                for(int j=0;j<3;j++) Stamp(j<mark.Count?1:15,tx-92+j*16,ty+31,12,12,Gold);
                if(mark.Count>0) Label(tx-49,ty+24,150,"CHEESE   "+mark.Left.ToString("0.0")+" s",Gold,11);
                if(k.Feedback>0 && k.LastSkill!="Chomp") Label(tx-135,ty-72+25*k.Feedback,270,(k.Detonated>0?"CHEESE ×"+k.Detonated:k.LastSkill)+"   −"+k.LastDamage,k.Detonated>0?Gold:White,18);
            }
            statuses.Draw(camera,scale);
            Reticle(k,x,h*.5f);
            if(n.Drag>0)
            {
                DrawFlint(x,y-76,n.Drag);
            }
            else
            {
                string text=k.Dig>0?"SPACE   Erupt   →   X   Slam     /     E   Surface":
                    k.Slamming?"SLAM":k.CanSlam?"X  /  CTRL    ·    Ground slam":
                    k.SlamImpact>0?(k.Stunned>0?"STUN   ×"+k.Stunned:"SLAM"):
                    k.Crawling?"CRAWLING":k.Crouching?"CROUCHED":
                    n.Misfire>0?"MISFIRE":n.Exhale>0?(n.Perfect?"PERFECT":"LIT"):n.Crash>0?"RUSH ENDED":"";
                if(text.Length>0) { Veil(x,y-62,440,56); Label(x-188,y-74,376,text,Gold,15); }
            }
            pack.Draw(n,new Rect(20,h-246,146,180),cinematic);
            GUI.matrix=prev;
        }
    }
}
