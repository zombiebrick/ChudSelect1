using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class StoneCut
    {
        // A wave of split fronds growing out of the actual fracture fronts.
        // Curves are sampled into the existing impact mesh. All times are
        // local to an accepted hit, so neither pause nor camera yaw drags them.
        void UpheavalCrown(Cut c,float seconds)
        {
            bool wave=c.style==6;
            float beat=wave?c.front/5f:c.front*.5f;
            float span=wave?.38f+.13f*beat:.33f;
            float age=seconds/span;
            if(age>=1)return;
            float head=1-Pow(1-Clamp01(seconds*6.5f),3);
            float tail=SmoothStep(0,1,InverseLerp(.18f,1,age));
            float hot=Pow(1-age,2);
            for(int side=-1;side<=1;side+=2)
            {
                // Alternating tall and short strokes keep the central aim line clear.
                float strong=(c.front%2==0?side:-side)>0?1:.74f;
                float height=strong*(wave?2.91f+1.58f*beat:2.32f+.74f*beat);
                float spread=wave?2.17f+.32f*beat:1.35f;
                Vector3 outward=c.across*side;
                Vector3 basePoint=c.at+Up*.06f+outward*(wave?.41f:.12f);
                float width=(wave?.54f:.36f)*(1-age*.8f);
                const int steps=18;
                for(int j=0;j<=steps;j++)
                {
                    float u=j/(float)steps;
                    float s=Lerp(tail,head,u);
                    float arc=Sin(PI*s);
                    float x=spread*(s+.27f*arc);
                    float y=height*s*(1.38f-.38f*s);
                    float z=(wave?1.46f:.85f)*s*s+.26f*arc;
                    var center=basePoint+outward*x+Up*y+c.along*z;
                    float taper=Max(0,Sin(PI*u));
                    // Fold the two lobes in opposite directions. The crest stays
                    // ahead of the turn while the inner edge trails the front.
                    float cut=j%5==2?.57f:1;
                    float twist=Sin(4.1f*s+side*.6f+beat+age*1.81f);
                    var blade=(outward*(1-.45f*s)-Up*(1-s)*.64f-c.along*(.54f+.67f*twist))*(width*taper);
                    var fold=(c.along+outward*.33f)*(width*taper*(.54f+.25f*twist));
                    var tint=new Color(hot,age,0,(1-age)*.97f);
                    float wing=wave?12:11;
                    int n=vertices.Count;
                    Vertex(center-blade*1.57f*cut-fold*.4f,tint,s,0,wing);
                    Vertex(center-blade*cut,tint,s,.22f,wing);
                    Vertex(center-blade*.56f*cut+fold*.11f,tint,s,.42f,wing);
                    Vertex(center-blade*.23f+fold*.6f,tint,s,.58f,wing);
                    Vertex(center+fold,tint,s,.68f,wing);
                    Vertex(center+blade*.28f+fold*.8f,tint,s,.8f,wing);
                    Vertex(center+blade*.73f,tint,s,1,wing);

                    if(j==0)continue;
                    for(int k=n;k<n+6;k++)
                    {
                        Face(k-7,k-6,k);
                        Face(k,k-6,k+1);
                    }
                }

                // Detached pinions ride ahead of the rim and turn edge-on.
                for(int i=0;i<4;i++)
                {
                    float q=(i+1)*.2f;
                    float lift=1-Pow(1-age,3);
                    var p=basePoint+outward*(spread*(q+.19f)*lift+.58f*age)
                        +Up*(height*(1.38f-q*.71f)*lift-age*age*.88f)
                        +c.along*(lift*(q+.49f)+.31f*Sin(4*i+c.front));
                    var stem=(Up*(1.34f-q)+outward*(q+age*.53f)+c.along*.42f)
                        *((.085f+hot*.41f)*(wave?1:.69f));
                    var cross=(outward*Cos(i+age*7)+c.along*Sin(i+age*7))*.065f;
                    var sun=new Color(3.84f,2.53f,.74f,1-age);
                    var leaf=new Color(.12f,1.82f,.59f,1-age);
                    int n=vertices.Count;
                    Vertex(p-stem,leaf,0,.5f,0);
                    Vertex(p+cross,leaf,.2f,.5f,0);
                    Vertex(p+stem,sun,.6f,.5f,0);
                    Vertex(p-cross,sun,.2f,.5f,0);
                    Face(n,n+1,n+2);Face(n,n+2,n+3);
                }
            }
        }
    }
}