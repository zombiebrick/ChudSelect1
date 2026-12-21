using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChudSelect.Frontend
{
    // Keep the training scene's sun, moving cloud sky, mist pass and camera grade.
    // Only replace the practice deck visuals during the match.
    [DefaultExecutionOrder(750)]
    public sealed class AramDistrict : MonoBehaviour
    {
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly Material[] materials = new Material[14];
        readonly List<Shopkeeper> keepers = new List<Shopkeeper>(2);
        Vector3 localPlayer;
        Camera lens;
        Transform yard;
        int yardCount = -1;
        float far;
        static readonly int Actor = Shader.PropertyToID("_Actor");

        public static AramDistrict Build(Transform parent, Camera camera)
        {
            var prefab = Resources.Load<GameObject>("Aram/Parish");
            var stone = Resources.Load<Shader>("Aram/ParishStone");
            var leaves = Resources.Load<Shader>("Aram/Thicket");
            if (!prefab || !stone || !leaves)
                throw new System.InvalidOperationException("Missing ARAM Parish art or shaders.");
            var parish = Instantiate(prefab, parent, false);
            var district = parish.AddComponent<AramDistrict>();
            district.Dress(camera, stone, leaves);
            return district;
        }

        void Dress(Camera camera, Shader stone, Shader leaves)
        {
            lens = camera;
            far = lens.farClipPlane;
            lens.farClipPlane = Mathf.Max(260, far);
            yard = GameObject.Find("Breakwater • practice deck")?.transform;
            LateUpdate();
            // FBX conversion can rotate the authored +Y axis to -Z.
            var city = transform.Find("Brick").GetComponent<MeshRenderer>();
            if (city.bounds.center.z < 0) transform.Rotate(0,180,0,Space.World);
            var salt = Resources.Load<Texture2D>("DanielHarbour/Patina");
            for (int k = 0; k < materials.Length; k++)
            {
                if (k==6) continue;
                var mat = materials[k] = new Material(stone);
                mat.SetFloat("_Kind", k);
                mat.SetTexture("_Patina", salt);
            }
            materials[1].SetTexture("_Moor",Resources.Load<Texture2D>("DanielHarbour/Moor"));
            materials[1].SetTexture("_Relief",Resources.Load<Texture2D>("DanielHarbour/Relief"));
            foreach(string layer in new[]{"Grass","Path","Slabs","Bank"})
                materials[1].SetTexture("_"+layer,Resources.Load<Texture2D>("Aram/Floor/"+layer));
            foreach(string ware in new[]{"Glass","Jar","Binding","Pages","Brocade"})
                materials[10].SetTexture("_"+ware,Resources.Load<Texture2D>("Aram/Wares/"+ware));
            var canopy = materials[6] = new Material(leaves);
            canopy.SetTexture("_BaseMap", Resources.Load<Texture2D>("DanielHarbour/Autumn"));
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                string id = r.name;
                int k = id=="Arcade" || id=="Porch" || id=="Cathedral" || id=="Transept" ||
                    id.StartsWith("Scarp") || id.StartsWith("Belfry") || id.StartsWith("Chimneys") ? 7 :
                    id.StartsWith("Yew") || id.StartsWith("Hazel") || id=="Branchlets" ? 8 :
                    id.StartsWith("Underleaf") || id.StartsWith("Ferns") ? 9 :
                    id=="Toadstool" || id=="RuinShop" ? 10 :
                    id.StartsWith("Glen") || id.StartsWith("Escarpment") || id.StartsWith("Fells") ||
                    id.StartsWith("Banks") || id=="FungalBank" || id=="Cirque" ? 11 :
                    id.StartsWith("Terrace") || id.StartsWith("Cottages") || id.StartsWith("Wynd") ? 12 :
                    id == "Paving" ? 1 : id == "Brick" ? 2 : id == "Slate" ? 3 :
                    id.StartsWith("Sash") ? 4 : id == "Fireglass" ? 5 : id.StartsWith("Canopy") ? 6 : 0;
                r.sharedMaterial = materials[k];
                if (k == 1 || k == 4 || k == 5 || k == 9 || id.StartsWith("Fells") ||
                    id.StartsWith("Escarpment") || id == "Cirque" || id == "Cathedral" || id == "Transept")
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.name!="AshKeeper" && r.name!="MossKeeper") continue;
                r.sharedMaterial = materials[r.name=="AshKeeper"?13:0];
                keepers.Add(new Shopkeeper(r, r.name=="MossKeeper"));
            }
            if (keepers.Count!=2)
                Debug.LogWarning("ARAM • Parish merchant morphs were not imported");
            Focus(camera.transform.position + camera.transform.forward * 9f);
        }

        public void Sentry(BattlePlayer player,BattlePlayer target)
        {
            float distance=Vector2.Distance(new Vector2(player.X,player.Z),new Vector2(target.X,target.Z));
            materials[1].SetVector("_Threat",new Vector4(target.X,target.Z,Mathf.InverseLerp(32,19,distance),0));
        }

        public void Focus(Vector3 position)
        {
            localPlayer = position;
            foreach (var mat in materials) mat.SetVector(Actor, position);
        }

        // DanielHarbour.Start may run AFTER MatchEntry restores the scene roots and
        // spawns this district. Catch the late LanternQuay hierarchy before rendering.
        void LateUpdate()
        {
            foreach (var keeper in keepers) keeper.Pose(localPlayer);
            if (!yard || yardCount == yard.childCount) return;
            yardCount = yard.childCount;
            foreach (var r in yard.GetComponentsInChildren<Renderer>(true))
            {
                if (r.forceRenderingOff) continue;
                hidden.Add(r);
                r.forceRenderingOff = true;
            }
        }

        // One connected skin per shop. The three Blender keys animate clothing,
        // arms and neck without sharing any combat or network state.
        sealed class Shopkeeper
        {
            readonly SkinnedMeshRenderer skin;
            readonly int breath, hand, head;
            readonly Vector3 counter;
            readonly bool mushroom;
            float previous = -100;
            bool near;

            public Shopkeeper(SkinnedMeshRenderer renderer, bool wild)
            {
                skin = renderer;
                mushroom = wild;
                counter = new Vector3(5,0,100)*(wild?-1:1);
                int Find(string name)
                {
                    var mesh=skin.sharedMesh;
                    for (int i=0;i<mesh.blendShapeCount;i++)
                        if (mesh.GetBlendShapeName(i).EndsWith(name,System.StringComparison.Ordinal)) return i;
                    return -1;
                }
                breath=Find("Inhale");
                hand=Find("Offer");
                head=Find("Nod");
                if (breath<0 || hand<0 || head<0)
                    Debug.LogWarning("ARAM • missing merchant key on "+skin.name);
            }

            public void Pose(Vector3 actor)
            {
                float time=Time.unscaledTime;
                bool visiting=(actor-counter).sqrMagnitude < 81;
                if (visiting && !near) previous=time;
                near=visiting;
                float age=time-previous;
                float ease=Mathf.SmoothStep(0,1,age/.46f)*(1-Mathf.SmoothStep(0,1,(age-1.36f)/.81f));
                float cycle=time*(mushroom?2.55f:1.74f);
                if (breath>=0) skin.SetBlendShapeWeight(breath,50+47*Mathf.Sin(cycle));
                if (hand>=0) skin.SetBlendShapeWeight(hand,
                    Mathf.Lerp(8+7*Mathf.Sin(cycle*.72f),80+19*Mathf.Sin(age*10.5f),ease));
                if (head>=0) skin.SetBlendShapeWeight(head,
                    Mathf.Lerp(17+15*Mathf.Sin(cycle*.55f),48-45*Mathf.Cos(age*7),ease));
            }
        }

        void OnDisable()
        {
            if (lens) lens.farClipPlane = far;
            foreach (var r in hidden) if (r) r.forceRenderingOff = false;
            hidden.Clear();
        }

        void OnDestroy()
        {
            foreach (var mat in materials) if (mat) Destroy(mat);
        }
    }
}
