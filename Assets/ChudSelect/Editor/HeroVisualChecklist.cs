using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChudSelect.Editor
{
    // Read-only inspection. Open the window at any time, then rescan during
    // a match to include runtime-only materials, cameras and skinned rigs.
    sealed class HeroVisualChecklist : EditorWindow
    {
        const string Root="Assets/ChudSelect/";
        const string Art="Frontend/Match/Resources/CombatArt/";
        const string Coat="Art/Rat/Coat.shader";
        const string Ben="Champions/burger/Resources/Ben/";
        const string Sloan="Champions/pickle/Resources/";
        const string Crab="Champions/crab/Resources/Kacper/";
        const string Kaiser="Champions/kaiser/Resources/Kaiser/";

        sealed class Hero
        {
            public readonly string name,id,component,focus;
            public readonly string[] assets;
            public Hero(string name,string id,string component,string focus,params string[] assets)
            {
                this.name=name;this.id=id;this.component=component;this.focus=focus;this.assets=assets.Concat(new[]{Art+"Brushwork.png",Art+"Conditions.png",
                    "Frontend/Match/Resources/CrickDivinityFX.shader"}).ToArray();
            }
        }

        static readonly Hero[] Heroes={
            new Hero("Daniel","rat","TrainingPlayer","Check the muzzle and fur in profile, tail clearance during sprint, cigarette grip and pack handoff.",
                "Art/Rat/Daniel.fbx","Frontend/Match/Resources/ClashGnash.bytes",Coat,"Art/Rat/face_rat.png"),
            new Hero("Ben","burger","BenView","Check both Face.png expressions, low walk, roll, jump landing, two-hand Tommy grip, heavy recoil, Chud face reset, bell lock and transparent inset, Spaceglider return.",
                Art+"Relics.bytes",Ben+"Tailored.fbx",Coat,Ben+"Face.png",Ben+"Twill.png",Ben+"ChudFace.png",Ben+"Keyboard.png",Ben+"Doorbell.png",Ben+"MaximumMask.shader",Ben+"Maximum.mp3",Ben+"Toll.wav",Ben+"Tommy0.wav",Ben+"Tommy1.wav",Ben+"Tommy2.wav",Ben+"Tommy3.wav",Ben+"Devour.wav",Ben+"Skid.wav"),
            new Hero("Sloan","pickle","PickleController","Check planted blade corners, jump tuck, shield readability, facial vines and Warden hand contact through the rise.",
                Art+"Canopy.png",Art+"Relics.bytes",Sloan+"LeafburstDry.shader",Sloan+"BriarForms.bytes",Sloan+"BriarCuts.bytes",Sloan+"RootMotion.bytes",Sloan+"HeartwoodV2.bytes",Sloan+"HeartwoodFall.bytes",
                Sloan+"BriarSurface.shader",Sloan+"HeartwoodBark.shader",Sloan+"RitualGrafts.bytes",
                Sloan+"LeafburstWard.shader",Sloan+"LeafburstWood.png",
                Sloan+"BriarStroke.shader",Sloan+"WardenSurge.shader"),
            new Hero("Kacper","crab","KacperController","Check the human and crab portraits, shell highlights, claw contact and companion visibility through changes of form.",
                Art+"Parish.png",Art+"Flight.png",Crab+"Skin_kacper.bytes",Crab+"Skin_crabPhoto.bytes",Crab+"bober.bytes",Crab+"Enamel.shader",
                Crab+"face_kacper.jpg",Crab+"face_crabPhoto.jpg"),
            new Hero("Crickykaiser","kaiser","KaiserView","Check sip, glove and can contact, jaw, chain, weapon trails and Divine Mog meter.",
                Art+"Parish.png",Art+"Relics.bytes",Kaiser+"RoyalWarden.fbx",Kaiser+"RoyalMotion.bytes",Kaiser+"RoyalStride.bytes",Kaiser+"RoyalSip.bytes",Kaiser+"RoyalFall.bytes",Kaiser+"CrownMarch.bytes",Kaiser+"MogAscension.bytes",Kaiser+"CanBurst.bytes",Kaiser+"UltraCrown.bytes",Kaiser+"kick.wav",Kaiser+"drop.wav",
                "Frontend/Match/Resources/MogReliquary.png",Kaiser+"RoyalVariation.bytes",Kaiser+"RoyalDivine.bytes",Kaiser+"RoyalSpells.bytes",Kaiser+"MogStyle.bytes",Kaiser+"UltraWhite.png",Kaiser+"UltraMetal.shader",
                "Frontend/Match/Resources/MogInset.shader","Frontend/Match/Resources/MogAurora.shader",
                "Frontend/Match/Resources/Clash/Glint.wav","Frontend/Match/Resources/Clash/Teeth.wav",
                "Frontend/Match/Resources/Clash/Swing.wav","Frontend/Match/Resources/Clash/Anvil.wav",
                "Frontend/Match/Resources/ClashSwing.bytes","Frontend/Match/Resources/ClashBreaker.bytes",Kaiser+"Regalia.shader",Kaiser+"RoyalPatina.png","Frontend/Match/Resources/FaultGround.bytes","Frontend/Match/Resources/FaultGroundFX.shader"),
            new Hero("The Kawaii Brickmancer","zombiebrick","ZombieBrickView","Check face crop, throwing reach, hair lag, denim folds, shared rainbow satellites, gold storm, mint recall, pink strike count, C board and road, held LMB while riding, Q gathering, charged Brick Storm flight and impact, transparent E spin, C assembly and launch, six paw strikes and rainbow revival.",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Skin.bytes",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Fabric.shader",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Face.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Knit.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Tee.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Chains.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Lace.png",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Casting.bytes",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Cinder.shader",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/BrickInk.mat",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Prism.shader",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Nya.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/Slide0.wav","Champions/zombiebrick/Resources/ZombieBrick/Slide1.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/Slide2.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/StreetShow.prefab",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/PawDrop.anim",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/StreetMagic.png",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Arcana.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Candy.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Paws.png",
                "Champions/zombiebrick/Resources/ZombieBrick/Totem.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/Sugar.bytes",
                "Champions/zombiebrick/Resources/ZombieBrick/Caster/Peace.bytes",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Idol.png",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Electro.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/SugarRush.shader",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan0.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan1.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan2.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan3.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan4.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Chan5.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/ChanRise.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/ChanHold.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/ChanStorm.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/ChanSurf.wav",
                "Champions/zombiebrick/Resources/ZombieBrick/Chibi.png",
                "Champions/zombiebrick/Resources/ZombieBrick/FX/Spinner.shader",
                "Champions/zombiebrick/Resources/ZombieBrick/PickleRick.png")
        };

        internal static void CheckRegistration(string id)
        {
            var hero=Heroes.Single(h=>h.id==id);
            foreach(string path in hero.assets)
                if(AssetDatabase.GetMainAssetTypeAtPath(Root+path)==null)
                    throw new InvalidDataException("Missing imported asset "+path);
        }

        static readonly string[] Prompts={
            "Orbit in sun and shade at closest and gameplay zoom. Check silhouette, face detail, seams and texture shimmer.",
            "Walk, strafe, sprint, jump twice and land. Check foot sliding, contact shadows, floating props and clipping.",
            "Chain basics and all abilities. Check anticipation, impact timing, recovery and ground indicators from both sides.",
            "Compare the high and performance profiles. Check bloom, skin highlights, HUD contrast and visibility in a crowded fight.",
            "Record representative GPU frame time and draw calls at the same resolution and camera angle."
        };
        static readonly string[] Results={"Pending","Pass","Issue"};
        static readonly string[] Names=Heroes.Select(h=>h.name).ToArray();
        readonly List<string> findings=new List<string>();
        [SerializeField] int[] marks=new int[Heroes.Length*(Prompts.Length+1)];
        [SerializeField] string[] notes=new string[Heroes.Length];
        [SerializeField] int selected;
        Vector2 scroll;
        int issues;
        bool normals,lightingAO;

        [MenuItem("Chud Select/Hero visual checklist")]
        static void Open()
        {
            var w=GetWindow<HeroVisualChecklist>("Hero visuals");
            w.minSize=new Vector2(490,420);
            w.Scan();
        }

        void Record(string message,bool attention=false)
        {
            if(attention)issues++;
            findings.Add((attention?"Review · ":"")+message);
        }

        void InspectPipeline()
        {
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Record(QualitySettings.names[QualitySettings.GetQualityLevel()]+" · "+QualitySettings.activeColorSpace+
                " · "+SystemInfo.graphicsDeviceType,QualitySettings.activeColorSpace!=ColorSpace.Linear);
            if(!urp){Record("No active Universal Render Pipeline asset.",true);return;}
            Record($"{urp.name} · HDR {urp.supportsHDR} · render scale {urp.renderScale:0.##} · MSAA {urp.msaaSampleCount}×");
            Record($"Main shadows {urp.supportsMainLightShadows} · {urp.shadowDistance:0.#} m · {urp.shadowCascadeCount} cascades · soft {urp.supportsSoftShadows}",
                !urp.supportsMainLightShadows || urp.shadowDistance<=0);
            var pipeline=new SerializedObject(urp);
            var renderers=pipeline.FindProperty("m_RendererDataList");
            int index=pipeline.FindProperty("m_DefaultRendererIndex")?.intValue??0;
            var renderer=renderers!=null && index>=0 && index<renderers.arraySize
                ?renderers.GetArrayElementAtIndex(index).objectReferenceValue as ScriptableRendererData:null;
            if(!renderer){Record("Default renderer missing.",true);return;}
            var ao=renderer.rendererFeatures.FirstOrDefault(f=>f && f.isActive && f.GetType().Name=="ScreenSpaceAmbientOcclusion");
            if(!ao){Record(renderer.name+" · SSAO inactive on default renderer");return;}
            var aoObject=new SerializedObject(ao);
            var settings=aoObject.FindProperty("m_Settings");
            normals=settings?.FindPropertyRelative("Source")?.intValue==1;
            lightingAO=settings?.FindPropertyRelative("AfterOpaque")?.boolValue==false;
            Record($"{renderer.name} · SSAO from {(normals?"depth normals":"depth")} · {(lightingAO?"lighting pass":"after opaque")}");
        }

        void InspectAsset(string relative)
        {
            string path=Root+relative;
            var asset=AssetDatabase.LoadMainAssetAtPath(path);
            if(!asset){Record("Missing import "+path,true);return;}
            if(asset is TextAsset data && data.dataSize==0)Record("Empty "+relative,true);
            if(asset is GameObject model && !model.GetComponentInChildren<Renderer>(true))
                Record("No imported renderers on "+relative,true);
            if(asset is Texture2D texture && AssetImporter.GetAtPath(path) is TextureImporter ti)
                Record($"{texture.name} · {texture.width}×{texture.height} · {texture.format} · {(ti.sRGBTexture?"sRGB":"linear")} · {texture.mipmapCount} mips",
                    !ti.mipmapEnabled || ti.filterMode==FilterMode.Point);
            if(!(asset is Shader shader))return;
            if(ShaderUtil.ShaderHasError(shader) || !shader.isSupported)Record(shader.name+" has errors or is unsupported on this device.",true);
            // Hints about declarations only. Shared includes and camera-specific
            // renderers can change the effective passes. Confirm in Frame Debugger.
            string src=File.ReadAllText(path);
            if(shader.renderQueue>=3000){Record(shader.name+" · transparent, inspect overdraw in motion");return;}
            var missing=new List<string>();
            if(!src.Contains("ShadowCaster"))missing.Add("shadow caster");
            if(!src.Contains("DepthOnly"))missing.Add("depth only");
            if(normals && !src.Contains("DepthNormals"))missing.Add("depth normals");
            if(lightingAO && !src.Contains("_SCREEN_SPACE_OCCLUSION"))missing.Add("SSAO variant");
            if(missing.Count>0)Record(shader.name+" · verify in Frame Debugger, source lacks "+string.Join(", ",missing),true);
        }

        void InspectLive(Hero hero,Transform[] all)
        {
            bool arena=hero.id=="rat" && FindObjectOfType<Frontend.OnlineArena>();
            var roots=all.Where(t=>t.name.StartsWith(hero.id+" • ",StringComparison.Ordinal) ||
                (!arena && t.GetComponent(hero.component) is Behaviour controller && controller.isActiveAndEnabled)).ToList();
            if(roots.Count==0){Record("No active instance sampled.");return;}
            var visible=roots.SelectMany(t=>t.GetComponentsInChildren<Renderer>())
                .Where(r=>r.enabled && !r.forceRenderingOff && (r is MeshRenderer || r is SkinnedMeshRenderer)).Distinct().ToList();
            if(visible.Count==0){Record("Active hero has no enabled mesh renderers. Check form and visibility.",true);return;}
            int casting=0;
            foreach(var r in visible)
            {
                if(r.shadowCastingMode!=ShadowCastingMode.Off)casting++;
                var mesh=r is SkinnedMeshRenderer skin?skin.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;
                var slots=r.sharedMaterials;
                // Procedural effects may be empty between casts. Never exempt
                // skinned actors or missing mesh references.
                bool idleEffect=mesh && mesh.vertexCount==0 && r is MeshRenderer &&
                    slots.Any(m=>m && m.renderQueue>=3000);
                if(idleEffect)Record(r.name+" · empty transparent effect, sample during a cast");
                if(!mesh || (!idleEffect && (mesh.vertexCount==0 || slots.Length<mesh.subMeshCount)))
                    Record(r.name+" · check mesh and material slot count",true);
                if(slots.Length==0 || slots.Any(m=>!m || !m.shader || !m.shader.isSupported || ShaderUtil.ShaderHasError(m.shader)))
                    Record(r.name+" · missing or unsupported material",true);
            }
            Record($"{visible.Count} enabled mesh renderers · {casting} configured to cast shadows",casting==0);
        }

        internal static void Capture(string path)
        {
            var audit=CreateInstance<HeroVisualChecklist>();
            try
            {
                audit.Scan();
                File.WriteAllLines(path,audit.findings);
            }
            finally { DestroyImmediate(audit); }
        }

        void Scan()
        {
            normals=lightingAO=false;
            issues=0;
            findings.Clear();
            Record($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} · Unity {Application.unityVersion} · {(Application.isPlaying?"Play":"Edit")} mode");
            InspectPipeline();
            var cam=Camera.main;
            if(cam && cam.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                Record($"{cam.name} · HDR {cam.allowHDR} · post {data.renderPostProcessing} · AA {data.antialiasing}");
            else Record("No main camera with URP camera data sampled.");
            var sun=FindObjectsOfType<Light>().FirstOrDefault(l=>l.isActiveAndEnabled && l.type==LightType.Directional && l.shadows!=LightShadows.None);
            Record(sun?$"{sun.name} · {sun.shadows} shadows · bias {sun.shadowBias:0.###} · normal bias {sun.shadowNormalBias:0.###}":
                "No active directional shadow caster sampled.",!sun && Application.isPlaying);
            var live=Application.isPlaying?FindObjectsOfType<Transform>():null;
            foreach(var hero in Heroes)
            {
                Record("— "+hero.name+" · "+hero.assets.Length+" asset paths");
                foreach(string asset in hero.assets)InspectAsset(asset);
                if(live!=null)InspectLive(hero,live);
            }
            scroll=Vector2.zero;
        }

        static string Prompt(int h,int i)=>i==Prompts.Length?Heroes[h].focus:Prompts[i];
        static int Slot(int h,int i)=>h*(Prompts.Length+1)+i;
        void Copy()
        {
            var report=new StringBuilder(string.Join(Environment.NewLine,findings));
            for(int h=0;h<Heroes.Length;h++)
            {
                report.AppendLine().AppendLine(Heroes[h].name+" · manual review");
                for(int i=0;i<=Prompts.Length;i++)
                    report.AppendLine(Results[marks[Slot(h,i)]]+" · "+Prompt(h,i));
                report.AppendLine(notes[h]);
            }
            EditorGUIUtility.systemCopyBuffer=report.ToString();
        }

        void OnGUI()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if(GUILayout.Button("Scan all heroes",EditorStyles.toolbarButton))Scan();
            using(new EditorGUI.DisabledScope(findings.Count==0))
                if(GUILayout.Button("Copy report",EditorStyles.toolbarButton))Copy();
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{issues} review flags",EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Scan in Play mode for live rigs and the game camera. Manual ratings stay in this window. Copy the report before closing.",MessageType.Info);
            selected=GUILayout.Toolbar(selected,Names);
            for(int i=0;i<=Prompts.Length;i++)
            {
                int slot=Slot(selected,i);
                EditorGUILayout.BeginHorizontal();
                marks[slot]=EditorGUILayout.Popup(marks[slot],Results,GUILayout.Width(78));
                GUILayout.Label(Prompt(selected,i),EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.Label("Evidence, profile and capture paths",EditorStyles.boldLabel);
            notes[selected]=EditorGUILayout.TextArea(notes[selected]??"",GUILayout.MinHeight(44));
            GUILayout.Label("Latest scan · all heroes",EditorStyles.boldLabel);
            foreach(string line in findings)
                GUILayout.Label(line,line.StartsWith("—")?EditorStyles.boldLabel:EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}
