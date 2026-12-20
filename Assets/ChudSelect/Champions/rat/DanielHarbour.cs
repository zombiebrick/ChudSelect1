using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    [DefaultExecutionOrder(450)]
    public sealed class DanielHarbour : MonoBehaviour
    {
        const string Path = "DanielHarbour/";
        TrainingPlayer player;
        GameObject quay;
        Transform effigy, carry, upper, palm;
        LineRenderer[] ribbons;
        Material hone,steel,copper,wrap;
        readonly DanielCamera chase=new DanielCamera();
        readonly List<Material> finishes = new List<Material>();
        Shader brine;
        Texture salt;
        ReedBeds reeds;
        HarbourLook look;
        Atmosphere atmosphere;
        CourtParticles ambient;
        RatAccents accents;
        Material ground, masonry, foliage, glow;
        float east=1;
        SkinnedMeshRenderer coat;
        Material[] savedCoat;
        Transform back, chest;

        void DressCourt()
        {
            var shell=Resources.Load<GameObject>(Path+"Fallow");
            var leaves=Resources.Load<Shader>(Path+"Bough");
            if(!shell || !leaves || !leaves.isSupported || !shell.transform.Find("FirstLight"))
            {
                Debug.LogWarning("Fallow resources missing. Retaining the previous quay.");
                return;
            }
            var court=Instantiate(shell,quay.transform,false).transform;
            var window=court.Find("Abbey00");
            if(window && window.GetComponent<MeshRenderer>().bounds.center.z<0)
                court.Rotate(0,180,0,Space.World);
            var lamp=court.Find("FirstLight");
            east=Sign(lamp.position.x);
            foreach (Transform old in quay.transform)
                if(old!=court && old.name!="Lagoon" && old.GetComponent<MeshRenderer>()) old.gameObject.SetActive(false);
            ground=Finish(4,Color.white);
            ground.SetTexture("_Moor",Resources.Load<Texture2D>(Path+"Moor"));
            ground.SetTexture("_Relief",Resources.Load<Texture2D>(Path+"Relief"));
            masonry=Finish(5,Color.white);
            glow=Finish(6,Color.white);
            var hills=Finish(7,Color.white);
            foliage=new Material(leaves);
            var fir=new Material(leaves);
            finishes.Add(foliage);
            finishes.Add(fir);
            fir.SetFloat("_Fir",1);
            foliage.SetTexture("_BaseMap",Resources.Load<Texture2D>(Path+"Autumn"));
            fir.SetTexture("_BaseMap",Resources.Load<Texture2D>(Path+"Fir"));
            foreach(var m in new[]{ground,masonry,foliage,glow,fir,hills})
                m.SetVector("_Lamp",lamp.position);
            foreach(var r in court.GetComponentsInChildren<MeshRenderer>())
            {
                string id=r.name;
                bool distant=id.StartsWith("Ridge") || id=="Minster" || id=="Priory";
                r.sharedMaterial=id=="Meadow"?ground:id=="Fireglass"?glow:
                    id.StartsWith("Canopy")?foliage:id.StartsWith("Fir0")?fir:distant?hills:masonry;
                r.shadowCastingMode=distant || r.sharedMaterial==fir || r.sharedMaterial==ground ||
                    r.sharedMaterial==glow ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            ambient=new CourtParticles(quay.transform,lamp);
        }

        void DressCoat()
        {
            var shader=Resources.Load<Shader>(Path+"Gust");
            coat=player.model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(!shader || !shader.isSupported || !coat) { Debug.LogWarning("Daniel Gust unavailable"); return; }
            savedCoat=coat.sharedMaterials;
            var slots=coat.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var source=slots[i];
                if(!source || source.shader.name!="ChudSelect/Coat") continue;
                var m=new Material(source) {shader=shader};
                slots[i]=m;
                finishes.Add(m);
            }
            coat.sharedMaterials=slots;
#if UNITY_EDITOR
            // The imported character deliberately has Read/Write off. Validate the actual
            // colour stream in the editor without cloning the skinned mesh at runtime.
            if(coat.sharedMesh.HasVertexAttribute(VertexAttribute.Color))
            {
                using var snapshot=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(coat.sharedMesh);
                using var colors=new Unity.Collections.NativeArray<Color32>(
                    snapshot[0].vertexCount,Unity.Collections.Allocator.Temp);
                snapshot[0].GetColors(colors);
                int tips=0;
                for(int i=0;i<colors.Length;i++) if(colors[i].a<245) tips++;
                if(tips<24000) Debug.LogWarning("Gust • imported coat tip alpha count is low: "+tips);
                else Debug.Log("Gust • imported movable coat tips "+tips);
            }
#endif
            Debug.Log("Daniel • "+slots[0].shader.name+" / "+coat.sharedMesh.vertexCount+" vertices / "+
                "vertex colours "+coat.sharedMesh.HasVertexAttribute(VertexAttribute.Color));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/ChudSelect/Scenes/RatTraining.unity") return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var pilot = root.GetComponentInChildren<TrainingPlayer>(true);
                if (!pilot || pilot.GetComponent<DanielHarbour>()) continue;
                pilot.gameObject.AddComponent<DanielHarbour>();
                return;
            }
        }

        Material Finish(int kind, Color tint)
        {
            var m = new Material(brine);
            m.SetTexture("_Patina",salt);
            m.SetColor("_Tint",tint);
            m.SetFloat("_Kind",kind);
            finishes.Add(m);
            return m;
        }

        void Start()
        {
            player=GetComponent<TrainingPlayer>();
            var yard=GameObject.Find("Breakwater • practice deck");
            var source=Resources.Load<GameObject>(Path+"LanternQuay");
            brine=Resources.Load<Shader>(Path+"Brine");
            salt=Resources.Load<Texture2D>(Path+"Patina");
            var grass=Resources.Load<Shader>(Path+"Sedge");
            if (!yard || !source || !brine || !brine.isSupported || !salt || !source.transform.Find("Effigy"))
            {
                Debug.LogWarning("Lantern Quay unavailable. Keeping the saved training deck.");
                return;
            }
            var stone=Finish(0,Color.white);
            var tide=Finish(1,Color.white);
            quay=Instantiate(source,yard.transform,false);
            effigy=quay.transform.Find("Effigy");
            foreach (var r in quay.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial=r.name=="Lagoon"?tide:stone;
                if (r.transform!=effigy) r.shadowCastingMode=ShadowCastingMode.Off;
            }
            // Keep the floor, target collider, scene references and target animation.
            foreach (var r in yard.GetComponentsInChildren<MeshRenderer>())
                if (!r.transform.IsChildOf(quay.transform)) r.enabled=false;
            foreach (var r in player.dummy.GetComponentsInChildren<MeshRenderer>()) r.enabled=false;
            effigy.SetParent(player.dummy,false);
            var fog=new Color(.49f,.58f,.62f);
            var sky=Resources.Load<Shader>(Path+"Squall");
            if(sky && sky.isSupported && !player.view.GetComponent<Skybox>())
            {
                var clouds=new Material(sky);
                clouds.SetTexture("_Patina",salt);
                finishes.Add(clouds);
                player.view.gameObject.AddComponent<Skybox>().material=clouds;
                player.view.clearFlags=CameraClearFlags.Skybox;
            }
            player.view.backgroundColor=fog;
            RenderSettings.fogColor=fog;
            RenderSettings.fogStartDistance=14;
            RenderSettings.fogEndDistance=93;
            DressCourt();
            look=new HarbourLook(player,ground?ground:stone,east);
            if (grass && grass.isSupported) reeds=new ReedBeds(quay.transform,grass,east);
            DressCoat();
            atmosphere=new Atmosphere(player.view);
            accents=new RatAccents(player,east);
            var bones=player.model.GetComponentsInChildren<Transform>(true);
            back=System.Array.Find(bones,b=>b.name=="Spine0");
            chest=System.Array.Find(bones,b=>b.name=="Spine2");
            upper=System.Array.Find(bones,b=>b.name=="ForeR");
            palm=System.Array.Find(bones,b=>b.name=="SocketPalmR");
            BindSwing();
        }

        void BindSwing()
        {
            carry=transform.Find("CheeseProp • carry");
            var arcs=new List<LineRenderer>();
            foreach(Transform child in transform)
                if(child.name=="Swing • arc" && child.TryGetComponent<LineRenderer>(out var line))
                    arcs.Add(line);
            ribbons=arcs.ToArray();
            if(!hone)
            {
                var shader=Resources.Load<Shader>(Path+"Hone");
                if(shader) { hone=new Material(shader); finishes.Add(hone); }
            }
            if(hone && ribbons.Length==3) ribbons[0].sharedMaterial=hone;
            if(!carry) return;
            if(!steel) steel=Finish(2,new Color(.43f,.51f,.54f));
            if(!copper) copper=Finish(2,new Color(.66f,.39f,.16f));
            if(!wrap) wrap=Finish(3,new Color(.29f,.095f,.063f));
            foreach (var r in carry.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterial=r.name.StartsWith("Ice")?steel:
                    r.name.StartsWith("Ink") || r.name.StartsWith("Wine")?wrap:copper;
        }

        void LateUpdate()
        {
            if(!player || player.Kit==null) return;
            var kit=player.Kit;
            look?.Sample(kit);
            reeds?.Sample(kit,transform.position);
            ambient?.Sample(player);
            if(!player.isActiveAndEnabled) return;
            accents?.Sample();
            chase.Apply(player);
            if(ground)
            {
                Vector4 pos=transform.position;
                ground.SetVector("_Actor",pos);
                ground.SetVector("_Target",player.dummy.position);
                masonry.SetVector("_Actor",pos);
                glow.SetVector("_Actor",pos);
                foliage.SetVector("_Actor",pos);
            }
            if(player.HoldingImpact || ribbons==null) return;
            if(!carry) { BindSwing(); return; }
            if(back && chest && palm && carry.gameObject.activeSelf)
            {
                // Sample after SwingMotion resets the transform. Fade clearance to zero in hand.
                var axis=(chest.position-back.position).normalized;
                var outwards=Vector3.Cross(transform.right,axis).normalized;
                if(Vector3.Dot(outwards,Vector3.up-transform.forward)<0) outwards=-outwards;
                float stow=SmoothStep(0,1,InverseLerp(.12f,.74f,Vector3.Distance(palm.position,carry.position)));
                float height=Vector3.Dot(carry.position-back.position,outwards);
                carry.position+=outwards*(Clamp(.682f-height,0,.172f)*stow);
            }
            if(ribbons.Length!=3 || !ribbons[0] || !ribbons[0].enabled || !carry.gameObject.activeSelf) return;
            float t=Clamp01((1-kit.Whip/kit.Period-.14f)/.86f);
            int d=player.SwingDirection;
            if(d<0) return;
            // Reorient the sampled shoulder and cosmetic together. Keep the solver's
            // segment lengths, carry transition and the four nonrepeating directions.
            float signX=d==0 || d==3?1:-1;
            float signY=d==0 || d==1?1:-1;
            float tilt=Atan2(signY*.44f,signX)*Rad2Deg;
            float weight=SmoothStep(0,1,t*7)*(1-SmoothStep(0,1,(t-.78f)/.22f));
            if(upper && palm)
            {
                var rot=Quaternion.AngleAxis(DeltaAngle(90*d,tilt)*weight,transform.forward);
                var offset=carry.position-palm.position;
                upper.rotation=rot*upper.rotation;
                carry.SetPositionAndRotation(palm.position+rot*offset,rot*carry.rotation);
            }
            float head=SmoothStep(0,1,t/.42f);
            float tail=SmoothStep(0,1,(t-.54f)/.46f);
            float fade=Sin(PI*t);
            for(int k=0;k<3;k++)
            {
                var line=ribbons[k];
                if(hone && k>0) { line.enabled=false; continue; }
                line.widthMultiplier=Max(0,fade)*(k==0?.47f:k==1?.115f:.055f);
                line.startColor=k==0?(kit.Lit?new Color(.95f,.18f,.04f):new Color(.17f,.59f,.67f)):new Color(.89f,.33f,.09f);
                line.endColor=k==0?new Color(.95f,.89f,.73f):new Color(1,.62f,.26f);
                if(hone)
                {
                    line.widthMultiplier=1.17f*(.5f+.5f*fade);
                    line.startColor=kit.Lit?new Color(1,.11f,.018f,fade):new Color(.17f,.41f,.51f,fade);
                    line.endColor=new Color(1,.65f,.3f,fade);
                }
                float radius=6.25f-.17f*k;
                for(int j=0;j<line.positionCount;j++)
                {
                    float a=(2*Lerp(tail,head,j/(line.positionCount-1f))-1)*1.345f;
                    float u=Sin(a);
                    var p=new Vector3(signX*radius*u,1.34f+signY*1.09f*u+.18f*Cos(2*a)+.088f*k,
                                      radius*Cos(a));
                    line.SetPosition(j,transform.TransformPoint(p));
                }
            }
        }

        void OnDestroy()
        {
            if(coat && savedCoat!=null) coat.sharedMaterials=savedCoat;
            atmosphere?.Dispose();
            ambient?.Dispose();
            accents?.Dispose();
            look?.Dispose();
            reeds?.Dispose();
            foreach(var m in finishes) if(m) Destroy(m);
            if(effigy) Destroy(effigy.gameObject);
            if(quay) Destroy(quay);
        }
    }
}
