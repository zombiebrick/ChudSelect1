using System.Linq;
using UnityEngine;

namespace ChudSelect
{
    // Sample after animation so each puff starts at this frame's mouth position.
    public sealed class RatSmoke
    {
        readonly Transform mouth, head, prop, ember;
        readonly Material paper, filter, coal, haze;
        readonly ParticleSystem smoke;
        float nextPuff, duration;

        readonly Transform player, pack, fire, lid, picked, flame;
        readonly SocketArm left, right;
        readonly Transform[] filters=new Transform[20];
        readonly SkinnedMeshRenderer skin;
        readonly int grip, pinch, cradle;
        readonly Quaternion lidRest;
        readonly Vector3 hinge;
        public Vector3 PackFocus => pack.position;
        public Vector3 Tip => ember.position;
        public Vector3 Lip => mouth.position;
        readonly float rightSign;
        readonly MaterialPropertyBlock lightingBlock=new MaterialPropertyBlock();
        static readonly int Glow=Shader.PropertyToID("_EmberLight");
        readonly System.Collections.Generic.List<Material> finishes = new System.Collections.Generic.List<Material>();
        float nextSpark;

        Transform HandProp(string id)
        {
            var holder = new GameObject(id).transform;
            holder.SetParent(player,false);
            var asset = Object.Instantiate(Resources.Load<GameObject>(id),holder,false).transform;
            // Markers exported by hand_props.py account for FBX axis and unit conversion.
            var origin = asset.Find("Origin");
            var up = asset.Find("Top").position-origin.position;
            var front = asset.Find("Front").position-origin.position;
            asset.rotation = holder.rotation * Quaternion.Inverse(Quaternion.LookRotation(front,up))*asset.rotation;
            asset.localScale /= up.magnitude;
            asset.position += holder.position-origin.position;
            foreach (var r in asset.GetComponentsInChildren<MeshRenderer>())
            {
                var n = r.name;
                Color rgb = n=="Pack" ? new Color(.92f,.86f,.70f) :
                    n=="Text" ? new Color(.01f,.006f,.005f) :
                    n.StartsWith("Cylinder") ? new Color(.78f,.43f,.10f) :
                    n=="Case" ? new Color(.37f,.024f,.01f) :
                    n=="Windshield" ? new Color(.42f,.39f,.33f) :
                    n=="Striker" ? new Color(.03f,.027f,.02f) :
                    n=="Band" ? new Color(.87f,.49f,.11f) : new Color(.62f,.014f,.008f);
                var mat = new Material(paper) { color = rgb.gamma };
                mat.SetFloat("_Metallic", n=="Windshield" || n=="Striker" || n=="Band" ? .76f : 0);
                if(n=="Pack" || n=="Lid")
                {
                    mat.color=Color.white;
                    mat.SetTexture("_BaseMap",Resources.Load<Texture2D>("PackPhoto"));
                    mat.SetFloat("_Smoothness",.28f);
                }
                finishes.Add(mat);
                r.sharedMaterial = mat;
            }
            holder.gameObject.SetActive(false);
            return holder;
        }

        public RatSmoke(Animator model)
        {
            var bones = model.GetComponentsInChildren<Transform>(true);
            mouth = System.Array.Find(bones, b => b.name == "SocketMouth");
            head = System.Array.Find(bones, b => b.name == "Head");
            prop = new GameObject("Small Cig").transform;
            prop.SetParent(model.transform.parent, false);
            paper = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(1,.96f,.86f) };
            filter = new Material(paper) { color = new Color(.86f,.46f,.16f) };
            coal = new Material(paper);
            coal.EnableKeyword("_EMISSION");
            coal.SetColor("_EmissionColor", new Color(4,.42f,.02f));
            Segment(filter, .0f, .13f, .065f);
            Segment(paper, .13f, .46f, .064f);
            var rim=new Material(paper) { color=new Color(.93f,.68f,.29f) };
            rim.SetFloat("_Metallic",.65f);
            finishes.Add(rim);
            Segment(rim,.116f,.122f,.066f);
            Segment(rim,.133f,.137f,.065f);
            var leaf=new Material(paper) { color=new Color(.27f,.115f,.038f) };
            finishes.Add(leaf);
            Segment(leaf,.46f,.464f,.061f);
            ember = Segment(coal, .46f, .505f, .074f);
            prop.gameObject.SetActive(false);

            player = model.transform.parent;
            left = new SocketArm(bones,"L");
            right = new SocketArm(bones,"R");
            rightSign = Mathf.Sign(Vector3.Dot(player.right,right.palm.position-left.palm.position));
            skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            grip = skin.sharedMesh.GetBlendShapeIndex("Grip");
            pinch = skin.sharedMesh.GetBlendShapeIndex("Pinch");
            cradle = skin.sharedMesh.GetBlendShapeIndex("Cradle");
            pack = HandProp("packet");
            fire = HandProp("lighter");
            lid = pack.GetChild(0).Find("Lid");
            lidRest = lid.localRotation;
            hinge=Quaternion.Inverse(lid.rotation)*player.right;
            var asset=pack.GetChild(0);
            int count=0;
            foreach(var child in asset.GetComponentsInChildren<Transform>(true))
                if(child.name.StartsWith("Cylinder")) filters[count++]=child;
            RatPackHud.Arrange(filters,asset,pack,count);
            picked=filters.OrderByDescending(v=>Vector3.Dot(v.position-pack.position,player.right*rightSign+player.forward*.5f)).First();
            int index=System.Array.IndexOf(filters,picked);
            filters[index]=filters[0];
            filters[0]=picked;
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Ignition";
            glow.GetComponent<Collider>().enabled = false;
            Object.Destroy(glow.GetComponent<Collider>());
            glow.GetComponent<Renderer>().sharedMaterial = coal;
            var flameMesh=glow.GetComponent<MeshFilter>().mesh;
            var points=flameMesh.vertices;
            for(int i=0;i<points.Length;i++)
            {
                float h=points[i].y+.5f;
                float radius=1.2f-h*h;
                points[i].x=points[i].x*radius+.14f*h*h;
                points[i].z*=radius;
            }
            flameMesh.vertices=points;
            flameMesh.RecalculateNormals();
            flameMesh.RecalculateBounds();
            flame = glow.transform;
            flame.SetParent(fire,false);
            flame.localPosition = Vector3.up*.227f;
            haze = CombatArt.Paint(Motif.Mist);
            smoke = new GameObject("Cigarette smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(model.transform.parent, false);
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = haze;
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.playOnAwake = false;
            var emission = smoke.emission;
            emission.enabled = false;
            var shape = smoke.shape;
            shape.enabled = false;
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0,.18f,1,1));
            var fade = smoke.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new [] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new [] { new GradientAlphaKey(1,0), new GradientAlphaKey(0,1) });
            fade.enabled = true;
            fade.color = gradient;
            smoke.Play();
        }

        Transform Segment(Material material, float from, float to, float width)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.transform.SetParent(prop, false);
            go.transform.localRotation = Quaternion.Euler(90,0,0);
            go.transform.localScale = new Vector3(width,(to-from)*.5f,width);
            go.transform.localPosition = Vector3.forward * ((from+to)*.5f);
            return go.transform;
        }

        static float Ramp(float t,float start,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        void Fingers(int index,float amount)
        {
            if (index>=0) skin.SetBlendShapeWeight(index,100*amount);
        }

        internal const float FirstStrike=.79f, SecondStrike=1f;
        internal static bool Clicked(float previous,float current,float strike)
        {
            float threshold=RatNicotine.LightDuration-strike;
            return current>0 && current<=threshold && (previous>threshold || previous==0);
        }

        static float Flick(float age)
        {
            return age<0 || age>.112f?0:Mathf.Sin(Mathf.PI*age/.112f);
        }

        public void Show(float drag, float exhale, float nicotine, float rush, float channel,int packCount,bool hidden,float held)
        {
            float q = drag>0 ? Mathf.Min(2.8f,(1.8f-drag)*3) : exhale>0 ? 2.8f+(1-exhale)*2.4f : 8;
            float elapsed=RatNicotine.LightDuration-drag;
            float flick=drag>0?Flick(elapsed-FirstStrike)+Flick(elapsed-SecondStrike):0;
            float hold = Ramp(q,0,.36f)*(1-Ramp(q,1.65f,2.18f));
            float grab = Ramp(q,.16f,.73f)*(1-Ramp(q,1.91f,2.13f));
            float strike = Ramp(q,1.74f,2.56f)*(1-Ramp(q,2.91f,3.57f));
            float draw=Ramp(q,.82f,1.37f);
            float transfer = Ramp(q,1.25f,1.79f);
            Fingers(grip,Mathf.Max(hold,held));
            Fingers(cradle,grab);
            Fingers(pinch,Mathf.Max(strike,drag+channel>0?0:.48f));
            bool lighting = q>1.92f && q<3.55f;
            bool visible=!hidden && (drag<=0 || q>=.82f || rush>0 || channel>0);
            if (pack.gameObject.activeSelf != (hold>.01f)) pack.gameObject.SetActive(hold>.01f);
            if (fire.gameObject.activeSelf != lighting) fire.gameObject.SetActive(lighting);
            if (prop.gameObject.activeSelf != visible) prop.gameObject.SetActive(visible);

            float t = Time.time;
            var up = Vector3.up;
            var f = player.forward;
            var side = player.right * rightSign;
            var lip = mouth.position;
            var packet = head.position - side*.20f - up*.54f + f*.576f;
            float tuck=Ramp(q,1.38f,2.18f);
            float relax=1-Ramp(q,3.04f,3.66f);
            if (hold>0 || tuck*relax>0)
            {
                var stash=head.position-side*.41f-up*.96f+f*.20f;
                var palm=Vector3.Lerp(packet-up*.143f-f*.015f-side*.168f,stash,tuck);
                left.Reach(palm,-side-up,Vector3.Lerp(f+up*.65f+side*.26f,f-up*1.7f,tuck),Mathf.Max(hold,tuck*relax));
                pack.SetPositionAndRotation(left.palm.position+up*.143f+f*.015f+side*.168f,
                    player.rotation*Quaternion.Euler(-8,12*rightSign,-4*rightSign));
                pack.localScale=Vector3.one*Ramp(q,0,.24f)*(1-Ramp(q,1.76f,2.17f));
                float open=Ramp(q,.55f,.79f)*(1-Ramp(q,1.42f,1.71f));
                lid.localRotation=lidRest*Quaternion.AngleAxis(-116*open,hinge);
                for(int i=0;i<filters.Length;i++)
                {
                    bool full=i<packCount && (i>0 || q<.82f);
                    if(filters[i].gameObject.activeSelf!=full) filters[i].gameObject.SetActive(full);
                }
            }
            var filterTop=picked.position+pack.up*.041f;
            var drawPoint=filterTop+pack.up*(.38f*draw);
            var carry=Vector3.Lerp(drawPoint,lip,transfer)+side*(.14f*Mathf.Sin(Mathf.PI*transfer));
            if (grab+strike>0)
            {
                var pick=carry+side*.075f+f*.043f-up*.04f;
                var light=lip+side*.17f-up*(.388f+.041f*flick)+f*(.315f-.025f*flick);
                right.Reach(Vector3.Lerp(pick,light,strike),side-up,f+up*.5f,Mathf.Clamp01(grab+strike));
            }
            if (lighting)
            {
                fire.SetPositionAndRotation(right.palm.position+up*.026f,player.rotation*Quaternion.Euler(14*flick,0,-7*flick));
                fire.localScale = Vector3.one*Ramp(q,1.94f,2.21f)*(1-Ramp(q,3.29f,3.55f));
                flame.gameObject.SetActive(exhale>0 && q<3.04f);
                flame.localScale = new Vector3(.05f,.116f+.026f*Mathf.Sin(t*46),.056f);
            }
            if (!visible)
            {
                duration=0;
                skin.GetPropertyBlock(lightingBlock);
                lightingBlock.SetVector(Glow,Vector4.zero);
                skin.SetPropertyBlock(lightingBlock);
                return;
            }
            if (nicotine<=0) duration=0;
            duration=Mathf.Max(duration,nicotine);
            float length = duration>0 ? .32f+.68f*nicotine/duration : 1;
            var forward = (lip-head.position).normalized;
            var direction = (forward+side*.19f-up*(.14f+.035f*Mathf.Sin(t*5))).normalized;
            float hand = 1-transfer;
            direction = Vector3.Slerp(direction,Vector3.Slerp(-pack.up,f,transfer),hand);
            float contact = Ramp(q,2.24f,2.56f)*(1-Ramp(q,2.9f,3.23f));
            if (contact>0)
            {
                var delta = fire.TransformPoint(up*.264f)-lip;
                direction = Vector3.Slerp(direction,delta.normalized,contact);
                length = Mathf.Lerp(length,delta.magnitude/.482f,contact);
            }
            var origin = hand>0 ? carry : lip;
            if(hand>0) length=Mathf.Lerp(.18f,1,draw);
            if(drag<=0 && channel<=0)
            {
                float toPaw=1-Ramp(exhale,.05f,.43f);
                origin=Vector3.Lerp(origin,left.palm.position-side*.045f+up*.042f,toPaw);
                direction=Vector3.Slerp(direction,(f*.45f-side*.93f+up*.29f).normalized,toPaw);
            }
            float width=1;
            if (channel>0)
            {
                float progress = 1-channel*.5f;
                float absorb = Mathf.Clamp01((progress-.44f)/.56f);
                float remaining = 1-progress;
                direction = Quaternion.AngleAxis(40*remaining,up)*f;
                origin = player.position+direction*(1+14*Mathf.Pow(remaining,4))+up*(1.99f+8*Mathf.Pow(remaining,3));
                direction = Vector3.RotateTowards(direction,up,.55f+.41f*remaining,0);
                width = 31*(1-Mathf.Pow(absorb,6));
                length = 46*(1-absorb*absorb);
            }
            prop.SetPositionAndRotation(origin,Quaternion.LookRotation(direction));
            prop.localScale = new Vector3(width,width,length);
            bool lit = channel>0 || nicotine>0 || rush>0 || exhale>0 && q<3.04f;
            ember.gameObject.SetActive(lit);
            coal.color = new Color(1,.42f+.24f*Mathf.Sin(t*47),.03f);
            if (rush>0 && t>=nextSpark)
            {
                nextSpark=t+.048f;
                var orbit = new Vector3(Mathf.Sin(t*28),0,Mathf.Cos(t*28));
                Puff(player.position+up*.67f+orbit*.61f,up*1.7f+orbit,.32f,new Color(1,.32f,.025f,.95f),.48f);
            }
            if(!lit)
            {
                skin.GetPropertyBlock(lightingBlock);
                lightingBlock.SetVector(Glow,Vector4.zero);
                skin.SetPropertyBlock(lightingBlock);
                return;
            }
            if(t<nextPuff) return;
            bool breath = exhale>0 && exhale<.71f;
            nextPuff=t+(breath ? .034f : .048f);
            var tip=ember.position;
            float intensity=channel>0?3:lighting?1.2f:.14f;
            skin.GetPropertyBlock(lightingBlock);
            lightingBlock.SetVector(Glow,new Vector4(tip.x,tip.y,tip.z,intensity*(1+.13f*Mathf.Sin(t*43))));
            skin.SetPropertyBlock(lightingBlock);
            Puff(tip,new Vector3(.18f*Mathf.Sin(t*9),.86f,.14f*Mathf.Cos(t*6)),
                channel>0 ? 2.8f : .54f,new Color(.83f,.86f,.92f,.56f));
            Puff(tip,up*.22f,channel>0 ? 3 : .29f,new Color(1,.39f,.08f,.85f),.22f);
            if (!breath) return;
            float radius=(.71f-exhale)*4;
            for(int i=0;i<4;i++)
            {
                var ray=Quaternion.AngleAxis((i-1.5f)*18,up)*f;
                Puff(lip+(ray-up*.38f)*radius,ray+up*.76f,.4f+radius*.68f,new Color(.88f,.86f,.83f,.45f));
            }
        }
        void Puff(Vector3 origin, Vector3 velocity, float size, Color color, float life = 1)
        {
            smoke.Emit(new ParticleSystem.EmitParams {
                position = origin, velocity = velocity, startSize = size,
                startLifetime = life, startColor = color
            }, 1);
        }

        public void Dispose()
        {
            if(skin) skin.SetPropertyBlock(null);
            if (pack) Object.Destroy(pack.gameObject);
            if(flame) Object.Destroy(flame.GetComponent<MeshFilter>().sharedMesh);
            if (fire) Object.Destroy(fire.gameObject);
            foreach (var mat in finishes) Object.Destroy(mat);
            if (prop) Object.Destroy(prop.gameObject);
            if (smoke) Object.Destroy(smoke.gameObject);
            Object.Destroy(filter);
            Object.Destroy(paper);
            Object.Destroy(coal);
            Object.Destroy(haze);
        }
    }
}
