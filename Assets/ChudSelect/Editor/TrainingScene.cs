using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace ChudSelect.Editor
{
    static class TrainingScene
    {
        internal const string Path = "Assets/ChudSelect/Scenes/RatTraining.unity";
        static Material Paint(string name, Color color, bool coat = false)
        {
            string path = "Assets/ChudSelect/Art/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find(coat ? "ChudSelect/Coat" : "Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            if (!coat) mat.SetFloat("_Smoothness", .24f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Swatch(string name, string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return Paint(name, c);
        }

        static GameObject Shape(Transform parent, PrimitiveType type, Material mat, Vector3 position, Vector3 scale, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = mat.name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Yard(TrainingPlayer player)
        {
            var yard = new GameObject("Breakwater • practice deck").transform;
            var iron = Swatch("Deep teal","203846");
            var deck = Swatch("Slate","597682");
            var mint = Swatch("Sea glass","6FE3C6");
            var chalk = Swatch("Ivory","FFE6B4");
            var red = Swatch("Vermilion","F45837");
            var gold = Swatch("Ochre","F8AE49");
            var sea = Swatch("Lagoon","258592");
            var rock = Swatch("Basalt","345462");
            const PrimitiveType box = PrimitiveType.Cube, disc = PrimitiveType.Cylinder;
            Shape(yard, box, sea, new Vector3(0,-2,0), new Vector3(400,.2f,400));
            Shape(yard, disc, iron, Vector3.down, new Vector3(45,.98f,45));
            Shape(yard, disc, deck, Vector3.down*.1f, new Vector3(44,.1f,44));
            // Continuous collision plane beneath the painted deck.
            var floor = yard.gameObject.AddComponent<BoxCollider>();
            floor.center = Vector3.down*.25f;
            floor.size = new Vector3(45,.5f,45);
            for (int i=0; i<48; i++)
            {
                var rot = Quaternion.Euler(0,7.5f*i,0);
                var dir = rot * Vector3.forward;
                Shape(yard,box,i%3==0 ? mint : iron, dir*20.8f + Vector3.up*.005f,
                    new Vector3(.16f,.01f,i%3==0 ? 1.7f : .75f)).transform.rotation = rot;
                Shape(yard,box,mint,dir*8 + Vector3.up*.004f,new Vector3(.99f,.008f,.065f)).transform.rotation=rot;
                if (i%6==3)
                {
                    var post = dir*22;
                    Shape(yard,box,iron,post+Vector3.up*2,new Vector3(.32f,4,.32f));
                    Shape(yard,box,gold,post+Vector3.up*4,new Vector3(.4f,.3f,.4f));
                    Shape(yard,box,i%12==3 ? red : mint,post+Vector3.up*2.55f+rot*Vector3.right*.72f,
                        new Vector3(1.15f,2.25f,.06f)).transform.rotation=rot;
                }
                float height = 4 + 11*Mathf.Pow(Mathf.Sin(i*2.17f),4);
                var cliff=Shape(yard,box,i%2==0 ? rock : iron,dir*(49+i%5*6),new Vector3(10,height*2,12));
                cliff.transform.rotation=Quaternion.Euler(i%4*5,i*31,9);
            }
            var target = player.dummy = new GameObject("Practice target").transform;
            target.position = new Vector3(0,1,5);
            Shape(target,disc,iron,new Vector3(0,-.91f,0),new Vector3(1.6f,.09f,1.6f));
            Shape(target,disc,gold,new Vector3(0,-.46f,0),new Vector3(.32f,.42f,.32f));
            for(int i=0;i<5;i++)
            {
                float d=1.6f-i*.31f;
                Shape(target,disc,i==0 ? iron : i%2==0 ? red : chalk,new Vector3(0,.35f,-i*.04f),
                    new Vector3(d,.14f,d),i==0).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            var sun = new GameObject("Afternoon sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(43,-38,0);
            sun.color = new Color(1,.91f,.78f);
            sun.intensity=1.65f;
            sun.shadows=LightShadows.Soft;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.68f,.81f,.95f);
            RenderSettings.ambientEquatorColor=new Color(.55f,.63f,.67f);
            RenderSettings.ambientGroundColor=new Color(.42f,.34f,.32f);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=16;
            RenderSettings.fogEndDistance=85;
            RenderSettings.fogColor=new Color(.68f,.85f,.9f);
            var cam=player.view=new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane=.06f;
            cam.fieldOfView=55;
            cam.transform.rotation=Quaternion.Euler(17,0,0);
            cam.transform.position=Vector3.up*1.35f-cam.transform.forward*TrainingPlayer.DefaultZoom;
        }

        static void Daniel(TrainingPlayer player)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(RatImport.File);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(asset, player.transform);
            player.model = rig.GetComponent<Animator>();
            player.model.applyRootMotion=false;
            var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen=true;
            var mesh=skin.sharedMesh;
            var mats=skin.sharedMaterials;
            var clips=player.clips=AssetDatabase.LoadAllAssetsAtPath(RatImport.File).OfType<AnimationClip>()
                .Where(c=>!c.name.StartsWith("__preview__") && c.name.Contains("RAT_")).ToArray();
            Debug.Log($"Rat audit {skin.bounds} bones {skin.bones.Length} vertices {mesh.vertexCount} materials " +
                string.Join(", ",mats.Select(m=>m.name))+" clips "+string.Join(", ",clips.Select(c=>c.name+" loop="+c.isLooping)));
            if (skin.bounds.center.z>0) rig.transform.Rotate(0,180,0,Space.World);
            var palette = new [] { Color.white,Color.white,new Color(.335f,.136f,.091f),new Color(.25f,.092f,.067f),
                new Color(.42f,.176f,.115f),new Color(.064f,.034f,.024f),new Color(.174f,.086f,.037f),new Color(.29f,.145f,.053f) };
            for (int i=0;i<mats.Length;i++)
            {
                var key=mats[i].name;
                int index=key.StartsWith("Fur") ? 5 : key.StartsWith("Ring") ? 2 : key.StartsWith("Facial") ? 1 : 0;
                if (index>=2 && int.TryParse(key.Split('.').Last(),out int variation)) index+=variation%3;
                var mat=mats[i]=Paint("Daniel "+key,palette[index].gamma,true);
                mat.SetFloat("_Paint",index<2 ? 1 : 0);
                if (index==1) mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(RatImport.Folder+"face_rat.png"));
            }
            skin.sharedMaterials=mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.model);
            Debug.Log($"Daniel ready {skin.bounds} tail {rig.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("RatTail"))} " +
                $"uv {mesh.HasVertexAttribute(VertexAttribute.TexCoord0)} paint {mesh.HasVertexAttribute(VertexAttribute.Color)}");
        }

        [MenuItem("Chud Select/Create training scene")]
        internal static void Build()
        {
            if (File.Exists(Path)) { Debug.LogWarning("Training scene already exists. Preserving edits."); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty) return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var p=new GameObject("Daniel • player").AddComponent<TrainingPlayer>();
            var cc=p.GetComponent<CharacterController>();
            cc.height=1.65f;
            cc.radius=.77f;
            cc.center=Vector3.up*.825f;
            cc.skinWidth=.025f;
            cc.minMoveDistance=0;
            Yard(p);
            Daniel(p);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Path)) throw new IOException(Path);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(Vector3.up,Quaternion.Euler(20,-32,0),5);
            Debug.Log("Training scene saved");
        }
    }
}
