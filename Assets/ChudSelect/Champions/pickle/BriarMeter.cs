using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect.Champions.Broccosloan
{
    internal static class BriarMeter
    {
        // Inject the same atlas renderer as Daniel without taking a dependency on his kit.
        internal delegate void Stamp(int id,float x,float y,float w,float h,Color tint,float from=0,float to=1);
        static readonly Color Ivory=new Color(.958f,1,.865f),Gold=new Color(.76f,.916f,.52f),
            Brass=new Color(.33f,.70f,.476f),Shade=new Color(.008f,.053f,.036f,.965f),
            Mint=new Color(.67f,1,.81f),Muted=new Color(.70f,.784f,.674f);
        static GUIStyle style;
        static Texture2D icons,veil;
        static void Text(float x,float y,float width,string value,Color color,int size=12)
        {
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,richText=false,padding=new RectOffset()};
            style.fontSize=size;
            style.normal.textColor=Color.black;
            GUI.Label(new Rect(x-width/2+1,y+1,width,24),value,style);
            style.normal.textColor=color;
            GUI.Label(new Rect(x-width/2,y,width,24),value,style);
        }
        internal static string SlamHint(int ticks)
        {
            return "Slam   "+PickleCombat.Reach(4,ticks).ToString("0.0")+" m   /   "+
                (ticks>=PickleCombat.ChargeTicks?"Max reach":"Release to strike");
        }
        internal static void WardenClock(float x,float y,int ticks)
        {
            if(ticks<=0)return;
            var saved=GUI.color;
            bool urgent=ticks<=180;
            float beat=Exp(-((60-ticks%60)%60)*.14f);
            Color tone=urgent?Color.Lerp(new Color(1,.55f,.18f),Ivory,beat):Mint;
            void Line(float left,float top,float width,float height,Color ink)
            {
                GUI.color=ink;
                GUI.DrawTexture(new Rect(left,top,width,height),Texture2D.whiteTexture);
            }
            Line(x-111,y,222,29,Shade);
            for(int i=0;i<PickleCombat.LifeTicks/60;i++)
            {
                float fill=Clamp01(ticks/60f-i);
                float u=x-107+i*12;
                Line(u,y+21,10,4,new Color(.21f,.26f,.22f));
                if(fill>0)Line(u,y+21,fill*10,4,tone);
            }
            GUI.color=Color.white;
            Laurel(x-107,y+3,31,true);Laurel(x+76,y+3,31,false);
            Text(x,y-2,160,(urgent?"Returning in  ":"Heartwood   ")+CeilToInt(ticks/60f)+" s",tone,urgent?15:13);
            GUI.color=saved;
        }
        static void Pulse(float w,float h,float t)
        {
            if(!veil)veil=Resources.Load<Texture2D>("CombatArt/Canopy");
            float age=t*Rootstock.MaxWait;
            float phase=BriarEffects.HeartPhase(age);
            float beat=Exp(-180*Pow(phase-.045f,2))+.63f*Exp(-230*Pow(phase-.32f,2));
            GUI.color=new Color(.123f,.42f,.285f,(.14f+.24f*t+.32f*beat)*Clamp01(t*13));
            GUI.DrawTexture(new Rect(0,0,w,h),veil);
            GUI.color=Color.white;
        }
        static Texture2D sprig;
        static void Laurel(float x,float y,float width,bool mirror)
        {
            if(!sprig)
            {
                sprig=new Texture2D(192,96,TextureFormat.RGBA32,true)
                    {hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color[192*96];
                Color stem=new Color(.78f,.71f,.35f),vein=new Color(.82f,.92f,.48f);
                for(int j=0;j<96;j++)for(int i=0;i<192;i++)
                {
                    var p=new Vector2(i,j);
                    float u=i/191f;
                    float arc=18+42*u*u;
                    Color ink=Abs(j-arc)<1.8f?stem:Color.clear;
                    for(int k=0;k<7;k++)
                    {
                        float t=.07f+.102f*k;
                        var anchor=new Vector2(191*t,18+42*t*t);
                        var d=new Vector2(36+4*(k%3),k%2==0?47:-14+10*t);
                        float along=Vector2.Dot(p-anchor,d)/d.sqrMagnitude;
                        if(along<=0||along>=1)continue;
                        float rib=Sin(along*PI);
                        float cross=((p.x-anchor.x)*d.y-(p.y-anchor.y)*d.x)/d.magnitude-3.2f*rib;
                        float span=(k%2==0?12:8)*Pow(rib,.81f);
                        if(Abs(cross)>span)continue;
                        ink=Color.Lerp(new Color(.047f,.267f,.167f),new Color(.52f,.787f,.288f),
                            .19f+.53f*along+(cross>0?.2f:0));
                        if(Abs(cross)<1.2f || span-Abs(cross)<.87f)ink=vein;
                    }
                    pixels[j*192+i]=ink;
                }
                sprig.SetPixels(pixels);sprig.Apply(true,true);
            }
            var old=GUI.color;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,width*.5f),sprig,
                mirror?new Rect(1,0,-1,1):new Rect(0,0,1,1));
            GUI.color=old;
        }
        static readonly Texture2D[] crests=new Texture2D[5];
        internal static Texture2D Crest(int i)
        {
            if(crests[i])return crests[i];
            var tex=new Texture2D(128,128,TextureFormat.RGBA32,true){hideFlags=HideFlags.HideAndDontSave};
            for(int v=0;v<128;v++)for(int u=0;u<128;u++)
            {
                float x=Abs(u-63.5f)/60,y=(v-63.5f)/60;
                bool mark;
                if(i==0)
                {
                    float a=y-.15f;
                    float r=Sqrt(x*x+a*a);
                    mark=(Abs(r-.78f)<.041f && a>-.31f) || (x<.205f && Abs(y-.22f)+x*1.4f<.44f);
                    float leaf=y+.54f-x*.95f;
                    mark|=x<.68f && Abs(leaf)<.16f*Sin(PI*x/.68f) && leaf>-.1f;
                    mark|=x<.85f && Abs(y+.8f-.54f*x)<.13f*Sin(PI*x/.85f);
                    mark|=x<.058f && y>-.78f && y<-.12f;
                }
                else if(i==2)
                {
                    // Two roots striking a cracked shelf.
                    mark=x>.07f && x<.56f && y>.02f && y<.86f-.52f*x;
                    mark|=x<.81f && Abs(y+.36f-.24f*x)<.07f;
                    mark|=Abs(x-.67f)+Abs(y-.15f)<.095f;
                    mark|=y<-.31f && y>-.92f && Abs(x-.09f+.37f*(y+.4f))<.072f;
                }
                else if(i==3)
                {
                    // Angular boulder and a wake of debris.
                    float a=(u-63.5f)/60,b=a-.22f,h=y-.21f;
                    mark=Abs(b)<.47f && Abs(h)<.46f && Abs(b)+Abs(h)<.68f &&
                        (Abs(h+.35f*b-.11f)>.044f || b<-.18f) && (Abs(b-.24f*h)>.044f || h>.12f);
                    mark|=a<-.16f && a>-.82f && Abs(y-a-.37f)<.067f;
                    mark|=a<.15f && a>-.44f && Abs(y-a+.42f)<.068f;
                    mark|=Abs(a+.59f)+Abs(y+.58f)<.129f;
                }
                else if(i==4)
                {
                    mark=Abs(y-.85f+x)<.12f && x<.56f;
                    mark|=x<.106f && y>-.34f && y<.78f;
                    mark|=x<.65f && Abs(y+.29f+x*.71f)<.12f;
                    mark|=Abs(x-.31f)+Abs(y+.09f)<.114f;
                    mark|=Abs(y+.78f)<.06f && x<.32f;
                }
                else
                {
                    mark=Abs(y+.02f)<.46f && x<.13f+.13f*Abs(y);
                    mark|=y<-.32f && y>-.86f && x<-.95f*y-.08f && Abs(y+.39f+x*.62f)<.15f;
                    mark|=x<.86f && Abs(y-.09f-x*.77f)<.12f && y<.78f;
                    mark|=x<.47f && Abs(y-.28f-x*1.32f)<.105f;
                    mark|=x<.13f && y>.25f && y<.91f;
                    mark|=Abs(x-.61f)+Abs(y-.05f)<.14f;
                }
                tex.SetPixel(u,v,mark?Color.white:Color.clear);
            }
            tex.Apply(true,true);
            return crests[i]=tex;
        }
        // Leave a gap at six o'clock for the Q keycap. Each mark is one host tick.
        internal static void EruptionTimer(float x,float y,float radius,int ticks,bool ready)
        {
            if(ticks<=0 || Event.current.type!=EventType.Repaint)return;
            var matrix=GUI.matrix;
            var color=GUI.color;
            var local=matrix*Matrix4x4.Translate(new Vector3(x,y,0));
            Color lit=ready?new Color(1,.86f,.26f):Muted;
            var mark=new Rect(-radius*.053f,-radius,radius*.106f,radius*.17f);
            for(int i=0;i<PickleCombat.EmbeddedTicks;i++)
            {
                // Rotate in icon space before the HUD scale and translation.
                float angle=150-(i+.5f)*300/PickleCombat.EmbeddedTicks;
                GUI.matrix=local*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle));
                GUI.color=i>=ticks?Shade:i==ticks-1?Color.white:lit;
                GUI.DrawTexture(mark,Texture2D.whiteTexture);
            }
            GUI.matrix=matrix;
            GUI.color=color;
        }
        static void Slot(Stamp stamp,int i,float x,float y,string title,float timer,string status,bool hot,bool warden=false)
        {
            bool locked=status=="LOCKED";
            Color edge=hot?Gold:locked?Muted:Brass;
            if(hot)stamp(4,x-56,y-56,112,112,Mint);
            stamp(1,x-36,y-36,72,72,Shade);
            stamp(2,x-36,y-36,72,72,edge);
            GUI.color=locked?new Color(.62f,.59f,.56f,.77f):timer>0?new Color(.52f,.46f,.39f,.28f):hot?Gold:Ivory;
            if(warden || i>=2)GUI.DrawTexture(new Rect(x-20,y-21,40,40),Crest(warden?i+2:i-2));
            else if(icons)GUI.DrawTextureWithTexCoords(new Rect(x-21,y-21,42,42),icons,new Rect(i*.25f,0,.25f,1));
            GUI.color=Color.white;
            if(timer>0)Text(x,y-12,54,(Ceil(timer*10)/10).ToString("0.0"),Ivory,15);
            stamp(5,x-11,y+15,22,22,Shade);
            stamp(6,x-11,y+15,22,22,edge);
            Text(x,y+14,24,"QECR"[i].ToString(),Ivory);
            Text(x,y+34,110,title,locked?Muted:Ivory,11);
            float duration=warden?(i==0?5:i==1?6:5.5f):(i==0?8:i==1?7:i==2?PickleCombat.GroveCooldown:80);
            if(timer>0)stamp(3,x-32,y+59,64,3,Gold,0,Clamp01(1-timer/duration));
            else Text(x,y+48,110,status,locked?Muted:Gold,11);
        }
        internal static void RootMeter(float x,float y,int stacks,int ticks,Stamp stamp)
        {
            if(stacks==0 && ticks==0)return;
            stamp(0,x-66,y-2,132,28,Shade);
            if(ticks>0)
            {
                Text(x,y-2,132,"ROOTED",Mint,13);
                stamp(3,x-53,y+19,106*Clamp01(ticks/60f),3,Gold);
                return;
            }
            for(int i=0;i<5;i++)
            {
                float u=x-48+i*24;
                stamp(7,u-10,y+2,20,18,i<stacks?Gold:new Color(.19f,.32f,.27f));
                if(i<stacks)stamp(7,u-4,y+7,8,8,Ivory);
            }
        }
        internal static void Draw(PickleCombat k,float hp,float maxHp,float q,float e,int stage,int window,int vaultWindow,string stats,Stamp stamp,bool aiming=false)
        {
            var saved=GUI.matrix;
            var color=GUI.color;
            GUI.color=Color.white;
            float scale=Min(Screen.width/990f,Screen.height/550f,Max(1,Screen.height/840f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale,x=w*.5f,y=h-105;
            if(!icons)icons=Resources.Load<Texture2D>("BriarDials");
            // Keep the camera cut clear while the host protects the transformation.
            if(k.Ritual>0)
            {
                float t=PickleCombat.RitualTicks-k.Ritual;
                float bars=h*.056f*SmoothStep(0,1,t/23)*SmoothStep(0,1,k.Ritual/23f);
                GUI.color=Color.black;
                GUI.DrawTexture(new Rect(0,0,w,bars),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,h-bars,w,bars),Texture2D.whiteTexture);
                GUI.matrix=saved;GUI.color=color;
                return;
            }
            bool waiting=k.Waiting && hp>0;
            if(!k.Transformed && (vaultWindow>0 || k.CatchReady) && hp>0)
            {
                float y0=h*.28f;
                stamp(0,x-120,y0-13,240,54,Shade);
                Text(x,y0-5,216,k.CatchQueued?"SLAM READY":"LMB    ROOT SLAM",Mint,15);
                stamp(3,x-79,y0+21,158,5,Gold,0,k.CatchReady?1:vaultWindow/(float)Rootstock.VaultTicks);
            }
            float left=Clamp01(1-k.WaitTicks/(float)Rootstock.MaxWait);
            if(waiting)
            {
                Pulse(w,h,1-left);
                float prompt=Max(68,h*.133f);
                stamp(0,x-150,prompt-14,300,54,Shade);
                Text(x,prompt-5,260,"E   PULL NOW     /     AUTO   "+(Ceil(left*Rootstock.MaxWait/6)/10).ToString("0.0")+" s",Gold,14);
                stamp(3,x-96,prompt+21,192,4,Mint,0,left);
            }
            stamp(0,-15,3,332,108,Shade);
            Text(92,18,154,"SLOAN",Ivory,15);
            Text(210,18,126,CeilToInt(hp)+" / "+CeilToInt(maxHp),Ivory,13);
            stamp(3,25,42,250,15,Shade);
            float health=Clamp01(hp/Max(1,maxHp));
            if(k.Meditating)
            {
                float pulse=.5f+.5f*Cos(k.Grove*PI/15);
                float potential=Min(1,health+.06f*k.Grove/60f);
                stamp(3,27,44,246,11,new Color(.64f,1,.49f,.48f+.32f*pulse),0,potential);
                stamp(3,23,40,254,2,Mint,0,1);
                stamp(3,23,56,254,2,Mint,0,1);
            }
            stamp(3,27,44,246,11,new Color(.106f,.655f,.36f),0,health);
            stamp(3,27,44,246,3,new Color(1,1,.93f,.34f),0,health);
            stamp(1,19,42,14,14,Gold);
            stamp(1,267,42,14,14,Gold);
            Laurel(7,33,35,true);Laurel(258,33,35,false);
            bool chain=k.Embedded && q<=0;
            float remaining=Clamp01(1-(k.BladeAge-PickleCombat.Contact(4))/(float)PickleCombat.EmbeddedTicks);
            stamp(3,37,58,226,4,chain?Mint:Brass,0,chain?remaining:1);
            Text(150,65,242,k.Meditating?(health>=1?"FULL HEALTH   /   GUARDED":"+   HEALING   "+RoundToInt(maxHp*.06f)+" HP/s"):k.Ritual>0?"THE HEART TAKES ROOT":k.Return>0?"REGROWING":k.Life>0?"WARDEN   "+(k.Life/60f).ToString("0.0")+" s":k.AirCatch?"SKY CATCH":k.Vaulting?"ROOT SLAM":chain?"Q   /   EMPOWERED ERUPTION":k.Charging?SlamHint(k.ChargeAge):
                k.QFrame>=94?"SLAM":waiting?"VINEHOOK":k.Sprinting?"SPRINT":"THE BRIARBOUND",Gold);
            stamp(0,w-241,10,244,55,Shade);
            Text(w-119,26,200,stats,Ivory,13);
            WardenClock(x,y-85,k.Life);
            stamp(0,x-339,y-49,678,157,Shade);
            Laurel(x-268,y-18,68,true);Laurel(x+200,y-18,68,false);
            for(int i=-1;i<=1;i++)stamp(7,x+i*112-9,y-7,18,14,Brass);
            if(k.Transformed)
            {
                Slot(stamp,0,x-168,y,"EARTHFALL",k.Protected?0:k.HeavyCd/60f,k.Protected?"LOCKED":"Ready",k.Heavy>0,true);
                Slot(stamp,1,x-56,y,"STONECAST",k.Protected?0:k.HurlCd/60f,k.Protected?"LOCKED":"Ready",k.Hurl>0,true);
                Slot(stamp,2,x+56,y,"BOUGH LEAP",k.Protected?0:k.LeapCd/60f,k.Protected?"LOCKED":"Ready",k.Leap>0,true);
                stamp(3,x-235,y-57,470*Clamp01(k.Life/1080f),4,Mint);
            }
            else
            {
            Slot(stamp,0,x-168,y,"UPHEAVAL",q,chain?"Erupt now":"Ready",chain);
            if(k.Embedded)EruptionTimer(x-168,y,38,PickleCombat.EmbeddedTicks+PickleCombat.Contact(4)-k.BladeAge,chain);
            Slot(stamp,1,x-56,y,waiting?"PULL":"VINEHOOK",waiting?0:e,waiting?"Recast":"Ready",waiting);
            Slot(stamp,2,x+56,y,"STILLGROVE",k.Meditating?0:(float)k.Cd[2],
                k.Meditating?"Channel":"Ready",k.Meditating);
            }
            if(k.Meditating)
            {
                float reserve=k.Grove/180f;
                stamp(0,x-185,y-123,370,68,Shade);
                Text(x,y-111,360,"STILLGROVE   /   50% DAMAGE REDUCTION   /   "+(k.Grove/60f).ToString("0.0")+" s",Mint,12);
                stamp(3,x-146,y-82,292,5,Shade);
                stamp(3,x-146,y-82,292,5,Gold,0,reserve);
                
            }
            Slot(stamp,3,x+168,y,"HEARTWOOD",(float)k.Cd[3],k.Life>0?"Recast":k.Protected?"Locked":"Ready",k.Transformed);
            stamp(0,x-414,h-39,828,42,Shade);
            Text(x,h-30,698,k.Transformed?"LMB   Timber Smash      Q   Earthfall      E   Stonecast      C   Bough Leap      R   Return      SHIFT   Stride":"Tap LMB to chain   •   Hold from idle or on hit 3 to charge   •   SHIFT Sprint   SPACE Jump   C Meditate   F6 Sounds   ESC Menu",Muted,11);
            if(hp>0 && !aiming && !k.Meditating && !k.Protected)Reticle(x,h*.4f,k,1);
            GUI.matrix=saved;
            GUI.color=color;
        }
        static Texture2D petal;
        public static void Reticle(float x,float y,PickleCombat state,float scale)
        {
            if(!petal)
            {
                petal=new Texture2D(48,48,TextureFormat.RGBA32,false)
                    {hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
                for(int j=0;j<48;j++)
                for(int i=0;i<48;i++)
                {
                    float u=Mathf.Abs(i-23.5f),v=Mathf.Abs(j-23.5f);
                    float a=Mathf.Max(u,v),b=Mathf.Min(u,v);
                    float ridge=Mathf.Min(u+v-3,Mathf.Abs(a-14)+b*2.5f-7);
                    petal.SetPixel(i,j,Color.Lerp(new Color(.025f,.045f,.03f,Mathf.Clamp01(3-ridge)),
                        Color.white,Mathf.Clamp01(.5f-ridge)));
                }
                petal.Apply(false,true);
            }
            var old=GUI.color;
            float close=state.Wind>0?1-Mathf.Clamp01((float)state.Wind*4):0;
            GUI.color=Color.Lerp(new Color(.97f,1,.88f),new Color(1,.76f,.34f),close);
            float r=(17-4*close)*scale;
            GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),petal);
            GUI.color=old;
        }
    }
}
