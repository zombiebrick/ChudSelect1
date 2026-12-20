using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Presentation only. Follow the final local or replicated pose after movement.
    [DefaultExecutionOrder(550)]
    public sealed class BriarSpring : MonoBehaviour
    {
        static byte[] mask,paving,parish;
        bool inParish;
        // World-space projection of ParishStone's moss and humus, excluding the ford.
        // Bake the texture once offline with Authoring/Champions/pickle/parish_grass.py.
        static bool ParishGrass(Vector3 p)
        {
            int x=FloorToInt((p.x+44)*8),z=FloorToInt((p.z+121)*8);
            if(x<0 || x>=704 || z<0 || z>=1936 || parish==null)return false;
            int bit=x+704*z;
            return (parish[bit>>3] & (1<<(bit&7)))!=0;
        }
        // Fallow court's baked slate coverage, sampled at the actual contact.
        public float Stone(Vector3 p)
        {
            if(inParish)return ParishGrass(p)?0:1;
            float x=(p.x*flip+22)*256/44-.5f,z=(p.z+22)*256/44-.5f;
            if(paving==null || x<0 || x>=255 || z<0 || z>=255)return 0;
            int i=(int)x+256*(int)z;
            float u=x-(int)x,v=z-(int)z;
            return Lerp(Lerp(paving[i],paving[i+1],u),Lerp(paving[i+256],paving[i+257],u),v)/255f;
        }
        ParticleSystem leaves,lights,sparks,canopy,furrow;
        public int DragMarks=>furrow?furrow.particleCount:0;
        public int BranchLeaves=>canopy?canopy.particleCount:0;
        Material material,leafPaint,dustPaint;
        ParticleSystem dust;
        readonly List<Mesh> meshes=new List<Mesh>();
        Vector3 last;
        PickleController actor;
        Vector3 previousRoot;
        float distance,flip=1;
        int beat;
        bool planted;
        public bool Grass(Vector3 pos)
        {
            if(inParish)return ParishGrass(pos);
            int x=FloorToInt((pos.x*flip+22)*(256f/44)), z=FloorToInt((pos.z+22)*(256f/44));
            if(x<0||x>=256||z<0||z>=256||mask==null)return false;
            int i=x+256*z;
            return (mask[i>>3]&(1<<(i&7)))!=0;
        }
        void Start()
        {
            actor=GetComponent<PickleController>();
            var pavingBed=GameObject.Find("Paving");
            if(pavingBed && pavingBed.TryGetComponent<MeshRenderer>(out var lane) && lane.sharedMaterial &&
                lane.sharedMaterial.shader.name=="ChudSelect/Aram/Parish")
            {
                if(parish==null)parish=Resources.Load<TextAsset>("BriarParish")?.bytes;
                inParish=parish!=null && parish.Length==170368;
            }
            if(mask==null)mask=Resources.Load<TextAsset>("BriarGrass")?.bytes;
            if(paving==null)paving=Resources.Load<TextAsset>("BriarPaving")?.bytes;
            if(paving!=null && paving.Length!=65536)paving=null;
            var lamp=GameObject.Find("FirstLight");
            if(lamp && lamp.transform.position.x<0)flip=-1;
            var shader=Resources.Load<Shader>("BriarSpring");
            if(!shader||mask==null||mask.Length!=8192){enabled=false;return;}
            material=new Material(shader);
            material.SetVector("_Lamp",lamp?lamp.transform.position:new Vector3(500,100,500));
            var sedgeShader=Resources.Load<Shader>("DanielHarbour/Sedge");
            if(sedgeShader && sedgeShader.isSupported)
            {
                meadow=new Material(sedgeShader);
                meadow.SetVector("_Lamp",lamp?lamp.transform.position:new Vector3(500,100,500));
                turf=new Mesh{name="Fallow shockwave"};
                turf.MarkDynamic();
                meshes.Add(turf);
                BuildBeds();
            }
            leafPaint=CombatArt.Paint(Motif.Leaf);
            leaves=Make("Leaf litter",1,72,1.09f);
            canopy=Make("Branch shedding",1,24,1.25f);
            var air=canopy.velocityOverLifetime;
            air.enabled=true;
            air.space=ParticleSystemSimulationSpace.World;
            air.x=new ParticleSystem.MinMaxCurve(1.45f,AnimationCurve.EaseInOut(0,-1,.36f,1));
            air.z=new ParticleSystem.MinMaxCurve(1.1f,AnimationCurve.EaseInOut(.14f,1,.63f,-1));
            air.y=new ParticleSystem.MinMaxCurve(.66f,AnimationCurve.EaseInOut(.1f,-1,.67f,1));
            lights=Make("Fireflies",2,4,1.65f);
            sparks=Make("Edge sparks",3,18,.29f);
            furrow=Make("Split earth",4,52,1.32f);
        }
        internal ParticleSystem WardLeaves()
        {
            if(!material)return null;
            var ps=Make("Stillgrove • leaf current",1,112,1.65f);
            var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.gravityModifier=0;
            var orbit=ps.velocityOverLifetime;orbit.enabled=true;
            orbit.space=ParticleSystemSimulationSpace.Local;
            orbit.orbitalX=0;orbit.orbitalY=3.25f;
            orbit.orbitalZ=0;orbit.radial=-.17f;
            return ps;
        }
        ParticleSystem Make(string label,int type,int limit,float lifetime)
        {
            var node=new GameObject(label);
            node.transform.SetParent(transform,false);
            var ps=node.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false;main.maxParticles=limit;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=lifetime;main.startSpeed=0;main.scalingMode=ParticleSystemScalingMode.Shape;
            main.gravityModifier=type==1?.39f:type==3?1.6f:0;
            var emission=ps.emission;emission.enabled=false;
            var shape=ps.shape;shape.enabled=false;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.16f,1),new Keyframe(.54f,.9f),new Keyframe(1,0)));
            if(type==1){var spin=ps.rotationOverLifetime;spin.enabled=true;spin.separateAxes=true;spin.x=4;spin.z=6;}
            var r=ps.GetComponent<ParticleSystemRenderer>();
            if(type==1)
            {
                r.renderMode=ParticleSystemRenderMode.Billboard;
                r.sharedMaterial=leafPaint;
                main.startSizeMultiplier=1.2f;
            }
            else {r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=Shape(type);r.sharedMaterial=material;}
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            ps.Play();
            return ps;
        }
        Mesh Shape(int type)
        {
            var p=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            void Blade(Vector3 basePt,Vector3 tip,Vector3 side,float tone)
            {
                int n=p.Count;
                var mid=Vector3.Lerp(basePt,tip,.48f);
                p.Add(basePt);p.Add(mid+side);p.Add(tip);p.Add(mid-side);p.Add(mid+Vector3.up*side.magnitude*.48f);
                for(int j=0;j<4;j++)
                {
                    uv.Add(new Vector2(tone+(j==1?.24f:0),j==0?0:j==2?1:.55f));
                    ix.Add(n+j);ix.Add(n+(j+1)%4);ix.Add(n+4);
                }
                uv.Add(new Vector2(tone,.83f));
            }
            if(type==6)
            {
                p.AddRange(new[]{new Vector3(-.57f,0,.22f),new Vector3(.31f,0,.46f),new Vector3(.41f,0,-.29f),
                    new Vector3(-.37f,0,-.26f),new Vector3(-.11f,.54f,.08f)});
                for(int j=0;j<5;j++)uv.Add(new Vector2(-4,j==4?1:.1f));
                ix.AddRange(new[]{0,1,2,2,3,0,0,4,1,1,4,2,2,4,3,3,4,0});
            }
            if(type==5)
            {
                // Asymmetric split with a honey-coloured inner face and dark bark.
                p.AddRange(new[]{new Vector3(-.16f,-.42f,.1f),new Vector3(.14f,-.31f,.14f),
                    new Vector3(.09f,.44f,.02f),new Vector3(-.08f,.57f,.08f),
                    new Vector3(-.04f,-.39f,-.17f),new Vector3(0,.26f,-.1f)});
                for(int j=0;j<6;j++)uv.Add(new Vector2(j<4?.45f:0,j<4?.92f:.06f));
                ix.AddRange(new[]{0,1,2,0,2,3,0,3,4,3,5,4,1,4,5,1,5,2,2,5,3,0,4,1});
            }
            if(type==4)
            {
                // The ochre seam is exposed earth, not a team indicator.
                Blade(Vector3.back*.41f,Vector3.forward*.42f,Vector3.right*.146f,-2);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 lip=Vector3.right*(sign*.106f);
                    Blade(lip-Vector3.forward*.24f,lip*1.48f+Vector3.forward*.25f+Vector3.up*(.064f+sign*.032f),Vector3.right*.084f,-1);
                }
                Blade(Vector3.back*.35f+Vector3.up*.08f,Vector3.forward*.35f+Vector3.up*.07f,Vector3.right*.029f,-3);
            }
            for(int i=0;i<(type>=4?0:type==1?1:3);i++)
            {
                float a=i*2.39996f;
                var d=new Vector3(Cos(a),0,Sin(a));
                var side=Vector3.Cross(d,Vector3.up);
                if(type==1)
                {
                    Blade(d*-.5f,d*.5f+Vector3.up*.23f,side*.195f,0);
                    foreach(float sign in new[]{-1f,1f})
                        Blade(d*-.37f,d*.16f+side*(sign*.32f)+Vector3.up*.11f,side*.136f,.05f);
                }
                else if(type==3)Blade(Vector3.down*.13f,Vector3.up*.13f,side*.035f,1);
                else Blade(Vector3.down*.5f,Vector3.up*.5f,side*.47f,1);
            }
            var mesh=new Mesh{name="Briar "+type};
            mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);
            meshes.Add(mesh);return mesh;
        }
        void OnEnable(){planted=false;distance=0;}
        int leafIndex;
        float flutterTimer;
        Vector3 previousEdge;
        public int LooseLeaves=>leaves?leaves.particleCount:0;
        void Scatter(Vector3 p,Vector3 velocity,float size,bool branch=false)
        {
            float seed=++leafIndex*2.39996f;
            var scatter=new Vector3(Sin(seed),.76f+.46f*Cos(3*seed),Cos(seed));
            var tint=leafIndex%5==0?new Color32(203,116,45,255):
                leafIndex%2==0?new Color32(183,152,65,255):new Color32(99,123,54,255);
            (branch?canopy:leaves).Emit(new ParticleSystem.EmitParams {
                position=p+.07f*scatter,velocity=velocity+scatter*1.17f,
                rotation3D=new Vector3(seed*35,seed*20,seed*17),
                startColor=tint,startSize=size*(1+.22f*Sin(seed))},1);
        }
        float shedDistance;
        void Shed(Vector3 root,Vector3 edge,Vector3 travel)
        {
            var sweep=edge-previousEdge;
            previousEdge=edge;
            if(!leaves || Time.deltaTime<=0 || travel.sqrMagnitude>4)return;
            float speed=Min(16,travel.magnitude/Time.deltaTime);
            bool attack=actor.State.Action==ActionId.Blade || actor.State.QFrame>=0 || actor.State.EFrame>=0;
            flutterTimer-=Time.deltaTime;
            if(speed>1 || attack)flutterTimer=Min(flutterTimer,.085f);
            if(flutterTimer<=0)
            {
                int count=speed>11?2:1;
                for(int j=0;j<count;j++)
                {
                    if(!actor.TryBranchTip((leafIndex%997)*11,out var tip))break;
                    var side=Vector3.Dot(tip-root,transform.right)>0?1:-1;
                    Scatter(tip,transform.right*side*1.26f+Vector3.up*.54f+
                        travel.normalized*(speed*.22f),speed>1?.285f:.19f,true);
                }
                flutterTimer=speed>1?Max(.09f,.9f/speed):attack?.18f:1.65f;
            }
            if(!attack || sweep.sqrMagnitude>9){shedDistance=0;return;}
            float pace=sweep.magnitude/Time.deltaTime;
            if(pace<9)return;
            shedDistance+=sweep.magnitude;
            int n=Min(3,FloorToInt(shedDistance/.89f));
            shedDistance-=n*.89f;
            for(int j=0;j<n;j++)
            {
                var point=Vector3.Lerp(root+Vector3.up,edge-sweep*(j/(float)n),.66f+.28f*Abs(Sin(leafIndex*7)));
                Scatter(point,sweep.normalized*Min(3,pace*.073f),.30f);
            }
        }
        void LateUpdate()
        {
            if(!actor || actor.Growth!=this)return;
            MeadowTick();
            Vector3 root=transform.position;
            float move=(root-previousRoot).sqrMagnitude;
            Shed(root,actor.BladeTip,root-previousRoot);
            previousRoot=root;
            var p=actor.BladeTip;
            if(!actor.Dragging || move<.000001f || move>4 || p.y<-.14f || p.y>.115f || transform.lossyScale.x<.85f)
            {planted=false;distance=0;return;}
            p.y=.077f;
            if(!planted || (last-p).sqrMagnitude>6.25f)
            {
                planted=true;last=p;distance=0;return;
            }
            float length=Vector3.Distance(last,p);
            if(length>.002f && Stone(p)>.53f && beat%2==0)
            {
                var direction=(last-p)/length;
                sparks.Emit(new ParticleSystem.EmitParams{position=p,velocity=direction*2.25f+Vector3.up*(1.05f+.32f*Sin(beat)),startSize=.74f,rotation3D=Quaternion.FromToRotation(Vector3.up,direction+Vector3.up*.34f).eulerAngles},1);
            }
            const float gap=.32f;
            while(distance+length>=gap && length>.0001f)
            {
                float step=gap-distance;
                last=Vector3.MoveTowards(last,p,step);
                var axis=(p-last).normalized;
                if(axis.sqrMagnitude<.1f)axis=transform.forward;
                float slate=Stone(last);
                Chips(last,-axis,.62f,slate>.48f?3:5);
                if(beat%2==0)Puff(last,1,.36f);
                furrow.Emit(new ParticleSystem.EmitParams{position=last,rotation3D=Quaternion.LookRotation(axis).eulerAngles+Vector3.up*(13*Sin(2.4f*beat)),
                    startSize=(1.04f+.17f*Sin(beat*4.33f))*(1-.53f*slate),startColor=Color.Lerp(new Color32(139,100,43,255),new Color32(138,139,148,255),slate)},1);
                Sprout(last);
                length-=step;
                distance=0;
            }
            distance+=Max(0,length);
            last=p;
        }
        // Copy a small selection from the actual ReedBeds mesh once per court.
        // These are blade offsets and pigments, not a material applied over billboards.
        const int Trail=176, BurstCount=46, Outline=Trail+BurstCount, Tufts=Outline+160, Vertices=35;
        const int Samples=32, Points=Tufts*Vertices+((Tufts+3)/4)*25;
        static Mesh sampledCourt;
        static readonly Vector2[] samples=new Vector2[Samples*Vertices], depth=new Vector2[Samples*Vertices];
        static readonly Color[] pigment=new Color[Samples*Vertices];
        readonly Vector3[] roots=new Vector3[Points];
        readonly Vector2[] offsets=new Vector2[Points],grown=new Vector2[Points];
        readonly float[] born=new float[Tufts];
        readonly int[] first=new int[Tufts+1];
        public int GrowingTufts { get; private set; }
        Mesh turf;
        Material meadow;
        int lastSlot,outlineSlot;
        bool dirty,sprouting;

        static bool SampleCourt()
        {
            var bed=GameObject.Find("Salt sedge");
            var filter=bed?bed.GetComponent<MeshFilter>():null;
            var source=filter?filter.sharedMesh:null;
            if(!source || !source.isReadable || source.vertexCount<Vertices)return false;
            if(source==sampledCourt)return true;
            var uv=source.uv;
            var uv2=source.uv2;
            var colors=source.colors;
            if(uv.Length!=source.vertexCount || uv2.Length!=uv.Length || colors.Length!=uv.Length)return false;
            int count=0;
            for(int i=0;i+Vertices<=uv.Length && count<Samples;i+=Vertices)
            {
                float height=0;
                for(int j=4;j<Vertices;j+=5)height=Max(height,uv[i+j].y);
                if(height<.19f || height>.54f)continue;
                for(int j=0;j<Vertices;j++)
                {
                    int v=count*Vertices+j;
                    samples[v]=uv[i+j];
                    depth[v]=new Vector2(-100,uv2[i+j].y);
                    pigment[v]=colors[i+j];
                }
                count++;
            }
            if(count!=Samples)return false;
            sampledCourt=source;
            return true;
        }

        void BuildBeds()
        {
            if(!SampleCourt())return;
            var gust=new Vector2[Points];
            var paint=new Color[Points];
            var triangles=new int[Points/5*9];
            int n=0;
            for(int slot=0;slot<Tufts;slot++)
            {
                first[slot]=n;
                born[slot]=float.NegativeInfinity;
                int source=(slot*13%Samples)*Vertices, tip=n+4;
                for(int j=0;j<Vertices;j++,n++)
                {
                    grown[n]=samples[source+j];gust[n]=depth[source+j];paint[n]=pigment[source+j];
                    if(grown[n].y>grown[tip].y)tip=n;
                }
                // A few rust and straw coloured flowers grow directly on a sampled tip.
                // Sharing the stem's wind seed keeps each petal attached as it bends.
                if(slot%4!=0)continue;
                for(int k=-2;k<=2;k++)
                {
                    float bloom=slot<Trail?.121f:.071f;
                    var d=new Vector2(Sin(k*.68f),Cos(k*.68f))*bloom;
                    var wing=new Vector2(-d.y,d.x)*.38f;
                    var basePt=grown[tip]-new Vector2(0,.007f);
                    var mid=basePt+d*.58f;
                    grown[n]=basePt-wing*.24f;grown[n+1]=basePt+wing*.24f;
                    grown[n+2]=mid-wing;grown[n+3]=mid+wing;grown[n+4]=basePt+d;
                    for(int v=0;v<5;v++)
                    {
                        gust[n+v]=gust[tip];
                        paint[n+v]=Color.Lerp(new Color(.49f,.20f,.045f),new Color(1f,.84f,.53f),v*.25f).linear;
                    }
                    n+=5;
                }
            }
            first[Tufts]=n;
            for(int v=0,t=0;v<n;v+=5)
            {
                triangles[t++]=v;triangles[t++]=v+2;triangles[t++]=v+1;
                triangles[t++]=v+1;triangles[t++]=v+2;triangles[t++]=v+3;
                triangles[t++]=v+2;triangles[t++]=v+4;triangles[t++]=v+3;
            }
            turf.vertices=roots;turf.colors=paint;turf.uv2=gust;turf.uv=offsets;turf.triangles=triangles;
        }

        internal void Sow(Vector3 seed,float delay)
        {
            if(Grass(seed))Plant(Outline+outlineSlot++%(Tufts-Outline),seed,delay);
        }

        void Plant(int slot,Vector3 point,float delay)
        {
            if(!meadow || first[Tufts]==0)return;
            point.y=.005f;
            for(int i=first[slot];i<first[slot+1];i++)roots[i]=point;
            born[slot]=Time.time+delay;
            sprouting=dirty=true;
        }

        void MeadowTick()
        {
            if(!sprouting || !meadow)return;
            GrowingTufts=0;
            for(int i=0;i<Tufts;i++)
            {
                if(float.IsNegativeInfinity(born[i]))continue;
                float age=Time.time-born[i];
                float fadeAt=i>=Outline?8f:i<Trail?3.45f:1.19f;
                float decay=i<Trail?1.05f:.64f;
                float size=SmoothStep(0,1,age/.19f)*(1-SmoothStep(0,1,(age-fadeAt)/decay));
                for(int j=first[i];j<first[i+1];j++)offsets[j]=grown[j]*size;
                if(age>=fadeAt+decay)born[i]=float.NegativeInfinity;
                else GrowingTufts++;
            }
            if(dirty)
            {
                turf.vertices=roots;
                turf.RecalculateBounds();
                var bounds=turf.bounds;
                bounds.Expand(3f); // Include blade height and shader wind around the actual world roots.
                turf.bounds=bounds;
                dirty=false;
            }
            turf.uv=offsets;
            if(GrowingTufts==0){sprouting=false;return;}
            meadow.SetVector("_Walker",transform.position);
            Graphics.DrawMesh(turf,Matrix4x4.identity,meadow,gameObject.layer,null,0,null,ShadowCastingMode.Off);
        }

        void GrowSedge(Vector3 point,bool vault)
        {
            for(int i=0;i<BurstCount;i++)
            {
                float a=i*2.39996f;
                float radius=Lerp(.67f,Rootstock.SlamRadius-.19f,Sqrt((i+.5f)/BurstCount));
                Plant(Trail+i,point+new Vector3(Cos(a),0,Sin(a))*radius,radius*(vault?.05f:.065f));
            }
        }
        ParticleSystem gravel;
        int grit;
        public void Chips(Vector3 point,Vector3 drift,float strength,int count)
        {
            if(!material)return;
            if(!gravel)
            {
                gravel=Make("Slate and soil",6,110,.6f);
                var main=gravel.main;main.gravityModifier=1.35f;
                var tumble=gravel.rotationOverLifetime;
                tumble.enabled=true;tumble.separateAxes=true;tumble.x=8;tumble.z=13;
            }
            float hard=Stone(point);
            Color tint=Color.Lerp(new Color(.30f,.16f,.061f),new Color(.51f,.5f,.52f),hard);
            for(int i=0;i<count;i++)
            {
                float a=++grit*2.39996f;
                var radial=new Vector3(Cos(a),0,Sin(a));
                float up=strength*(2.7f+1.26f*Cos(a*7));
                var c=tint*(.74f+.36f*Sin(a*5));c.a=1;
                gravel.Emit(new ParticleSystem.EmitParams{
                    position=point+radial*.052f,velocity=strength*(radial*1.93f+drift*1.5f)+Vector3.up*up,
                    startLifetime=.15f*up+.023f,startColor=c,startSize=strength*(.18f+.086f*Sin(a*4)),
                    rotation3D=new Vector3(51*a,45*a,13*a)},1);
            }
        }
        public void Footfall(Vector3 at,bool running)
        {
            if(!leaves)return;
            float force=running?1.13f:.79f;
            Chips(at,-transform.forward,force,8);
            Puff(at,3,force*.72f);
            for(int j=0;j<5;j++)Scatter(at,-transform.forward*force+Vector3.up*.81f,.22f);
        }
        public void Wake(Vector3 p,Vector3 velocity,float size)
        {
            if(leaves)Scatter(p,velocity,size);
        }
        void Puff(Vector3 point,int count,float size=1)
        {
            if(!dust)
            {
                dust=Make("Windblown loam",0,32,.74f);
                var rend=dust.GetComponent<ParticleSystemRenderer>();
                rend.renderMode=ParticleSystemRenderMode.Billboard;
                dustPaint=new Material(Resources.Load<Shader>("GroveMotes"));
                dustPaint.SetTexture("_BaseMap",Resources.Load<Texture2D>("GroveFog6"));
                dustPaint.SetFloat("_Fog",1);
                rend.sharedMaterial=dustPaint;
                var sheet=dust.textureSheetAnimation;
                sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;
                sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.999f));
            }
            for(int i=0;i<count;i++)
            {
                var d=new Vector3(Cos(2.4f*i),0,Sin(2.4f*i));
                dust.Emit(new ParticleSystem.EmitParams{position=point+d*.31f+Vector3.up*.17f,
                    velocity=d*(1.83f+.82f*Sin(i*7))+Vector3.up*.62f,rotation=i*81,
                    startSize=size*(1.36f+.41f*Sin(i*11)),startColor=Color.Lerp(new Color32(191,149,96,145),new Color32(174,168,162,126),Stone(point))},1);
            }
        }
        // Particle systems share the training-ground leaf, grit and eight-by-eight
        // dust atlas. A palm strike throws a low sheet away from the wrist.
        public void Uproot(Vector3 point,Vector3 direction,bool palm)
        {
            if(!leaves)return;
            Puff(point,palm?10:7,palm?1.3f:.87f);
            Chips(point,direction*1.3f,palm?1.25f:1.63f,palm?22:16);
            Splinter(point,palm?1.18f:1.44f,14);
            for(int i=0;i<14;i++)
            {
                float a=i*2.39996f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                Wake(point+ray*.27f+Vector3.up*.1f,ray*(palm?3.5f:1.8f)+direction+
                    Vector3.up*((palm?1.7f:3.6f)+Sin(i*4)),.21f+.11f*Sin(a*4));
            }
        }

        public void GroundBurst(Vector3 point,bool vault)
        {
            if(!leaves)return;
            GrowSedge(point,vault);
            Puff(point,vault?13:9);
            for(int i=0;i<(vault?20:14);i++)
            {
                float a=i*2.39996f;
                Vector3 d=new Vector3(Sin(a),0,Cos(a));
                float radius=.58f+2.15f*Repeat(i*.386f,1);
                furrow.Emit(new ParticleSystem.EmitParams{position=point+d*radius,rotation3D=Quaternion.LookRotation(d).eulerAngles,
                    startSize=.91f+.27f*Cos(i*7),startColor=new Color32(155,79,21,255)},1);
                leaves.Emit(new ParticleSystem.EmitParams{position=point+d*.53f,
                    velocity=Vector3.up*((vault?3.1f:2.1f)+.86f*Cos(a))+d*(1.7f+.96f*Sin(7*a)),
                    startSize=.17f+.065f*Sin(i*2),startColor=i%3==0?new Color32(235,137,38,255):new Color32(170,154,52,255)},1);
                if(i%4==0)
                    lights.Emit(new ParticleSystem.EmitParams {
                        position=point+d*radius,velocity=d*.52f+Vector3.up*1.96f,
                        startSize=.103f,startLifetime=1.02f},1);
            }
        }
        ParticleSystem chips;
        public void Splinter(Vector3 point,float force,int count)
        {
            if(!material)return;
            if(!chips)
            {
                chips=Make("Heartwood splinters",5,112,.72f);
                var main=chips.main;main.gravityModifier=2.2f;
                var spin=chips.rotationOverLifetime;
                spin.enabled=true;spin.separateAxes=true;spin.x=11;spin.z=-7;
            }
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f+beat;
                var ray=new Vector3(Cos(a),0,Sin(a));
                float speed=force*(3.8f+1.8f*Sin(23*i));
                float lift=force*(4.3f+2.6f*Cos(9*i));
                chips.Emit(new ParticleSystem.EmitParams{
                    position=point+ray*.18f,velocity=ray*speed+Vector3.up*lift,
                    startLifetime=lift*.094f+.035f,startSize=force*(.23f+.13f*Cos(i*13)),
                    rotation3D=new Vector3(i*63,i*37,i*11),
                    startColor=i%3==0?new Color32(121,74,43,255):new Color32(219,163,95,255)},1);
            }
        }
        public void Burst(Vector3 point,int count)
        {
            if(!leaves)return;
            if(point.y<.5f)Puff(point,5);
            for(int i=0;i<count;i++)
            {
                var d=new Vector3(Cos(i*2.4f),0,Sin(i*2.4f));
                leaves.Emit(new ParticleSystem.EmitParams{position=point+d*.21f,velocity=d*(1.6f+i*.32f)+Vector3.up*(1.2f+.42f*(i%4)),startSize=.23f,startColor=new Color32(177,136,54,255)},1);
            }
        }
        void Sprout(Vector3 p)
        {
            beat++;
            bool grass=Grass(p);
            if(!grass && beat%4!=0)return;
            float a=beat*2.4f;
            var offset=new Vector3(Cos(a),0,Sin(a));
            var seed=new ParticleSystem.EmitParams{position=p+offset*.21f,rotation3D=Vector3.up*(beat%9*40)};
            if(grass && beat%2==0)Plant(lastSlot++%Trail,p+offset*.12f,0);
            if(beat%3==0 && Grass(seed.position))Plant(lastSlot++%Trail,seed.position,0);
            seed.velocity=offset*.58f+Vector3.up*1.63f;seed.startSize=.18f;
            seed.startColor=new Color32(168,139,60,255);
            leaves.Emit(seed,1);
            if(beat%3!=0)return;
            seed.position=p+Vector3.up*.19f;seed.startSize=.054f;
            seed.velocity=Vector3.up*.42f-offset*.22f;
            lights.Emit(seed,1);
        }
        void OnDestroy()
        {
            foreach(var mesh in meshes)Destroy(mesh);
            if(meadow)Destroy(meadow);
            if(material)Destroy(material);
            if(leafPaint)Destroy(leafPaint);
            if(dustPaint)Destroy(dustPaint);
        }
    }
}
