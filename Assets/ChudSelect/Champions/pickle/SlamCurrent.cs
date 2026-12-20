using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class StoneCut
    {
        // Only the leading edge denotes arrival. Thin aftershocks follow the
        // same path lower to the ground and persist briefly after it.
        void SlamCurrent(Cut c,int age)
        {
            const int travel=PickleCombat.SlamWaveTicks;
            if(age>travel+12)return;
            for(int echo=2;echo>=0;echo--)
            {
                float clock=age-echo*3;
                if(clock<0)continue;
                float progress=Clamp01(clock/travel);
                float release=Clamp01((clock-travel)/7);
                float rise=1-Pow(1-Clamp01((clock+1)/5),3);
                float force=(1-release)*(1-release);
                float span=(float)PickleCombat.HalfWidth(4)*(.67f+.33f*rise);
                if(force<=0)continue;
                float trailing=echo==0?1:echo==1?.49f:.32f;
                float height=(.53f+.51f*rise+.34f*progress)*force*trailing;
                var middle=c.at+c.along*(c.furrow*progress)+Up*.07f;
                const int steps=52;
                int previousSection=0;
                for(int i=0;i<=steps;i++)
                {
                    float x=i*2f/steps-1;
                    float edge=Abs(x);
                    float curve=x*x;
                    float fade=SmoothStep(1,0,InverseLerp(.81f,1,edge))*force;
                    // Two converging lobes with a small break between them.
                    // Advect the cap sideways, keeping the leading toe on time.
                    float a=x+.62f-.17f*progress;
                    float b=x-.37f-.29f*progress;
                    float curl=Exp(-14*a*a)+.66f*Exp(-28*b*b);
                    float ripple=.035f*Sin(11*x+clock*.21f);
                    float spray=Pow(Max(0,Sin(9*x+1.3f*progress)),4);
                    float lip=height*(.47f+.38f*curve+ripple+.51f*curl);
                    var heel=middle+c.across*(span*x)-c.along*(curve*(.48f+.73f*rise));
                    var crown=heel+Up*lip-c.along*(.18f+.37f*curve+.19f*curl)*height;
                    var roll=Up*(.31f+.31f*spray)-c.along*(.68f+.61f*spray);
                    var feather=crown+roll*(height*(.1f+.62f*curl));
                    if(echo>0)
                    {
                        // Alternating gaps split each wake into detached ribbons.
                        float cut=Sin(x*10+echo*3.3f-clock*.16f)+.47f*Sin(x*21+echo);
                        fade*=SmoothStep(0,1,InverseLerp(-.91f,-.14f,cut))*(echo==1?.82f:.65f);
                        crown+=Up*.13f-c.along*(.31f*edge);
                        feather=crown-c.along*(.62f+.32f*edge)+Up*.02f;
                        heel=crown+c.along*.31f-Up*.15f;
                    }
                    else if(i%3==1 && edge<.9f)
                    {
                        float flight=Repeat(clock*.072f+i*.618034f,1);
                        var tip=crown+Up*((.56f+.41f*curl)*4*flight*(1-flight))
                            +(c.across*x-c.along*1.53f)*flight;
                        var wing=(Up*(1-2*flight)-c.along*.81f+c.across*x)*(.21f+.15f*curl);
                        var radius=(c.across+Up)*.037f;
                        var warm=new Color(3.46f,2.51f,.86f,fade*Sin(PI*flight));
                        int start=vertices.Count;
                        Vertex(tip-wing,warm,0,.5f,0);
                        Vertex(tip+radius,warm,.3f,.5f,0);
                        Vertex(tip+wing*.38f,warm,.5f,.5f,0);
                        Vertex(tip-radius,warm,.3f,.5f,0);
                        Face(start,start+1,start+2);
                        Face(start,start+2,start+3);
                    }
                    var green=new Color(.028f,.91f,.46f,fade*.72f);
                    var gold=new Color(3.52f,2.42f,.68f,fade);
                    var jade=new Color(.012f,.19f,.16f,fade*.82f);
                    var mist=new Color(.044f,.75f,.45f,0);
                    var rim=new Color(.42f,2.11f,1.38f,fade);
                    float u=(x+1)*.5f;
                    int n=vertices.Count;
                    Vertex(heel+c.along*.24f,mist,u,.13f,0);
                    Vertex(heel,green,u,.26f,0);
                    Vertex(Vector3.Lerp(heel,crown,.34f),jade,u,.31f,0);
                    Vertex(Vector3.Lerp(heel,crown,.72f),green,u,.49f,0);
                    Vertex(crown-(echo==0?Up*.062f:c.along*.12f+Up*.055f),echo==0?gold:rim,u,.56f,0);
                    Vertex(crown,echo==0?gold:rim,u,.62f,0);
                    Vertex(Vector3.Lerp(crown,feather,.25f)+Up*.044f,green,u,.71f,0);
                    Vertex(feather+Up*.14f,mist,u,.88f,0);
                    int stride=n-previousSection;previousSection=n;if(i==0)continue;
                    for(int k=n;k<n+7;k++)
                    {
                        Face(k-stride,k-stride+1,k);
                        Face(k,k-stride+1,k+1);
                    }
                }
            }
        }
    }
}
