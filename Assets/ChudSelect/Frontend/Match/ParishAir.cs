using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // One transparent batch, independent of network simulation. The river follows
    // the same meander as ParishStone. The actor's feet, not the camera, disturb it.
    public sealed class ParishAir : MonoBehaviour
    {
        const int Banks=36, Drops=16, Batch=Drops+1;
        readonly Vector3[] origins=new Vector3[4*Banks*Batch];
        readonly Vector4[] motion=new Vector4[4*Banks*Batch];
        readonly Dictionary<BattlePlayer,Vector3> last=new Dictionary<BattlePlayer,Vector3>();
        readonly System.Random rng=new System.Random(74);
        readonly AudioSource[] splashes=new AudioSource[4];
        Mesh mesh;
        Material mat;
        AudioClip spray,brook;
        AudioSource river;
        SharedBattle battle;
        int next;
        float quiet;
        public int Impacts {get;private set;}
        float Rand()=> (float)rng.NextDouble();

        public void Begin(SharedBattle simulation)
        {
            battle=simulation;
            var g=new GameObject("Parish • spindrift and haze");
            g.transform.SetParent(transform,false);
            mesh=new Mesh{name="Spindrift"};
            mesh.MarkDynamic();
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            mat=new Material(Resources.Load<Shader>("Aram/Spindrift"));
            CombatArt.Bind(mat);
            mat.SetTexture("_Noise",Resources.Load<Texture2D>("DanielHarbour/Patina"));
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            var uv=new Vector3[origins.Length];
            var indices=new int[origins.Length/4*6];
            for(int k=0;k<Banks*Batch;k++)
            {
                int a=4*k,b=6*k;
                var mist=k<16*Batch;
                float z=-102+205*Rand();
                float x=(Rand()>.5f?1:-1)*(SharedBattle.Width(z)+Rand()*6-2);
                Vector3 pos=new Vector3(x,mist?.3f+Rand()*2:Rand()*7,z);
                Vector4 drift=new Vector4(Rand()*6,Rand(),Rand(),Rand());
                for(int j=0;j<4;j++)
                {
                    origins[a+j]=pos;
                    uv[a+j]=new Vector3(j==0||j==3?-1:1,j<2?-1:1,k<72?3:mist?2:k%Batch==0?0:1);
                    motion[a+j]=mist?drift:new Vector4(-5,0,0,0);
                }
                indices[b]=a;indices[b+1]=a+1;indices[b+2]=a+2;
                indices[b+3]=a;indices[b+4]=a+2;indices[b+5]=a+3;
            }
            mesh.vertices=origins;mesh.SetUVs(0,uv);mesh.SetUVs(1,motion);mesh.triangles=indices;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(70,40,256));
            spray=Water(false);brook=Water(true);
            river=g.AddComponent<AudioSource>();
            river.clip=brook;river.loop=true;river.volume=0;river.Play();
            for(int i=0;i<splashes.Length;i++)
            {
                var a=splashes[i]=new GameObject("Wake").AddComponent<AudioSource>();
                a.transform.SetParent(g.transform,false);
                a.minDistance=5;a.maxDistance=27;a.spatialBlend=1;a.dopplerLevel=0;
                a.rolloffMode=AudioRolloffMode.Linear;
            }
        }
        AudioClip Water(bool stream)
        {
            const int hz=24000;
            var data=new float[stream?hz*4:hz/2];
            float lower=0,upper=0;
            for(int j=0;j<data.Length;j++)
            {
                float noise=Rand()-.5f, t=j/(float)hz;
                lower+=.041f*(noise-lower);
                upper+=.31f*(noise-upper);
                data[j]=(1.1f*lower+.29f*upper)*(stream?.51f+.13f*Sin(PI*t*2)+.08f*Sin(PI*t*3.5f):Min(1,t*135)*Exp(-7*t)*(.84f+.21f*Sin(94*t)+.14f*Sin(158*t)));
            }
            for(int i=0;i<(stream?172:38);i++)
            {
                int start=(int)(Rand()*(data.Length-hz/10)*(stream?1:.64f));
                float tone=270+Rand()*Rand()*1240;
                for(int j=0;j<hz/10;j++)
                {
                    float t=j/(float)hz;
                    data[start+j]+=(stream?.017f:.018f)*Min(1,t*660)*Exp(-57*t)*Sin(2*PI*t*tone*(1+.58f*t));
                }
            }
            var clip=AudioClip.Create(stream?"Shingle current":"Footfall in water",data.Length,1,hz,false);
            clip.SetData(data,0);
            return clip;
        }
        void Track(BattlePlayer p)
        {
            if(p.Hp<=0 || Abs(p.Z+79)>4){last.Remove(p);return;}
            float channel=p.Z+79-.46f*Sin(.45f*p.X);
            if(Abs(channel)>2.92f+.39f*Sin(.78f*p.X) || p.Y>.16f || p.Id<0 && p.Respawn>.72f)
            {last.Remove(p);return;}
            var pos=new Vector3(p.X,.036f,p.Z);
            bool entered=!last.TryGetValue(p,out var prev);
            if(!entered && (pos-prev).sqrMagnitude<1.46f)return;
            last[p]=pos;
            Impacts++;
            float f=entered?1:p.Id<0?.55f:.76f;
            int bucket=16+next++%(Banks-16);
            if(Time.time>quiet && Abs(battle.Me.Z+79)<30)
            {
                quiet=Time.time+.086f;
                var emitter=splashes[next%splashes.Length];
                emitter.transform.position=pos;
                emitter.pitch=.9f+Rand()*.28f;
                emitter.PlayOneShot(spray,.71f*f);
            }
            for(int i=0;i<Batch;i++)
            {
                var m=new Vector4(Time.time,6.283f*(i+Rand())/Batch,(1.4f+Rand()*2.15f)*f,(2+Rand()*3.1f)*f);
                if(i==0)m.w=f;
                // Kacper rides a wide book. Place the leading crest outside the cover.
                float radius=p.Champion=="crab"?1.07f:p.Id<0?.54f:.31f;
                var origin=i==0?pos:pos+new Vector3(Cos(m.y),0,Sin(m.y))*radius;
                for(int j=0;j<4;j++)
                {
                    int v=(bucket*Batch+i)*4+j;
                    origins[v]=origin;motion[v]=m;
                }
            }
        }
        void LateUpdate()
        {
            if(battle?.Me==null)return;
            mat.SetFloat("_Clock",Time.time);
            river.volume=.22f*Clamp01(1-Abs(battle.Me.Z+79)/16);
            int previous=next;
            foreach(var p in battle.Players)Track(p);
            for(int i=6;i<battle.Units.Count;i+=2)Track(battle.Units[i]);
            if(next==previous)return;
            mesh.SetVertices(origins,0,origins.Length,MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetUVs(1,motion);
        }
        void OnDestroy()
        {
            if(mesh)Destroy(mesh);
            if(mat)Destroy(mat);
            if(brook)Destroy(brook);
            if(spray)Destroy(spray);
        }
    }
}
