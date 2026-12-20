using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Generate the three UI gestures once, with private random state and stereo room returns.
    public static class ChapelAudio
    {
        const int Rate=44100;
        static AudioClip click,confirm,turn;
        public static AudioClip Click()=>click?click:click=Make(0);
        public static AudioClip Confirm()=>confirm?confirm:confirm=Make(1);
        public static AudioClip Turn()=>turn?turn:turn=Make(2);

        static void String(float[] buffer,float onset,float hz,float gain,float damping)
        {
            int start=RoundToInt(onset*Rate);
            // Soft fingertip at 27 percent of a string. Slight stiffness and a quieter
            // sympathetic string keep the decay moving without a sharp metallic strike.
            for(int partial=1;partial<=8;partial++)
            {
                float frequency=hz*partial*Sqrt(1+.00032f*partial*partial);
                float delta=2*PI*frequency/Rate;
                float fall=Exp(-damping*(1+.32f*partial*partial)/Rate);
                float a=2*fall*Cos(delta),b=fall*fall;
                float previous=0;
                float current=Sin(delta)*gain*Sin(.27f*PI*partial)/Pow(partial,1.55f);
                for(int i=start;i<buffer.Length;i++)
                {
                    buffer[i]+=current*Min(1,(i-start)/197f);
                    float next=a*current-b*previous;
                    previous=current;
                    current=next;
                }
            }
        }

        static AudioClip Make(int gesture)
        {
            bool transition=gesture==2;
            bool accept=gesture==1;
            var random=new System.Random(902+gesture);
            int frames=RoundToInt(Rate*(transition?.62f:accept?1.46f:.72f));
            var body=new float[frames];
            var samples=new float[frames*2];
            if(!transition)
            {
                String(body,.016f,accept?293.66f:440f,.47f,accept?3.4f:6.9f);
                String(body,.022f,accept?294.48f:441.61f,.105f,accept?3.4f:6.9f);
                if(accept)
                {
                    String(body,.069f,440,.31f,3.7f);
                    String(body,.139f,587.33f,.205f,4.2f);
                }
            }
            // Friction noise follows a broad travelling fold during page transitions.
            // Shorter leather swipes lead into the button notes.
            float bass=0,middle=0,top=0,peak=.01f;
            int delay=RoundToInt(.043f*Rate);
            float echoL=0,echoR=0;
            for(int i=0;i<frames;i++)
            {
                float t=i/(float)Rate;
                float u=Min(1,t/(transition?.57f:accept?.235f:.122f));
                float fold=Sin(PI*u);
                float noise=(float)random.NextDouble()*2-1;
                bass+=.014f*(noise-bass);
                middle+=(.044f+.092f*fold)*(noise-middle);
                top+=.41f*(noise-top);
                float cloth=fold*fold*((middle-bass)*.89f+(top-middle)*(.09f+.047f*Sin(t*96)));
                float ripple=.79f+.16f*Sin(35*t)+.05f*Sin(87*t);
                float swipe=cloth*ripple*(transition?.88f:.36f);
                float pan=transition?u*.72f+.14f:.44f;
                float tail=Min(1,(frames-i-1)/3750f);
                if(i>delay+526)
                {
                    echoL+=.15f*(samples[(i-delay)*2+1]-echoL);
                    echoR+=.14f*(samples[(i-delay-526)*2]-echoR);
                }
                float l=samples[2*i]=tail*(body[i]+swipe*(1-pan)+echoL*.21f);
                float r=samples[2*i+1]=tail*(body[i]+swipe*pan+echoR*.23f);
                peak=Max(peak,Max(Abs(l),Abs(r)));
            }
            float level=(transition?.34f:accept?.38f:.25f)/peak;
            for(int i=0;i<samples.Length;i++)samples[i]*=level;
            var clip=AudioClip.Create(transition?"Mantle • cloth":accept?"Harp • open fifth":"Harp • touch",frames,2,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
