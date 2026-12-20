using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Same sound, scrape clock and ward as champion duels. A travelling
    // pressure wave marks the scale of the claw without filling the grip.
    internal sealed class TitanDeflect : System.IDisposable
    {
        const int Segments=64;
        const float Launch=.74f;
        readonly GameObject root,seal;
        readonly Material sealPaint,edge;
        readonly ClashImpact clash;
        readonly LineRenderer ripple;
        readonly AudioSource lift;
        readonly AudioClip whoosh;
        readonly Material gritPaint,dustPaint;
        readonly ParticleSystem stone,dust;
        readonly ParticleSystem.Particle[] motes=new ParticleSystem.Particle[72];
        float last=-1;
        Vector3 origin,axis;

        public TitanDeflect(Transform parent)
        {
            root=new GameObject("Holy Crick • Counterforce");
            root.transform.SetParent(parent,false);
            clash=new ClashImpact(root.transform,0);
            stone=Spray(gritPaint=CombatArt.Paint(Motif.Splinters),"Loose flagstone");
            dust=Spray(dustPaint=CombatArt.Paint(Motif.Dust),"Dust skirt");
            lift=root.AddComponent<AudioSource>();
            lift.playOnAwake=false;
            lift.pitch=.69f;
            whoosh=Resources.Load<AudioClip>("RatAudio/rwhoosh");

            seal=GameObject.CreatePrimitive(PrimitiveType.Quad);
            seal.name="Holy Crick • Aegis";
            seal.transform.SetParent(root.transform,false);
            var collider=seal.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            var surface=seal.GetComponent<MeshRenderer>();
            sealPaint=new Material(Resources.Load<Shader>("ClashWard"));
            CombatArt.Bind(sealPaint);
            surface.sharedMaterial=sealPaint;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.receiveShadows=false;
            seal.SetActive(false);

            ripple=root.AddComponent<LineRenderer>();
            ripple.sharedMaterial=edge=CombatArt.Paint(Motif.Silk);
            ripple.useWorldSpace=true;
            ripple.loop=true;
            ripple.positionCount=Segments;
            ripple.shadowCastingMode=ShadowCastingMode.Off;
            ripple.receiveShadows=false;
            ripple.enabled=false;
        }

        ParticleSystem Spray(Material mat,string name)
        {
            var go=new GameObject(name);
            go.transform.SetParent(root.transform,false);
            var fx=go.AddComponent<ParticleSystem>();
            fx.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=fx.main;
            main.playOnAwake=false;
            main.maxParticles=motes.Length;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.simulationSpeed=0;
            var emit=fx.emission;emit.enabled=false;
            var shape=fx.shape;shape.enabled=false;
            var r=go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            fx.Play(false);
            return fx;
        }

        // Two pressure fronts, sampled from server age to avoid a different
        // burst on a spectator or a stalled frame.
        void Crush(float t,Vector3 feet,bool mist)
        {
            int count=0;
            for(int i=0;i<(mist?42:72);i++)
            {
                float seed=Repeat(i*.72361f,.99f);
                float age=t-(i%3==0?.745f:.14f)-seed*.11f;
                if(age<0)continue;
                float u=age/(mist?.68f:.3f+seed*.33f);
                if(u>=1)continue;
                float a=i*2.39996f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                var pos=feet+ray*(.51f+(2.5f+seed*3)*u*(mist?2-u:1));
                pos.y+=.05f+(mist?u*.65f:4*u*(1-u)*(.22f+seed*1.45f));
                var tint=mist?new Color(.83f,.56f,.38f,.37f*(1-u)):new Color(.42f,.29f,.18f,1-u*u);
                motes[count++]=new ParticleSystem.Particle{position=pos,startSize=mist?.39f+u*1.84f:.053f+seed*.19f,
                    startColor=tint,rotation=a*23+u*283,startLifetime=1,remainingLifetime=1};
            }
            (mist?dust:stone).SetParticles(motes,count);
        }

        public void Sample(float t,Vector3 point,Vector3 towardWrist,bool ward,Camera lens,Vector3 feet)
        {
            if(t<last-.1f)Clear();
            Vector3 normal=towardWrist.sqrMagnitude>.0001f?towardWrist.normalized:Vector3.up;
            var eye=lens.transform.position;
            var flat=Vector3.ProjectOnPlane(normal,Vector3.up);
            if(flat.sqrMagnitude<.001f)flat=Vector3.right;
            clash.Sample(t,point,flat.normalized,false,true,!ward,eye);
            if(t<.14f)return;
            Crush(t,feet,false);
            Crush(t,feet,true);
            bool release=t>=Launch;
            if(last<0 || (last<Launch && release))
            {
                origin=point;
                axis=normal;
                if(release && t<.94f && whoosh)lift.PlayOneShot(whoosh,.28f);
            }
            last=t;
            seal.SetActive(ward);
            if(ward)
            {
                Vector3 up=Abs(normal.y)>.97f?Vector3.forward:Vector3.up;
                seal.transform.SetPositionAndRotation(point,Quaternion.LookRotation(normal,up));
                seal.transform.localScale=Vector3.one*Lerp(1.66f,.01f,SmoothStep(0,1,InverseLerp(Launch,1,t)));
                sealPaint.SetFloat("_Beat",t);
            }
            float u=release?InverseLerp(Launch,1,t):InverseLerp(.14f,.40f,t);
            ripple.enabled=u<1;
            if(!ripple.enabled)return;
            var side=Vector3.Cross(axis,Abs(axis.y)>.97f?Vector3.forward:Vector3.up).normalized;
            var tangent=Vector3.Cross(axis,side);
            var center=origin+axis*(release?u*u*2.5f:-u*.28f);
            float radius=.16f+(release?3.7f:2.1f)*u*(2-u);
            ripple.widthMultiplier=.094f*(1-u)+.016f;
            edge.color=ward?new Color(.43f,1.75f,2,.85f*(1-u)):new Color(2.8f,1.57f,.55f,.85f*(1-u));
            for(int i=0;i<Segments;i++)
            {
                float a=i*(2*PI/Segments);
                ripple.SetPosition(i,center+radius*(Cos(a)*side+Sin(a)*tangent));
            }
        }

        public void Clear()
        {
            if(last<0)return;
            last=-1;
            clash.Reset();
            dust.Clear(false);
            stone.Clear(false);
            seal.SetActive(false);
            ripple.enabled=false;
        }

        public void Dispose()
        {
            clash.Dispose();
            Object.Destroy(gritPaint);
            Object.Destroy(dustPaint);
            Object.Destroy(edge);
            Object.Destroy(sealPaint);
            Object.Destroy(root);
        }
    }
}
