using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    sealed partial class RatHud
    {
        RatCombat observed;
        int observedHits, biteDamage, biteStacks;
        float biteUntil;

        static void TickMark(float x,float y,float angle,float radius,float length,float width,Color tint)
        {
            var saved=GUI.matrix;
            // Work in HUD units even when the arena scales the GUI matrix.
            var pivot=new Vector3(x,y,0);
            GUI.matrix=saved*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.AngleAxis(angle,Vector3.forward))*Matrix4x4.Translate(-pivot);
            Stamp(1,x+radius-3,y-width*.5f-2,length+6,width+4,Shade);
            Stamp(1,x+radius,y-width*.5f,length,width,tint);
            GUI.matrix=saved;
        }

        static void BiteFlash(float x,float y,float force,int count)
        {
            if(force<=0) return;
            float w=(154+10*count)*(1+.23f*(1-force));
            Stamp(14,x-.52f*w,y-.27f*w,1.04f*w,.54f*w,new Color(.06f,.019f,.01f,.84f*force));
            Stamp(14,x-w*.5f,y-.245f*w,w,.49f*w,new Color(.69f,1,.12f,.93f*force));
            Stamp(14,x-w*.38f,y-.19f*w,w*.76f,.38f*w,new Color(1,.95f,.71f,.91f*force));
        }

        internal void Reticle(RatCombat k,float x,float y,bool arena=false)
        {
            if(observed!=k)
            {
                observed=k;
                observedHits=0;
                biteUntil=0;
            }
            // Cache the confirmed result so the next auto cannot erase it.
            if(k.BitePending>0 || k.Miss>0) biteUntil=0;
            if(observedHits!=k.Hits)
            {
                observedHits=k.Hits;
                if(k.LastSkill=="Chomp" && k.Feedback>0)
                {
                    biteDamage=k.LastDamage;
                    biteStacks=k.ChompStacks;
                    biteUntil=Time.time+.66f;
                }
            }
            if(k.N.Channel>0 || k.N.Drag>0 || k.Plunge>0 || k.AirDive) return;
            bool dig=k.Dig>0, pending=k.BitePending>0;
            int stacks=0;
            bool inRange=false;
            for(int j=0;!arena && j<k.Targets.Length;j++)
                if(k.CanChomp(j))
                {
                    inRange=true;
                    stacks=Max(stacks,k.Cheese[j].Count);
                }
            bool ready=inRange && k.Q<=0 && !dig;
            Color edge=dig?Gold:pending?Coral:ready?(stacks==3?Gold:Mint):White;
            float recoil=Clamp01(k.AutoDelay/k.Period);
            float radius=pending?9+12f*k.BitePending/RatCombat.BiteTicks:11+recoil*4;
            // Opaque dark keyline plus a bright core stays visible on fog and foliage.
            Stamp(4,x-37,y-37,74,74,new Color(.016f,.012f,.009f,.68f));
            Stamp(5,x-7,y-7,14,14,Shade);
            Stamp(1,x-6,y-6,12,12,White);
            Stamp(1,x-3,y-3,6,6,ready?edge:Gold);
            for(int side=0;side<=180;side+=180)
            {
                TickMark(x,y,side,radius,16,6,White);
                if(k.Feedback<=.245f || dig)
                {
                    TickMark(x,y,side+29,radius+5,9,3.8f,edge);
                    TickMark(x,y,side-29,radius+5,9,3.8f,edge);
                }
            }
            if(dig)
            {
                float left=Clamp01(k.Dig/(k.Hyper?.2f:2));
                Veil(x,y+32,138,53);
                Gauge(x-44,y+17,88,4,left,Gold);
                Label(x-58,y+22,116,k.Hyper?"RUSH":(Ceil(k.Dig*10)/10).ToString("0.0")+" s",White,13);
                return;
            }
            if(ready || pending && !arena)
                for(int i=-1;i<=1;i++)
                {
                    float px=x+i*10, py=y-25+Abs(i)*2;
                    Stamp(1,px-6,py-6,12,12,Shade);
                    Stamp(i+1<stacks?1:15,px-4.5f,py-4.5f,9,9,Gold);
                }
            if(k.AutoDelay>0) Gauge(x-19,y+18,38,4,1-recoil,Gold);
            float remaining=biteUntil-Time.time;
            bool chomp=remaining>0;
            float impact=Max(DanielBeat.Compression(k),Clamp01((k.Feedback-.245f)/.215f));
            if(impact>0)
            {
                bool bite=k.LastSkill=="Chomp";
                for(int i=0;i<4;i++)
                    TickMark(x,y,45+90*i,9+(1-impact)*9,(bite?22:15)*Sqrt(impact),
                        bite?7:5,bite?Gold:White);
                Stamp(4,x-19,y-19,38,38,new Color(1,.59f,.19f,.47f*impact));
            }
            if(chomp || k.Miss>0)
            {
                float alpha=Clamp01((chomp?remaining:k.Miss)*7);
                float cy=y+(chomp?54:43)+(chomp?6*Clamp01((remaining-.54f)/.12f):0);
                var old=GUI.color;
                GUI.color=new Color(1,1,1,alpha);
                Stamp(0,x-131,cy-25,262,50,new Color(.02f,.015f,.01f,.89f*alpha));
                string title=chomp?"CHOMP   "+(biteStacks>0?"×"+biteStacks+"    ":"")+(arena?"":"−"+biteDamage):"CHOMP   ·   MISS";
                Label(x-114,cy-12,228,title,chomp?(biteStacks==3?Gold:White):Coral,chomp?17:14);
                GUI.color=old;
            }
        }
    }
}
