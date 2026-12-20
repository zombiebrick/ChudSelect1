using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Positions are actor-local. The cutscene can be sampled directly at any host tick.
    internal sealed partial class RitualGrowth
    {
        readonly Transform root;
        readonly Mesh mesh;
        readonly MeshRenderer shell;
        const int Rings=27, Sides=10, Roots=74, Chips=148;
        readonly Material bark,sap,loam;
        readonly ParticleSystem spray,dust;
        readonly ParticleSystem.Particle[] drops=new ParticleSystem.Particle[72];
        readonly Vector3[] points=new Vector3[Roots*Rings*Sides+Chips*4];
        readonly Vector3[] normals=new Vector3[Roots*Rings*Sides+Chips*4];
        readonly Vector2[] radialBasis=new Vector2[Roots*Rings*Sides];
        readonly float[] ridges=new float[Roots*Sides];
        readonly Vector3[] path=new Vector3[Rings];
        readonly Vector3[] parentPath=new Vector3[Rings];
        readonly Vector3[] grain;
        readonly Vector2[] uv;
        readonly Color[] tint;

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public static float Hover(float age)
        {
            return Ease(26,53,age)*(1-Ease(88,101,age))*(1.58f+.067f*Sin(age*.13f)+.18f*Ease(78,86,age));
        }
        public static void Place(PickleCombat k,Transform root,Transform growth,Transform sword,
            SkinnedMeshRenderer skin,Transform torso)
        {
            // Bone 27 pivots at bind height 1.48. The central breastplate spans
            // z=-.176..+.305 at y=1.35. Aim through its midline, not the neck.
            var hand=sword.position;
            var turn=sword.rotation;
            if(k.Return>0)
            {
                float age=k.ReturnPose;
                growth.position+=root.TransformVector(Suspended(age));
                float rip=Ease(44,54,age);
                float toss=Ease(50,56,age);
                var start=BladeFrame(torso);
                var grip=Breastplate(torso)-start*Vector3.forward*((1.9f+1.75f*rip)*root.lossyScale.y);
                // Separate supports fail in sequence. The weapon hangs on a fork
                // for sixteen ticks after the torso drops, then pitches point first.
                const float balance=1.08f,seconds=39f/60f;
                var launch=new Vector3(1.21f,3.77f,.89f);
                var release=Quaternion.Euler(19,-11,-29);
                var buried=Quaternion.Euler(33,1,0);
                var seat=new Vector3(.49f,1.21f,.26f);
                var end=seat+buried*Vector3.forward*balance;
                float flight=Clamp01((age-72)/39);
                var com=Vector3.Lerp(launch,end,flight)+Vector3.up*(4.905f*seconds*seconds*flight*(1-flight));
                var angle=Quaternion.Slerp(release,buried,flight);
                var drop=com-angle*Vector3.forward*balance;
                float strain=Ease(143,157,age)*(1-Ease(204,211,age));
                float pull=Ease(202,211,age);
                drop+=new Vector3(.014f*Sin(2*age),.018f*Cos(age*1.5f),0)*strain+
                    new Vector3(.04f,.43f,-.23f)*pull;
                var held=Vector3.Lerp(grip,root.TransformPoint(drop),toss);
                float recover=Ease(210,240,age);
                sword.SetPositionAndRotation(Vector3.Lerp(held,hand,recover),
                    Quaternion.Slerp(Quaternion.Slerp(start,root.rotation*angle,toss),turn,recover));
            }
            if(k.Ritual>0)
            {
                float age=k.RitualPose;
                // Pull the hilt back over the bowed shoulder. Keep the cutting
                // edge vertical while the tip follows the descending diagonal.
                growth.position+=root.TransformVector(Carrier(Ease(146,163,age)));
                float wheel=Ease(7,43,age);
                float thrust=Ease(47,56,age);
                var q=BladeFrame(torso);
                var grip=Breastplate(torso)-q*Vector3.forward*((1.9f+1.83f*(1-thrust))*root.lossyScale.y);
                var arc=root.right*(2.18f*Sin(PI*wheel))+root.up*(1.1f*Sin(PI*wheel));
                sword.SetPositionAndRotation(Vector3.Lerp(hand,grip,wheel)+arc,
                    Quaternion.Slerp(turn,q,Ease(8,38,age)));
            }
        }

        static Vector3 Breastplate(Transform spine)=>spine.TransformPoint(0,-.16f,.059f);
        static Quaternion BladeFrame(Transform spine)=>spine.rotation*Quaternion.Euler(14,0,0);
        static Vector3 Suspended(float tick)
        {
            float t=Clamp01((tick-56)/40);
            float bounce=.115f*Sin(PI*InverseLerp(96,105,tick));
            return new Vector3(.09f*Sin(tick*.22f)*(1-t),2.18f*(1-t*t)+bounce,
                1.38f*(1-Ease(56,101,tick)));
        }
        static Vector3 Carrier(float lift)=>new Vector3(0,.83f*lift,.32f*lift+.34f*Sin(PI*lift));

        // After the cocoon closes the human enters the chest. Carry the
        // original blade vertices on a rigid chest socket throughout combat.
        Mesh relic;
        MeshRenderer steel;
        void BuildRelic(SkinnedMeshRenderer source)
        {
            var src=source.sharedMesh;
            var mask=src.uv3;
            var rest=new System.Collections.Generic.List<Vector3>();
            src.GetUVs(1,rest);
            var remap=new int[mask.Length];
            var pos=new System.Collections.Generic.List<Vector3>();
            var norm=new System.Collections.Generic.List<Vector3>();
            var tex=new System.Collections.Generic.List<Vector2>();
            var color=new System.Collections.Generic.List<Color>();
            var normals=src.normals;
            var tint=src.colors;
            var uv0=src.uv;
            var bind=src.bindposes[2];
            for(int i=0;i<mask.Length;i++)if(mask[i].x>.5f)
            {
                remap[i]=pos.Count;
                pos.Add(rest[i]);norm.Add(bind.MultiplyVector(normals[i]).normalized);
                tex.Add(uv0[i]);color.Add(tint[i]);
            }
            relic=new Mesh{name="Heartwood • Embedded greatsword",indexFormat=src.indexFormat};
            relic.SetVertices(pos);relic.SetNormals(norm);relic.SetColors(color);
            relic.SetUVs(0,tex);relic.SetUVs(1,pos);
            var flags=new Vector2[pos.Count];
            for(int i=0;i<flags.Length;i++)flags[i]=Vector2.right;
            relic.uv3=flags;
            relic.subMeshCount=src.subMeshCount;
            for(int part=0;part<src.subMeshCount;part++)
            {
                var faces=src.GetTriangles(part);
                int n=0;
                for(int i=0;i<faces.Length;i+=3)
                    if(mask[faces[i]].x>.5f && mask[faces[i+1]].x>.5f && mask[faces[i+2]].x>.5f)
                        for(int j=0;j<3;j++)faces[n++]=remap[faces[i+j]];
                relic.SetTriangles(faces,0,n,part);
            }
            var node=new GameObject(relic.name){layer=source.gameObject.layer};
            node.transform.SetParent(root,false);
            node.AddComponent<MeshFilter>().sharedMesh=relic;
            steel=node.AddComponent<MeshRenderer>();
            steel.sharedMaterials=source.sharedMaterials;
        }

        public void Socket(PickleCombat k,Matrix4x4 chest,SkinnedMeshRenderer skin,Transform torso)
        {
            float age=k.RitualPose;
            float back=k.ReturnPose;
            breast=root.worldToLocalMatrix*chest;
            bool carried=k.Life>0 || k.Ritual>0 && age>=163 || k.Return>0 && back<44;
            if(!carried){if(steel)steel.enabled=false;return;}
            if(!steel)BuildRelic(skin);
            steel.enabled=true;
            float join=k.Return>0?1-Ease(8,44,back):Ease(163,189,age);
            var point=Vector3.Lerp(Breastplate(torso),chest.MultiplyPoint3x4(new Vector3(0,2.96f,.72f)),join);
            var angle=Quaternion.Slerp(BladeFrame(torso),Quaternion.LookRotation(
                chest.MultiplyVector(new Vector3(.21f,-.54f,1)),chest.MultiplyVector(Vector3.up))*
                Quaternion.AngleAxis(76,Vector3.forward),join);
            steel.transform.SetPositionAndRotation(point-angle*Vector3.forward*(Lerp(1.9f,1.39f,join)*root.lossyScale.y),angle);
        }

        // Each row is a sculpted cross-section with its own centre and growth
        // tick. Inflate in place so bark detail never slides along the branch.
        sealed class Graft
        {
            readonly Mesh mesh;
            readonly Material wood;
            readonly MeshRenderer view;
            readonly Vector3[] surface,centres,current;
            readonly float[] ticks;
            readonly float last;
            float previous=-1,priorFit,priorOpen;
            readonly Vector3[] fitted;
            static readonly Vector3 Anchor=new Vector3(0,2.88f,.34f);
            public Transform Node=>view.transform;
            public Graft(BinaryReader file,Transform parent,Material bark,string label,bool armour=false)
            {
                int n=file.ReadInt32(), count=file.ReadInt32();
                if(n<1 || n>65535 || count<3 || count>400000 || count%3!=0)
                    throw new InvalidDataException(label);
                surface=new Vector3[n];centres=new Vector3[n];current=new Vector3[n];ticks=new float[n];
                var grain=new Vector3[n];var color=new Color[n];var onset=new Vector2[n];
                Vector3 Point()=>new Vector3(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                for(int i=0;i<n;i++)
                {
                    surface[i]=Point();centres[i]=Point();grain[i]=Point();
                    color[i]=new Color(file.ReadSingle(),file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                    ticks[i]=file.ReadSingle();
                    last=Max(last,ticks[i]+4);
                    onset[i]=new Vector2(ticks[i]/60,0);
                }
                var faces=new int[count];
                for(int i=0;i<count;i++)faces[i]=file.ReadInt32();
                if(armour)
                {
                    fitted=new Vector3[n];
                    for(int i=0;i<n;i++)fitted[i]=Point()-Anchor;
                }
                var go=new GameObject(label){layer=parent.gameObject.layer};
                go.transform.SetParent(parent,false);
                mesh=new Mesh{name=label};mesh.MarkDynamic();
                mesh.vertices=surface;mesh.colors=color;
                mesh.SetUVs(1,grain);mesh.SetUVs(2,onset);
                mesh.triangles=faces;mesh.RecalculateNormals();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                view=go.AddComponent<MeshRenderer>();
                wood=new Material(bark);
                view.sharedMaterial=wood;
                view.enabled=false;
            }
            public void Lock(Matrix4x4 chest,float lift,float join,float exit)
            {
                Node.localPosition=Vector3.Lerp(exit>=0?Suspended(exit):Carrier(lift),chest.MultiplyPoint3x4(Anchor),join);
                Node.localRotation=Quaternion.Slerp(Quaternion.Euler(0,15*lift,0),chest.rotation,join);
                // Amber cuts show the moment the graft takes, then settle to a faint seam.
                wood.SetFloat("_Stone",.14f*join+.36f*Sin(PI*join));
            }
            public void Sample(float age,bool visible,float heat,float fit=0,float open=0)
            {
                view.enabled=visible;
                if(!visible)return;
                wood.SetFloat("_Sprout",age/60f);
                wood.SetFloat("_Heat",heat);
                float sample=Min(age,last);
                if(previous==sample && fit==priorFit && open==priorOpen)return;
                previous=sample;
                for(int i=0;i<surface.Length;i++)
                    current[i]=fit>0?Vector3.Lerp(surface[i],fitted[i],fit):
                        Vector3.Lerp(centres[i],surface[i],Ease(ticks[i],ticks[i]+4,sample));
                // Peel each whole strand to one side. The cross sections stay
                // intact as the tendrils unthread and withdraw.
                if(open>0)
                    for(int i=0;i<current.Length;i++)
                    {
                        float side=centres[i].x;
                        current[i]+=new Vector3(.76f*Clamp(side*5,-1,1),-.43f,-.19f)*open;
                    }
                priorOpen=open;
                mesh.vertices=current;
                if(fit!=priorFit)mesh.RecalculateNormals();
                priorFit=fit;
            }
            public void Dispose()
            {
                Object.Destroy(view.gameObject);Object.Destroy(mesh);Object.Destroy(wood);
            }
        }
        readonly Graft faceRoots,cocoon;
        Matrix4x4 breast;
        void Grafts(Matrix4x4 portrait,float age,bool forming,bool returning,bool active)
        {
            float exit=age;
            if(returning)age=Lerp(142,60,Ease(44,85,exit));
            bool face=forming && age>=53 && age<163 || returning && exit>=44 && exit<85;
            faceRoots.Sample(age,face,1.25f+.22f*Sin(age*.35f));
            if(face)
            {
                var node=faceRoots.Node;
                var bind=root.worldToLocalMatrix*portrait;
                node.localPosition=bind.MultiplyPoint3x4(Vector3.zero);
                node.localRotation=bind.rotation;
                node.localScale=bind.lossyScale;
            }
            // Preserve the original weave on the moving sternum. Only rewind
            // growth once Sloan has separated from the braced Warden.
            bool wrapped=active || forming && age>=103 || returning && exit<78;
            float graftTime=returning?Lerp(143,100,Ease(40,77,exit)):active?143:age;
            float seated=returning?1-Ease(8,44,exit):active?1:Ease(163,189,age);
            cocoon.Sample(graftTime,wrapped,.63f+.82f*Ease(121,149,age),seated,returning?Ease(23,49,exit):0);
            if(!wrapped)return;
            float lift=returning?1-Ease(24,51,exit):Ease(146,163,age);
            cocoon.Lock(breast,lift,seated,returning?exit:-1);
        }
        public RitualGrowth(Transform owner,Material paint)
        {
            root=owner;
            shell=new GameObject("Splintering heartwood").AddComponent<MeshRenderer>();
            shell.transform.SetParent(root,false);
            bark=new Material(Resources.Load<Shader>("HeartwoodBark"));
            bark.SetTexture("_Grain",paint.GetTexture("_Grain"));
            shell.sharedMaterial=bark;
            using(var file=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("RitualGrafts").bytes)))
            {
                if(file.ReadInt32()!=0x32465247)throw new InvalidDataException("RitualGrafts format");
                faceRoots=new Graft(file,root,bark,"Heartwood • Jaw and brow");
                cocoon=new Graft(file,root,bark,"Heartwood • Interlocked cocoon",true);
                if(file.BaseStream.Position!=file.BaseStream.Length)throw new InvalidDataException("RitualGrafts length");
            }
            sap=CombatArt.Paint(Motif.Spark);
            loam=new Material(Resources.Load<Shader>("GroveMotes"));
            loam.SetTexture("_BaseMap",Resources.Load<Texture2D>("GroveFog6"));
            loam.SetFloat("_Fog",1);
            spray=Particles("Fractured amber",sap);
            dust=Particles("Knee contact",loam);
            var sheet=dust.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.999f));
            mesh=new Mesh{name="Heartwood • grafts and splinters"};
            mesh.MarkDynamic();
            shell.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            grain=new Vector3[points.Length];
            uv=new Vector2[points.Length];
            tint=new Color[points.Length];
            var ix=new int[Roots*(Rings-1)*Sides*6+Chips*12];
            int cursor=0;
            for(int i=0;i<Roots;i++)
            for(int j=0;j<Rings;j++)
            for(int h=0;h<Sides;h++)
            {
                int a=(i*Rings+j)*Sides+h;
                int b=a-h+(h+1)%Sides;
                float theta=2*PI*h/Sides;
                float twist=theta+.48f*Sin(i+j*5f/(Rings-1));
                radialBasis[a]=new Vector2(Cos(twist),Sin(twist));
                if(j==0)ridges[i*Sides+h]=1+.19f*Sin(4*h+i);
                float scale=i<26?.095f:i<36?.32f:.142f;
                grain[a]=new Vector3(5+scale*Cos(theta),scale*.65f*j,i*.41f+scale*Sin(theta));
                uv[a]=new Vector2(4.75f,0);
                tint[a]=new Color(.164f,.088f,.042f,0)*(.93f+.32f*Sin(i+4*h)+.19f*Cos(i+j*.61f));
                if((h+i)%Sides==0)tint[a].a=.23f*Ease(.44f,1,Sin(i+j*.56f));
                if(j==Rings-1)continue;
                ix[cursor++]=a;ix[cursor++]=b;ix[cursor++]=a+Sides;
                ix[cursor++]=a+Sides;ix[cursor++]=b;ix[cursor++]=b+Sides;
            }
            int[] faces={0,2,1,0,1,3,0,3,2,1,2,3};
            for(int i=0;i<Chips;i++)
            {
                int v=Roots*Rings*Sides+4*i;
                foreach(int n in faces)ix[cursor++]=v+n;
                for(int j=0;j<4;j++)
                {
                    uv[v+j]=i%4==0?new Vector2(3.1f,.94f):new Vector2(4.75f,0);
                    tint[v+j]=Color.Lerp(new Color(.11f,.047f,.021f),new Color(.53f,.28f,.083f),.5f+.5f*Sin(i));
                    tint[v+j].a=i%4==0?.93f:0;
                }
            }
            mesh.vertices=points;mesh.colors=tint;mesh.uv=uv;mesh.SetUVs(1,grain);
            mesh.triangles=ix;
            mesh.bounds=new Bounds(Vector3.up*2,Vector3.one*16);
            shell.enabled=false;
        }
        public void Dispose()
        {
            if(relic)Object.Destroy(relic);
            faceRoots.Dispose();cocoon.Dispose();
            Object.Destroy(mesh);Object.Destroy(bark);Object.Destroy(sap);Object.Destroy(loam);
        }

        ParticleSystem Particles(string name,Material material)
        {
            var node=new GameObject(name);
            node.transform.SetParent(root,false);
            var ps=node.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.playOnAwake=false;main.maxParticles=drops.Length;
            var emission=ps.emission;emission.enabled=false;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
            ps.Play();ps.Pause();
            return ps;
        }

        // Direct sampling keeps repeated snapshots and slow motion in sync with the blade.
        void Impact(float age,Vector3 strike,Transform right,Transform left)
        {
            int count=0;
            for(int i=0;i<drops.Length;i++)
            {
                float t=(age-55-i%4)/60,life=.48f+.19f*Sin(i*13);
                if(t<0 || t>=life)continue;
                float a=i*2.4f;
                var velocity=new Vector3(Cos(a),.39f+Sin(i*7),Sin(a))*(2.6f+1.38f*Cos(i));
                drops[count++]=new ParticleSystem.Particle{
                    position=strike+velocity*(.053f+t)+Vector3.down*(5*t*t),
                    startLifetime=life,remainingLifetime=life-t,
                    startSize=(.148f+.083f*Cos(i*5))*(1-Ease(.12f,life,t)),
                    startColor=i%3==0?new Color32(255,239,131,255):new Color32(255,132,13,255)};
            }
            spray.SetParticles(drops,count);
            count=0;
            for(int i=0;i<24;i++)
            {
                float t=(age-(i<12?82:92))/60;
                if(t<0 || t>=.56f)continue;
                var p=root.InverseTransformPoint((i<12?right:left).position);
                p.y=.07f+.32f*t;
                float a=i*2.4f;
                drops[count++]=new ParticleSystem.Particle{
                    position=p+new Vector3(Cos(a),0,Sin(a))*(.08f+t*(1.24f+.51f*Cos(i))),
                    startLifetime=.56f,remainingLifetime=.56f-t,rotation=i*72,
                    startSize=.34f+1.2f*t,startColor=new Color32(189,139,87,139)};
            }
            dust.SetParticles(drops,count);
        }

        void Branch(int i,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float radius,float progress)
        {
            int start=i*Rings*Sides;
            if(progress<.002f || radius<.0005f)
            {
                System.Array.Clear(points,start,Rings*Sides);
                return;
            }
            for(int j=0;j<Rings;j++)
            {
                float t=progress*j/(Rings-1),u=1-t;
                var p=u*u*u*a+3*t*u*u*b+3*t*t*u*c+t*t*t*d;
                // Fixed knots in the wood. Growth exposes new segments without sliding old knots.
                float knot=Sin(PI*t)*radius*.62f;
                path[j]=p+knot*new Vector3(.63f*Sin(i+17*t)+.32f*Cos(43*t+i),
                    .53f*Sin(16*t+5*i),.82f*Cos(13*t+3*i)+.24f*Sin(49*t+i));
            }
            var across=Vector3.right;
            for(int j=0;j<Rings;j++)
            {
                float t=j/(Rings-1f);
                var axis=(path[Min(j+1,Rings-1)]-path[Max(j-1,0)]).normalized;
                if(Abs(Vector3.Dot(axis,across))>.995f)across=Abs(axis.y)<.9f?Vector3.up:Vector3.forward;
                var up=Vector3.Cross(axis,across).normalized;
                across=Vector3.Cross(up,axis);
                float r=radius*Ease(0,.3f,progress)*Pow(1-t,.59f)*(1+.14f*Sin(i+16*t)+.08f*Sin(47*t));
                for(int h=0;h<Sides;h++)
                {
                    int v=start+j*Sides+h;
                    var spoke=radialBasis[v];
                    normals[v]=across*spoke.x+up*spoke.y;
                    points[v]=path[j]+r*ridges[i*Sides+h]*normals[v];
                }
            }
        }

        public void Pose(PickleCombat k,Matrix4x4 portrait,Transform sword,Transform body,Transform right,Transform left,
            Transform elbowR,Transform elbowL,Transform kneeR,Transform kneeL)
        {
            bool returning=k.Return>0;
            float age=returning?k.ReturnPose:k.RitualPose;
            Grafts(portrait,age,k.Ritual>0,returning,k.Life>0);
            shell.enabled=k.Protected && (returning || age>=2);
            if(!shell.enabled)
            {
                if(spray.particleCount+dust.particleCount>0){spray.Clear();dust.Clear();}
                return;
            }
            var heart=root.InverseTransformPoint(body.position);
            var grip=root.InverseTransformPoint(sword.position);
            var blade=root.InverseTransformVector(sword.forward);
            var wound=root.InverseTransformPoint(Breastplate(body));
            if(!returning && age>=55 && age<=128)Impact(age,wound,kneeR,kneeL);
            else if(spray.particleCount+dust.particleCount>0){spray.Clear();dust.Clear();}
            float trunk=returning?1-Ease(35,72,age):Ease(113,146,age);
            float molt=returning?Ease(56,96,age):Ease(122,174,age);
            float seed=returning?Ease(0,26,age):Ease(101,123,age);
            for(int i=0;i<Roots;i++)
            {
                float angle=i*2.4f;
                var ray=new Vector3(Cos(angle),0,Sin(angle));
                float side=(i&1)==0?1:-1;
                float delay=i%9*1.85f;
                if(returning && i<26)
                {
                    if(i>=9)
                    {
                        // Never retain a limb cuff from the entrance while waiting
                        // for the coiling roots to grow over the fallen trunk.
                        if(age<=100)System.Array.Clear(points,i*Rings*Sides,Rings*Sides);
                        continue;
                    }
                    bool weapon=i<3;
                    float snap=weapon?72:56;
                    var joint=weapon?grip+blade*(.13f*i-.11f):heart+ray*.19f;
                    var foot=new Vector3(-.37f+side*(.68f+.26f*Sin(i)), -.18f,weapon?-.34f:-1.37f);
                    var crook=foot+Vector3.up*(4.6f+.58f*Cos(i))+ray*.82f+Vector3.forward*1.3f;
                    float broken=Ease(snap,snap+12,age);
                    var hook=Vector3.Lerp(joint,crook+ray*.74f,broken);
                    float grown=Ease(3+i,31+i,age)*(1-Ease(snap+2,snap+39+i,age));
                    Branch(i,foot,foot+Vector3.up*2.6f+ray*1.13f,crook,hook,.079f+.019f*Sin(i),grown);
                    continue;
                }
                if(i<12)
                {
                    // A flexible cradle wraps the handle, lifts it over the
                    // shoulder and follows the thrust until it takes root.
                    float grow=Ease(delay*.14f,6+delay*.13f,age);
                    var foot=new Vector3(side*(.88f+.23f*Sin(i)),0,-.88f+.36f*Cos(i));
                    var coil=grip+blade*(-.09f+.035f*i)+ray*.067f;
                    var bend=new Vector3(side*(.65f+.19f*Sin(i)),.84f+.24f*Cos(i),-.38f);
                    Branch(i,foot,foot+bend,coil+bend*.65f,coil,
                        (.057f+.017f*Cos(i)),grow*(1-Ease(57+delay*.2f,76+delay*.32f,age)));
                }
                else if(i<26)
                {
                    var joint=i<18?(side>0?kneeR:kneeL):i<22?(side>0?elbowR:elbowL):(side>0?right:left);
                    var cuff=root.InverseTransformPoint(joint.position)+ray*.088f;
                    var foot=new Vector3(side*(.73f+.32f*Sin(i)),0,.47f+.72f*Cos(i));
                    var curve=ray*.37f+Vector3.up*.42f;
                    Branch(i,foot,foot+curve,cuff-curve*.62f,cuff,
                        (.076f+.018f*Sin(i)),(1-Ease(117,146,age))*Ease(1+delay*.43f,15+delay*.7f,age));
                }
                else if(i<36)
                {
                    float reach=(.54f+.73f*trunk+.62f*molt)*(1+.31f*Sin(i*4));
                    float height=1.16f+.38f*Cos(i)+trunk*(2.14f+1.15f*Sin(i));
                    var bend=Vector3.Cross(Vector3.up,ray)*side;
                    var tip=Vector3.up*height*(returning?1:1-.63f*Max(0,ray.z)*Ease(116,145,age))+ray*(.24f+.83f*trunk*Cos(i*7)+1.85f*molt)+bend*.48f;
                    float radius=(.145f+.15f*trunk)*(1+.31f*Sin(i));
                    float grown=returning?Ease(0,18+delay,age):Ease(102+delay,131+delay,age);
                    grown*=1-molt;
                    Branch(i,Vector3.down*.14f+ray*.48f,ray*reach+bend*.65f+Vector3.up*.28f,
                        ray*reach-bend*.87f+Vector3.up*(height*.68f),tip,radius,grown);
                    // Split from the actual knotted centreline at two different heights.
                    System.Array.Copy(path,parentPath,Rings);
                    for(int f=0;f<2;f++)
                    {
                        float split=.28f+.27f*f+.085f*Sin(i);
                        float index=split/Max(split,grown)*(Rings-1);
                        int j=Min(Rings-2,FloorToInt(index));
                        var basePoint=Vector3.Lerp(parentPath[j],parentPath[j+1],index-j);
                        var spur=bend*(f==0?.71f:-.57f)+ray*.38f;
                        var rise=Vector3.up*(.41f+.27f*trunk+.22f*Sin(i*3));
                        Branch(36+(i-26)*2+f,basePoint,basePoint+rise*.53f,
                            basePoint+spur+rise*.35f,basePoint+spur*.84f+rise,
                            radius*(.49f-.15f*f),Ease(split,split+.37f,grown));
                    }
                }
                else if(i<56)continue;
                else
                {
                    float length=2.55f+Sin(i)*.92f;
                    var fork=Vector3.Cross(Vector3.up,ray)*.65f*side;
                    Branch(i,Vector3.down*.08f,ray*.45f+fork+Vector3.up*.28f,
                        ray*length*.71f-fork+Vector3.down*.066f,ray*length+Vector3.down*.08f,
                        (.12f+.06f*Sin(i)),(1-molt)*seed*Ease(delay,delay+30,age-(returning?0:84)));
                }
            }
            if(returning && age>100)Reclaim(root.GetComponent<PickleController>().Warden,age);
            else lastBind=-1;
            for(int i=0;i<Chips;i++)
            {
                int v=Roots*Rings*Sides+4*i;
                bool burst=i<36;
                float start=returning?(burst?78:6+i%39):burst?55:i<62?(i%2==0?82:92):105+i%65;
                float t=(age-start-i%6)/60;
                if(t<0 || t>1){System.Array.Clear(points,v,4);continue;}
                float angle=i*2.4f;
                var radial=new Vector3(Cos(angle),0,Sin(angle));
                var origin=burst?(returning?new Vector3(.48f,.12f,.78f):wound):
                    returning?Vector3.up*(1+2.9f*Abs(Sin(i))):i<62?new Vector3(i%2==0?.28f:-.28f,.09f,.22f):radial*.6f;
                var p=origin+radial*((1.95f+1.37f*Cos(i))*t)+Vector3.up*(t*(2.9f+2.2f*Sin(5*i))-7*t*t);
                float r=(i%4==0?.017f:burst?.012f:.027f)*(1+.62f*Sin(i))*(1-Ease(.55f,1,t));
                var q=Quaternion.Euler(670*t+i,angle*57,880*t+i*13);
                normals[v]=q*Vector3.up;
                normals[v+1]=q*Vector3.right;
                normals[v+2]=q*Vector3.forward;
                normals[v+3]=q*new Vector3(-.86f,-.3f,-.41f);
                points[v]=p+q*(Vector3.up*r*2.9f);
                points[v+1]=p+q*(Vector3.right*r);
                points[v+2]=p+q*(Vector3.forward*r*.62f);
                points[v+3]=p-q*(Vector3.right*r+Vector3.forward*r*.45f);
            }
            mesh.vertices=points;
            mesh.normals=normals;
        }
    }
}
