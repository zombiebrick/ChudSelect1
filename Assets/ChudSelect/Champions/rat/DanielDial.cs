using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    sealed partial class RatHud
    {
        static Texture2D atlas;
        static readonly Color Shade=new Color(.018f,.019f,.024f,.94f);

        // UVs crop the timing sectors without distorting the arc.
        internal static void Stamp(int id,float x,float y,float w,float h,Color tint,float from=0,float to=1)
        {
            if(to<=from || w<=0 || h<=0) return;
            if(!atlas) atlas=Resources.Load<Texture2D>("DanielHarbour/Insignia");
            if(!atlas) return;
            var prior=GUI.color;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(new Rect(x+w*from,y,w*(to-from),h),
                atlas,new Rect((id%4+from)*.25f,(3-id/4)*.25f,(to-from)*.25f,.25f));
            GUI.color=prior;
        }

        static void Veil(float x,float y,float w,float h)
        {
            Stamp(0,x-w*.5f,y-h*.5f,w,h,Shade);
        }

        static void Gauge(float x,float y,float w,float h,float fill,Color tint)
        {
            Stamp(3,x-2,y-2,w+4,h+4,Ink);
            Stamp(3,x,y,w,h,tint,0,Clamp01(fill));
            Stamp(3,x,y,w,h*.32f,new Color(1,1,.93f,.34f),0,Clamp01(fill));
        }

        void Slot(int id,float x,float y,string key,string title,float timer,string ready,bool locked=false,bool hot=false)
        {
            Color edge=hot?Gold:locked?Muted:Brass;
            if(hot) Stamp(4,x-56,y-56,112,112,Coral);
            Stamp(1,x-36,y-36,72,72,Shade);
            Stamp(2,x-36,y-36,72,72,edge);
            Stamp(8+id,x-21,y-21,42,42,locked||timer>0?new Color(.52f,.46f,.39f,.28f):hot?Gold:White);
            if(timer>0 && !locked) Label(x-27,y-12,54,timer.ToString("0.0"),White,15);
            Stamp(5,x-11,y+15,22,22,Ink);
            Stamp(6,x-11,y+15,22,22,edge);
            Label(x-12,y+14,24,key,White,12);
            Label(x-55,y+34,110,title,White,11);
            Label(x-55,y+48,110,locked?"LOCKED":timer>0?"":ready,locked?Coral:Gold,11);
            if(timer>0 && !locked)
                Gauge(x-32,y+59,64,3,1-timer/(id==0?3.5f:id==1?10:id==2?12:80),Gold);
        }

        void DrawFlint(float x,float y,float remaining)
        {
            const float span=RatNicotine.LightDuration;
            const float gate=.03f+.94f*RatNicotine.IgniteAt/span, tolerance=.94f*RatNicotine.Window/span;
            const float perfect=tolerance*.395f;
            float progress=.03f+.94f*Clamp01(1-remaining/span);
            bool hot=Abs(progress-gate)<=tolerance;
            Veil(x,y,536,98);
            Label(x-186,y-34,372,hot?"C   /   CLICK     ·     NOW":"C   /   CLICK     ·     Light in gold",hot?Mint:White,15);
            float left=x-203, top=y-3;
            Stamp(13,left,top,406,52,Ink);
            Stamp(12,left,top,406,52,Brass);
            Stamp(12,left,top,406,52,White,0,progress);
            Stamp(13,left,top,406,52,Gold,gate-tolerance,gate+tolerance);
            Stamp(13,left,top,406,52,Mint,gate-perfect,gate+perfect);
            float u=2*progress-1,px=left+406*progress,py=top+26*(.43f+.64f*u*u);
            Stamp(4,px-31,py-31,62,62,hot?Mint:Coral);
            Stamp(1,px-8,py-17,16,34,Ink);
            Stamp(1,px-6,py-14,12,28,White);
        }
    }
}
