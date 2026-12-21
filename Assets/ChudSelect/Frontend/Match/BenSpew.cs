using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using ChudSelect.Champions.Ben;

namespace ChudSelect.Frontend
{
    // The cone is gameplay-owned. All the sauce, pickups and crumbs here are cosmetic.
    internal sealed class BenSpew
    {
        readonly List<Vector3> points=new List<Vector3>(2304);
        readonly List<Vector4> uv=new List<Vector4>(2304);
        readonly List<Vector2> offsets=new List<Vector2>(2304);
        readonly List<int> triangles=new List<int>(3456);
        readonly List<Color> colors=new List<Color>(2304);
        readonly Transform[] burgers=new Transform[5];
        static readonly Color Mustard=new Color(1.85f,.84f,.047f);
        static readonly Color Sauce=new Color(1.38f,.12f,.012f);
        static readonly Color Relish=new Color(.39f,.86f,.042f);
        static readonly Color Bun=new Color(1.19f,.51f,.091f);
        static readonly Color Sesame=new Color(1.6f,1.33f,.75f);
        Transform stream;
        BenView view;
        Mesh mesh;
        Vector3 lip;
        float scale,time,front,tail,strength,opacity;
        bool running;
        AudioSource gurgle;

        // A seamless, pulsing raspberry under the discrete food splats.
        static AudioClip BokeLoop()
        {
            const int rate=24000;
            var samples=new float[rate];
            var random=new System.Random(81);
            float fizz=0;
            for(int i=0;i<rate;i++)
            {
                float t=i/(float)rate,phase=2*PI*t;
                float pulse=.55f+.25f*Sin(5*phase)+.15f*Sin(11*phase);
                float throat=83*phase+3*Sin(5*phase)+.45f*Sin(13*phase);
                float bubble=Repeat(10*t,1);
                fizz+=.28f*((float)random.NextDouble()*2-1-fizz);
                samples[i]=pulse*(.31f*Sin(throat)+.16f*Sin(2*throat)+.65f*fizz)
                    +.22f*Sin(2*PI*(48*bubble-24*bubble*bubble))*Sin(PI*bubble)*Exp(-3*bubble);
            }
            var clip=AudioClip.Create("Burger Boke",rate,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void Create(Transform body)
        {
            view=body.GetComponent<BenView>();
            var go=new GameObject("Burger • drive-thru");
            stream=go.transform;
            stream.SetParent(body,false);
            mesh=new Mesh{name="Ben • sauce and crumbs"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var paint=CombatArt.Paint(Motif.Batch);
            go.AddComponent<MeshRenderer>().sharedMaterial=paint;
            var cleanup=go.AddComponent<BenSpewCleanup>();
            cleanup.geometry=mesh;cleanup.paint=paint;
            gurgle=go.AddComponent<AudioSource>();
            gurgle.playOnAwake=false;gurgle.loop=true;
            gurgle.spatialBlend=.85f;gurgle.minDistance=4;
            cleanup.sound=gurgle.clip=BokeLoop();
            for(int i=0;i<burgers.Length;i++)
            {
                var bun=burgers[i]=Object.Instantiate(view.Treat,stream,false);
                bun.localScale=Vector3.one;
                bun.gameObject.SetActive(true);
                scale=.88f/Max(.001f,bun.GetComponent<Renderer>().bounds.size.magnitude);
                bun.gameObject.SetActive(false);
            }
        }

        public void Tick(Transform body,BattlePlayer p,float dt)
        {
            bool active=p.Spewing && p.Hp>0;
            if(!active && !running)return;
            if(!stream)Create(body);
            if(active && !running)
            {
                time=front=tail=0;
                stream.gameObject.SetActive(true);
                gurgle.Play();
                running=true;
            }
            time+=dt;
            if(active)
            {
                tail=0;
                front=Min(1,front+dt*6);
                strength=.78f+.37f*Clamp01(p.Fullness);
                stream.SetPositionAndRotation(body.position,Quaternion.Euler(0,p.Yaw,0));
                lip=stream.InverseTransformPoint(view.Mouth);
            }
            else tail+=dt*5;
            if(p.Hp<=0 || !active && tail>=front)
            {
                stream.gameObject.SetActive(false);running=false;
                return;
            }
            opacity=1-tail;
            gurgle.volume=.59f*opacity;
            gurgle.pitch=1.09f-.3f*Clamp01(p.Fullness);
            points.Clear();triangles.Clear();uv.Clear();offsets.Clear();colors.Clear();
            Outline();
            for(int i=-2;i<=2;i++)Jet(i);
            Chunks();
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetColors(colors);
            mesh.SetUVs(0,uv);mesh.SetUVs(1,offsets);
            mesh.SetTriangles(triangles,0);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Motif brush,float sprite=0)
        {
            int i=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            tint.a*=opacity;
            for(int k=0;k<4;k++)
            {
                colors.Add(tint);
                float x=k==1 || k==2?1:0,y=k>1?1:0;
                uv.Add(new Vector4(x,y,(int)brush,1));
                offsets.Add(new Vector2((2*x-1)*sprite,(2*y-1)*sprite));
            }
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }
        void Puff(Vector3 at,float radius,Color tint,Motif brush=Motif.Dust)
            =>Quad(at,at,at,at,tint,brush,radius);

        static Vector3 Radial(float angle)
            =>new Vector3(Sin(angle*Deg2Rad),0,Cos(angle*Deg2Rad));
        void Outline()
        {
            var tint=new Color(1.55f,.68f,.09f,.78f);
            var origin=Vector3.up*.058f;
            for(int i=-1;i<=1;i+=2)
            {
                var tip=Radial(i*21);
                var edge=Vector3.Cross(Vector3.up,tip)*.064f;
                var a=origin+tip*.8f;var b=origin+tip*9;
                Quad(a-edge,b-edge,b+edge,a+edge,tint,Motif.Comet);
            }
            for(int i=-7;i<7;i++)
            {
                var a=Radial(i*3);var b=Radial((i+1)*3);
                Quad(origin+8.84f*a,origin+9*a,origin+9*b,origin+8.84f*b,tint,Motif.Silk);
            }
        }

        // A shared mouth origin with five separately pulsing arcs, broken up toward the lip of the cone.
        Vector3 Path(float u,float angle,float lift)
        {
            var p=Vector3.Lerp(lip,Radial(angle)*9+Vector3.up*.075f,u);
            p.y+=u*(1-u)*(lip.y+lift);
            return p;
        }
        void Jet(int lane)
        {
            bool main=lane==0;
            var color=main?Bun:Abs(lane)==1?Sauce:Mustard;
            var prev=lip;
            float last=0;
            for(int i=0;i<=18;i++)
            {
                float u=Lerp(tail,front,i/18f),wave=u*17-time*23+lane*1.93f;
                var at=Path(u,lane*8+Sin(wave*.47f)*2.8f,.35f+Sin(wave*.68f)*.53f);
                float r=(main?.22f:.113f)*strength*(.44f+.55f*Sin(PI*u)+.27f*Cos(wave));
                if(i>0 && (main || u<.44f || Cos(wave)>-.4f))
                {
                    var x=Vector3.right;var y=Vector3.up;
                    Quad(prev-x*last,at-x*r,at+x*r,prev+x*last,color,Motif.Silk);
                    Quad(prev-y*last,at-y*r,at+y*r,prev+y*last,color,Motif.Silk);
                    if(main || (i&1)==0)Puff(at,r*1.24f,color,Motif.Silk);
                    if(main)Puff(at+y*r*.69f,r*.36f,Mustard,Motif.Glow);
                }
                prev=at;last=r;
            }
            if(front==1)
            {
                float cycle=Repeat(time*4+lane*.28f,1);
                color.a=.76f*(1-cycle);
                Puff(prev+Vector3.up*(.1f+cycle*.38f),.25f+cycle*.53f,color);
                var x=Vector3.right*.48f;var z=Vector3.forward*.67f;
                Quad(prev-x-z,prev+x-z,prev+x+z,prev-x+z,color,Motif.Splinters);
            }
        }

        void Chunks()
        {
            for(int i=0;i<burgers.Length;i++)
            {
                float u=Repeat(time*1.93f+i*.2f,1);
                var bun=burgers[i];
                bool visible=u>tail && u<front;
                if(bun.gameObject.activeSelf!=visible)bun.gameObject.SetActive(visible);
                if(!visible)continue;
                bun.localPosition=Path(u,Sin(i*5+time*4-u*2)*19,2.7f+.9f*Cos(i*17));
                bun.localRotation=Quaternion.Euler(-90+u*330+i*67,time*84+i*31,24*Cos(u*9+i));
                bun.localScale=Vector3.one*(scale*strength*Min(1,Min(u*11,(1-u)*10)));
            }
            for(int i=0;i<61;i++)
            {
                float seed=i*2.39996f;
                float u=Repeat(time*(2+.63f*Sin(seed))+i*.618f,1);
                if(u<tail || u>front)continue;
                float angle=19.7f*Sin(seed+time*2-u);
                var at=Path(u,angle,1.33f+2.65f*Cos(i*13.71f));
                var tint=i%4==0?Sauce:i%4==1?Relish:i%4==2?Sesame:Mustard;
                float size=(.064f+.037f*Sin(seed))*strength;
                if(i%4==1)
                {
                    var x=Radial(seed*57+time*450)*size*1.45f;
                    var y=Vector3.up*size;
                    Quad(at-x-y,at+x-y,at+x+y,at-x+y,tint,Motif.Chip);
                }
                else Puff(at,size,tint,Motif.Silk);
            }
        }
    }

    internal sealed class BenSpewCleanup : MonoBehaviour
    {
        internal Mesh geometry;
        internal AudioClip sound;
        internal Material paint;
        void OnDestroy(){Destroy(geometry);Destroy(paint);Destroy(sound);}
    }
}
