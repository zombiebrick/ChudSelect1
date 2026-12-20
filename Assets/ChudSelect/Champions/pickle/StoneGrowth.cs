using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class StoneCut
    {
        void Gather()
        {
            var tip=owner.BladeTip;
            var root=owner.SwordGrip;
            var side=owner.transform.right;
            var rear=-owner.transform.forward;
            float force=Clamp01(charging/(float)PickleCombat.ChargeTicks);
            for(int i=0;i<32;i++)
            {
                float t=Repeat(i*.618f+charging*(.04f+.006f*(i%4)),1);
                float angle=i*2.4f+2*t;
                var radial=side*Cos(angle)+Up*Sin(angle);
                var dest=Vector3.Lerp(root,tip,.55f+.45f*Repeat(i*.71f,1));
                var path=radial*(.83f+force)+rear*(.66f+.8f*force);
                var head=dest+path*(1-t);
                var w=(side*Sin(angle)-Up*Cos(angle))*(.018f+.025f*force);
                int n=vertices.Count;
                Vertex(head-w,new Color(4,2,.36f,Sin(PI*t)),.5f,0,5);
                Vertex(head+w,new Color(4,2,.36f,Sin(PI*t)),.5f,1,5);
                Vertex(head+path*.36f,new Color(2,.38f,.05f,0),0,.5f,5);
                Face(n,n+1,n+2);
            }
        }

        // A short flash at contact gives way to a thin moving lip and an
        // amber skirt. Upheaval fronts overlap at the four-tick beat.
        void Crest(Cut c,float t)
        {
            bool wave=c.style>=5;
            float phase=t/.32f;
            float fade=1-phase;
            float radius=(c.style==4?3.6f:2.1f)*(1-fade*fade);
            float strength=c.empowered?1.45f:1;
            for(int i=0;i<=40;i++)
            {
                float u=i*.05f-1;
                float a=u*(c.style>=3?PI:1.49f);
                var outwards=wave?c.along:c.along*Cos(a)+c.across*Sin(a);
                var p=wave?c.at+c.across*(u*(c.style==6?1.49f:2.1f))+
                    c.along*(Min(t*30,2)-1.06f*u*u):c.at+outwards*radius;
                float edge=wave || c.style<3?Clamp01((1-Abs(u))*5):1;
                float flash=Clamp01(1-t*8);
                float alpha=edge*fade;
                float lift=(.14f+flash*(wave?1.6f:.53f)+.17f*Sin(PI*phase))*strength;
                float ridge=.65f+.23f*Sin(17*u+c.style)+.12f*Sin(42*u);
                var lip=p+Up*(lift*edge*(wave?ridge:1));
                int n=vertices.Count;
                Vertex(p-outwards*(.9f*strength),new Color(1,.21f,.02f,0),u,0,5);
                Vertex(lip-outwards*.13f,new Color(2.6f,.56f,.05f,.7f*alpha),u,.4f,5);
                Vertex(lip,new Color(3.1f,1.68f,.47f,alpha*(wave?.72f:1)),u,.5f,5);
                Vertex(p+outwards*.14f,new Color(1,.67f,.24f,0),u,1,5);
                if(i==0)continue;
                for(int j=n;j<n+3;j++){Face(j-4,j,j+1);Face(j-4,j+1,j-3);}
            }
        }

        void Shock(Cut c,float t,bool scrape=false)
        {
            noise=c.seed^0x171d372bu;
            bool slam=c.style==3 || c.style==4;
            float fan=slam?PI:c.style==6?1.85f:.83f;
            int count=scrape?3:c.style==4?46:c.style==6?21:10;
            for(int i=0;i<count;i++)
            {
                float a=(R()*2-1)*fan;
                var radial=c.along*Cos(a)+c.across*Sin(a);
                var side=Vector3.Cross(Up,radial);
                var start=c.at+c.along*(R()-.5f);
                var speed=radial*(4+R()*8)+Up*(1+R()*(c.style==6?11:5));
                float fade=Clamp01(1-t/(.13f+.28f*R()));
                float height=t*(speed.y-12*t);
                if(height<0 || fade<=0)continue;
                var p=start+t*speed-Up*(12*t*t);
                var tail=p-(speed-Up*(24*t))*(.044f*fade);
                var w=(side+Up)*(.024f*fade);
                var hot=new Color(3.7f,2.31f,.86f,fade);
                int n=vertices.Count;
                Vertex(tail,new Color(2,.32f,.03f,0),0,0,5);
                Vertex(p+w,hot,.5f,1,5);
                Vertex(p-w,hot,.5f,0,5);
                Face(n,n+1,n+2);
            }

            if(scrape)return;

            // A low expanding wake breaks into separate banks of dust.
            float phase=Clamp01(t/.42f);
            float radius=(c.style==4?4.6f:c.style==6?2.6f:1.8f)*(1-Pow(1-phase,3));
            for(int i=0;i<34;i++)
            {
                float a=fan*(i/17f-1);
                var outward=c.along*Cos(a)+c.across*Sin(a);
                var side=Vector3.Cross(Up,outward);
                var p=c.at+outward*radius*(.94f+.1f*R());
                float w=radius*fan*.046f;
                float alpha=(.26f+.47f*R())*(1-phase);
                var low=new Color(.64f,.49f,.31f,alpha);
                var high=new Color(.78f,.68f,.55f,0);
                var lift=Up*(.14f+R()*.54f)*Sin(phase*PI)-outward*.37f;
                int n=vertices.Count;
                Vertex(p-side*w,low,0,0,5);
                Vertex(p+side*w,low,1,0,5);
                Vertex(p-side*w+lift,high,0,1,5);
                Vertex(p+side*w+lift,high,1,1,5);
                Face(n,n+1,n+2);Face(n+2,n+1,n+3);
            }
        }
    }
}
