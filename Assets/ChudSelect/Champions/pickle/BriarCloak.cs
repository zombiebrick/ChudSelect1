using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Each band is a damped hinge. The shoulder yoke follows the animated torso,
    // then the lower bands inherit its momentum with progressively softer springs.
    sealed class BriarCloak
    {
        const int W=21, H=16, Cloth=W*H, Leaves=7;
        readonly Transform root;
        public readonly Mesh Mesh;
        readonly Vector3[] vertices=new Vector3[Cloth+Leaves*6];
        readonly Vector2[] bend=new Vector2[H], velocity=new Vector2[H];
        readonly int[] stitch={4*W+4,6*W+17,9*W+3,11*W+14,13*W+6,3*W+12,12*W+18};
        float clock,turnRate,run,fall,gust;
        Vector3 previous;
        bool initialized;

        public BriarCloak(Transform owner,Material fabric)
        {
            root=owner;
            var go=new GameObject("Briar mantle");
            go.transform.SetParent(root,false);
            go.AddComponent<MeshRenderer>().sharedMaterial=fabric;
            Mesh=new Mesh {name="Briar mantle"};
            Mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=Mesh;
            var uv=new Vector2[vertices.Length];
            var indices=new int[6*(W-1)*(H-1)+Leaves*18];
            int p=0;
            void Tri(int a,int b,int c){indices[p++]=a;indices[p++]=b;indices[p++]=c;}
            for(int j=0;j<H;j++)for(int i=0;i<W;i++)
            {
                int k=j*W+i;
                uv[k]=new Vector2(i/(W-1f),j/(H-1f));
                if(i==0||j==0)continue;
                Tri(k-W-1,k-W,k);Tri(k-W-1,k,k-1);
            }
            for(int i=0;i<Leaves;i++)
            {
                int k=Cloth+i*6;
                uv[k]=new Vector2(3,0);uv[k+1]=new Vector2(2,.42f);
                uv[k+2]=new Vector2(3,.40f);uv[k+3]=new Vector2(4,.42f);
                uv[k+4]=new Vector2(3,.76f);uv[k+5]=new Vector2(3,1);
                Tri(k,k+1,k+2);Tri(k,k+2,k+3);Tri(k+1,k+4,k+2);
                Tri(k+2,k+4,k+3);Tri(k+1,k+5,k+4);Tri(k+4,k+5,k+3);
            }
            Mesh.vertices=vertices; Mesh.uv=uv; Mesh.triangles=indices;
        }

        public void Pose(Transform chest, Transform sword, float carry, float turn, Vector2 travel, bool play,float human)
        {
            float dt=play?1f/60:Clamp(Time.unscaledDeltaTime,.001f,.05f);
            clock+=dt;
            float vertical=initialized?(root.position.y-previous.y)/dt:0;
            previous=root.position;
            var move=root.InverseTransformDirection(new Vector3(travel.x,0,travel.y));
            run=Lerp(run,Clamp01(travel.magnitude*60/14.52f),1-Exp(-12*dt));
            turnRate=Lerp(turnRate,Clamp(turn/10,-1,1),1-Exp(-16*dt));
            fall=Lerp(fall,Clamp(-vertical/9,-1,1),1-Exp(-15*dt));
            float descent=Max(0,fall);
            float flow=Clamp01(run+.8f*descent);
            // Integrate wind speed so a sprint transition never jumps wave phase.
            gust+=dt*(3.8f+4*run+2.1f*descent);
            // The torso can pitch through vertical during a catch. Track the
            // shoulder line so the entire fabric doesn't flip at that point.
            var across=root.InverseTransformDirection(chest.right);
            across.y=0;
            if(across.sqrMagnitude<.01f)across=Vector3.right;
            across.Normalize();
            var yoke=root.InverseTransformPoint(chest.TransformPoint(0,.117f,-.137f));
            var center=yoke;
            var hilt=root.InverseTransformPoint(sword.position);
            var blade=root.InverseTransformDirection(sword.forward);
            float free=1-SmoothStep(0,1,carry);
            float wind=Sin(clock*2.7f)+.43f*Sin(clock*4.1f);
            float trail=Clamp(.17f+1.09f*run+.66f*fall+.52f*descent+.065f*wind,.06f,1.84f);
            float cross=Clamp(-move.x*1.9f+turnRate*.52f+.14f*wind,-.67f,.67f);
            float rowYaw=Atan2(-across.z,across.x);
            for(int j=0;j<H;j++)
            {
                float t=j/(H-1f);
                float wave=Sin(gust-t*5.4f);
                var target=new Vector2(trail+(.23f+.19f*flow)*t*wave,
                    cross+(.12f+.10f*flow)*t*Sin(clock*3.4f-t*4));
                if(j>0)target=Vector2.Lerp(target,bend[j-1],.55f);
                if(!initialized)bend[j]=target;
                float frequency=Lerp(35,12,t);
                // Implicit damping keeps the lobby stable even at low frame rates.
                velocity[j]=(velocity[j]+(target-bend[j])*(dt*frequency*frequency))/
                    (1+dt*frequency*(1.36f+dt*frequency));
                bend[j]+=velocity[j]*dt;
                float angle=Clamp(bend[j].x,.04f,1.59f+.44f*flow);
                var sideways=Quaternion.AngleAxis(rowYaw*Rad2Deg-12.6f*Sin(rowYaw)*t,Vector3.up)*Vector3.right;
                var behind=Vector3.Cross(Vector3.up,sideways);
                if(j>0)
                {
                    float a=Lerp(1.16f,angle,SmoothStep(0,1,(j-1)/3f));
                    // Let the hem fan out along the deck as the knees drop.
                    a=Lerp(a,PI*.5f,1-SmoothStep(0,1,InverseLerp(.16f,.48f,center.y)));
                    var direction=behind*Sin(a)-Vector3.up*Cos(a)+sideways*bend[j].y;
                    center+=direction.normalized*.092f;
                }
                float width=.307f+.235f*Pow(t,.77f)+t*.048f*wave;
                for(int i=0;i<W;i++)
                {
                    int k=j*W+i;
                    float x=i*.1f-1;
                    float ridge=Sin(PI*5*x+.47f*Sin(t*6+clock*3)*t+.45f*t);
                    float scallop=.035f*Cos(PI*4*x)+.072f*x*x;
                    float flutter=Sin(x*5+t*7-gust-clock);
                    float fold=(.031f+.025f*t)*ridge+.106f*t*t*flutter;
                    float hem=t*t*t*(scallop+(.066f+.04f*flow)*flutter+.024f*Sin(21*x));
                    var v=center+sideways*(width*x)+behind*(fold-.038f*x*x)+Vector3.up*hem;
                    if(j>1)
                    {
                        // Keep the central panels behind the cuirass. The blade
                        // lies across their outside when the sling takes the load.
                        float limit=.32f-.065f*x*x;
                        float depth=Vector3.Dot(v,behind);
                        float rest=Clamp(depth,limit,.442f+.02f*ridge);
                        float minDepth=Lerp(depth,Max(depth,limit),SmoothStep(0,1,(j-1)/4f));
                        float clearance=SmoothStep(0,1,(j-1)/5f);
                        v+=behind*((Lerp(rest,minDepth,free)-depth)*clearance);
                        v.z=Lerp(v.z,Max(v.z,-.47f-.02f*ridge),(1-free)*clearance);
                        if(free>.01f && run>.01f)
                        {
                            float along=Clamp(Vector3.Dot(v-hilt,blade),0,2.83f);
                            var d=v-hilt-blade*along;
                            float overlap=Clamp01(1-d.magnitude/.43f)*free*t;
                            v+=(-Vector3.right*.35f+Vector3.up*.27f)*overlap;
                        }
                    }
                    v.y=Max(.09f+.024f*ridge,v.y);
                    // Torso and blade separation are soft targets. Never stretch
                    // the seams to satisfy them during a deep lunge or teleport.
                    if(j>0)
                    {
                        var pin=vertices[k-W];
                        v=pin+Vector3.ClampMagnitude(v-pin,.108f);
                    }
                    vertices[k]=v;
                }
                // Relax isolated crosswise creases, keeping both upper pins fixed.
                if(j>0)
                {
                    for(int i=1;i<W;i++)
                    {
                        int k=j*W+i;
                        var span=vertices[k]-vertices[k-1];
                        float limit=.074f+.037f*t;
                        if(span.sqrMagnitude<=limit*limit)continue;
                        var excess=.5f*(span-span.normalized*limit);
                        var left=vertices[k-W-1];
                        var rightPin=vertices[k-W];
                        vertices[k-1]=left+Vector3.ClampMagnitude(vertices[k-1]+excess-left,.108f);
                        vertices[k]=rightPin+Vector3.ClampMagnitude(vertices[k]-excess-rightPin,.108f);
                    }
                }
            }
            initialized=true;
            for(int i=0;i<Leaves;i++)
            {
                int k=Cloth+i*6,h=stitch[i];
                var right=(vertices[h+1]-vertices[h-1]).normalized;
                var down=(vertices[h+W]-vertices[h-W]).normalized;
                var front=Vector3.Cross(right,down).normalized;
                var a=vertices[h]+front*.014f;
                var stem=(down+right*(.43f*Cos(i*3.4f))+front*(.36f+.19f*Sin(clock*5+i)))*(.089f+.026f*Sin(i*8));
                vertices[k]=a;
                vertices[k+1]=a+stem*.42f-right*.032f;
                vertices[k+2]=a+stem*.4f+front*.014f;
                vertices[k+3]=a+stem*.42f+right*.032f;
                vertices[k+4]=a+stem*.76f+front*.009f;
                vertices[k+5]=a+stem;
            }
            if(human<1)for(int i=0;i<vertices.Length;i++)vertices[i]=Vector3.Lerp(yoke,vertices[i],human);
            Mesh.vertices=vertices;
            Mesh.RecalculateBounds();
            Mesh.RecalculateNormals();
        }
    }
}
