using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ChudSelect.Editor
{
    internal sealed class EnvironmentStudio : EditorWindow
    {
        const string PresetFile = "Library/ChudEnvironment.json";
        const string ReportFile = "Library/ChudEnvironment.txt";

        [Serializable]
        struct Look
        {
            public bool fog;
            public FogMode mode;
            public Color haze, sunlight;
            public float density, start, end, intensity, shadows;

            public static Look Read(Light sun)
            {
                return new Look {
                    fog = RenderSettings.fog, mode = RenderSettings.fogMode,
                    haze = RenderSettings.fogColor, density = RenderSettings.fogDensity,
                    start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance,
                    sunlight = sun ? sun.color : Color.white, intensity = sun ? sun.intensity : 1,
                    shadows = sun ? sun.shadowStrength : 1
                };
            }

            public void Write(Light sun)
            {
                RenderSettings.fogMode = mode;
                RenderSettings.fogColor = haze;
                RenderSettings.fogDensity = density;
                RenderSettings.fogStartDistance = start;
                RenderSettings.fogEndDistance = end;
                RenderSettings.fog = fog;
                if(!sun) return;
                sun.color = sunlight;
                sun.intensity = intensity;
                sun.shadowStrength = shadows;
            }

            public float Transmission(float metres)
            {
                if(!fog) return 1;
                if(mode == FogMode.Linear) return 1 - Mathf.InverseLerp(start, end, metres);
                var x = density * metres;
                return Mathf.Exp(mode == FogMode.Exponential ? -x : -x*x);
            }

            public bool Valid()
            {
                return Enum.IsDefined(typeof(FogMode),mode) &&
                    density >= 0 && density <= 1 && start >= -100000 && end > start && end <= 100000 &&
                    intensity >= 0 && intensity <= 10000 && shadows >= 0 && shadows <= 1 &&
                    ValidColor(haze) && ValidColor(sunlight);
            }

            static bool ValidColor(Color c)
            {
                for(int i=0;i<4;i++) if(!(c[i]>=0 && c[i]<=32)) return false;
                return true;
            }
        }

        Scene scene;
        Light sun;
        Look baseline, draft;
        bool running, applied;
        string report;
        Vector2 scroll;
        readonly List<Renderer> issues = new List<Renderer>();

        [MenuItem("Chud Select/Tools/Environment Studio")]
        static void Open() => GetWindow<EnvironmentStudio>("Environment Studio");

        void OnEnable()
        {
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.pauseStateChanged += PauseChanged;
            SceneManager.activeSceneChanged += SceneChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
        }

        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= Changed;
            EditorApplication.pauseStateChanged -= PauseChanged;
            SceneManager.activeSceneChanged -= SceneChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            Restore();
        }

        void Changed(PlayModeStateChange change)
        {
            if(change == PlayModeStateChange.ExitingPlayMode) Restore();
        }

        void PauseChanged(PauseState s)
        {
            if(s == PauseState.Unpaused) Restore();
        }

        void SceneChanged(Scene from, Scene to)
        {
            // Never write the previous scene's RenderSettings into a new scene.
            Restore();
            report = null;
            issues.Clear();
        }

        void Restore()
        {
            if(!running) return;
            if(applied && Application.isPlaying)
            {
                if(scene == SceneManager.GetActiveScene()) baseline.Write(sun);
                else if(sun)
                {
                    sun.color = baseline.sunlight;
                    sun.intensity = baseline.intensity;
                    sun.shadowStrength = baseline.shadows;
                }
            }
            running = applied = false;
            sun = null;
            Repaint();
        }

        static Light Sun(Scene s)
        {
            var source = RenderSettings.sun;
            if(source && source.isActiveAndEnabled && source.gameObject.scene == s && source.type == LightType.Directional)
                return source;
            return FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l=>l.gameObject.scene == s && l.enabled && l.type == LightType.Directional)
                .OrderByDescending(l=>l.intensity).FirstOrDefault();
        }

        void Begin()
        {
            if(!Application.isPlaying || !EditorApplication.isPaused || running) return;
            scene = SceneManager.GetActiveScene();
            sun = Sun(scene);
            draft = baseline = Look.Read(sun);
            running = true;
        }

        void ShowLook(bool preview)
        {
            if(!running || !Application.isPlaying || !EditorApplication.isPaused || scene != SceneManager.GetActiveScene())
            {
                Restore();
                return;
            }
            applied = preview;
            (preview ? draft : baseline).Write(sun);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if(!EditorApplication.isPlaying || !Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode and frame the area in Game view.",MessageType.Info);
                return;
            }
            var active = SceneManager.GetActiveScene();
            if(running && (!EditorApplication.isPaused || scene != active)) Restore();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField(active.name + "   /   " + QualitySettings.names[QualitySettings.GetQualityLevel()],EditorStyles.boldLabel);
            if(!EditorApplication.isPaused)
            {
                if(GUILayout.Button("Pause to compare lighting")) EditorApplication.isPaused = true;
            }
            else if(!running)
            {
                if(GUILayout.Button("Capture original and begin preview")) Begin();
            }
            else DrawPreview();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Active scene assessment",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Scan scene")) Scan(active);
            using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(report)))
                if(GUILayout.Button("Copy report")) EditorGUIUtility.systemCopyBuffer = report;
            EditorGUILayout.EndHorizontal();
            if(!string.IsNullOrEmpty(report))
            {
                EditorGUILayout.HelpBox(report,MessageType.None);
                foreach(var item in issues)
                    if(item) EditorGUILayout.ObjectField(item,typeof(Renderer),true);
            }
            EditorGUILayout.EndScrollView();
        }

        void DrawPreview()
        {
            EditorGUILayout.HelpBox("Preview ends on resume or close. Save the look first to reuse it.",MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button(applied ? "A   Show original" : "B   Show preview")) ShowLook(!applied);
            if(GUILayout.Button("Restore and end")) Restore();
            EditorGUILayout.EndHorizontal();
            if(!running) return;
            EditorGUILayout.LabelField("Controls edit B. Viewing " + (applied ? "B" : "A"),EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Dawn")) Preset(new Color(.67f,.57f,.47f),.018f,new Color(1,.78f,.53f),1.12f);
            if(GUILayout.Button("Blue hour")) Preset(new Color(.29f,.37f,.55f),.023f,new Color(.52f,.68f,1),.62f);
            if(GUILayout.Button("Woodland")) Preset(new Color(.38f,.5f,.46f),.032f,new Color(1,.95f,.75f),.91f);
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            draft.fog = EditorGUILayout.Toggle("Fog",draft.fog);
            using(new EditorGUI.DisabledScope(!draft.fog))
            {
                draft.haze = EditorGUILayout.ColorField("Fog colour",draft.haze);
                draft.mode = (FogMode)EditorGUILayout.EnumPopup("Falloff",draft.mode);
                if(draft.mode == FogMode.Linear)
                {
                    draft.start = Mathf.Clamp(EditorGUILayout.FloatField("Start (m)",draft.start),-100000,99999);
                    draft.end = Mathf.Clamp(EditorGUILayout.FloatField("End (m)",draft.end),draft.start+.1f,100000);
                }
                else draft.density = EditorGUILayout.Slider("Density",draft.density,0,Mathf.Max(.12f,draft.density));
            }
            if(sun)
            {
                EditorGUILayout.ObjectField("Directional light",sun,typeof(Light),true);
                draft.sunlight = EditorGUILayout.ColorField("Light colour",draft.sunlight);
                draft.intensity = EditorGUILayout.Slider("Intensity",draft.intensity,0,Mathf.Max(5,baseline.intensity,draft.intensity));
                draft.shadows = EditorGUILayout.Slider("Shadow strength",draft.shadows,0,1);
            }
            else EditorGUILayout.LabelField("No active directional light");
            if(EditorGUI.EndChangeCheck() && draft.Valid()) ShowLook(true);
            EditorGUILayout.LabelField("Estimated unfogged light in B",EditorStyles.boldLabel);
            foreach(int d in new[]{10,30,60,100})
            {
                var value = draft.Transmission(d);
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(),value,$"{d} m     {value:P0}");
            }
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!draft.Valid()))
                if(GUILayout.Button("Save B locally")) File.WriteAllText(PresetFile,JsonUtility.ToJson(draft,true));
            using(new EditorGUI.DisabledScope(!File.Exists(PresetFile)))
                if(GUILayout.Button("Load saved look"))
                {
                    try
                    {
                        var loaded = JsonUtility.FromJson<Look>(File.ReadAllText(PresetFile));
                        if(!loaded.Valid()) throw new InvalidDataException("Check saved fog and light ranges.");
                        draft = loaded;
                        ShowLook(true);
                    }
                    catch(Exception e) { ShowNotification(new GUIContent(e.Message)); }
                }
            EditorGUILayout.EndHorizontal();
        }

        void Preset(Color fog,float density,Color light,float multiplier)
        {
            draft = baseline;
            draft.fog = true;
            draft.mode = FogMode.ExponentialSquared;
            draft.haze = fog;
            draft.density = density;
            draft.sunlight = light;
            draft.intensity = baseline.intensity * multiplier;
            ShowLook(true);
        }

        void Scan(Scene s)
        {
            issues.Clear();
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.gameObject.scene==s && l.enabled).ToArray();
            var renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.gameObject.scene==s && r.enabled).ToArray();
            int broken = 0, transparent = 0, casters = 0;
            var mats = new HashSet<Material>();
            foreach(var r in renderers)
            {
                var slots = r.sharedMaterials;
                if(slots.Any(m=>!m || !m.shader || !m.shader.isSupported || m.shader.name=="Hidden/InternalErrorShader"))
                {
                    broken++;
                    if(issues.Count<12) issues.Add(r);
                }
                if(r.shadowCastingMode!=ShadowCastingMode.Off) casters++;
                if(slots.Any(m=>m && m.renderQueue>2500)) transparent++;
                foreach(var mat in slots) if(mat) mats.Add(mat);
            }
            var key = Sun(s);
            var look = Look.Read(key);
            var info = new StringBuilder();
            info.AppendLine($"{s.name}   |   {DateTime.Now:HH:mm:ss}   |   {(applied ? "Preview" : "Live")}");
            info.AppendLine($"Light sources {lights.Length}   |   Shadow lights {lights.Count(l=>l.shadows!=LightShadows.None)}");
            info.AppendLine($"Sun {(key ? key.name : "none")}   |   Ambient {RenderSettings.ambientMode}");
            info.AppendLine($"Fog {(look.fog ? look.mode.ToString() : "off")}   |   Transmission at 60 m {look.Transmission(60):P0}");
            info.AppendLine($"Renderers {renderers.Length}   |   Shadow casters {casters}   |   Transparent {transparent}");
            info.AppendLine($"Materials {mats.Count}   |   Enabled particle renderers {renderers.Count(r=>r is ParticleSystemRenderer)}");
            var camera = Camera.main;
            if(camera)
            {
                var planes = GeometryUtility.CalculateFrustumPlanes(camera);
                int visible = renderers.Count(r=>(camera.cullingMask & (1<<r.gameObject.layer))!=0 && GeometryUtility.TestPlanesAABB(planes,r.bounds));
                info.AppendLine($"Main camera candidates {visible}   |   Far clip {camera.farClipPlane:0.#} m");
                if(look.fog && look.Transmission(camera.farClipPlane)>.3f)
                    info.AppendLine("Check the far clip for visible cutoffs.");
            }
            else info.AppendLine("No active MainCamera.");
            info.AppendLine($"Missing or unsupported material renderers {broken}   |   Showing first {issues.Count}");
            foreach(var r in issues) info.AppendLine(AnimationUtility.CalculateTransformPath(r.transform,null));
            report = info.ToString();
            File.WriteAllText(ReportFile,report);
        }

        internal static void SmokeTest()
        {
            if(!Application.isPlaying) throw new InvalidOperationException("Environment Studio test needs Play mode.");
            var s = SceneManager.GetActiveScene();
            var light = Sun(s);
            var original = Look.Read(light);
            var trial = original;
            trial.fog = true;
            trial.mode = FogMode.ExponentialSquared;
            trial.density = .05f;
            trial.intensity = .53f;
            try
            {
                trial.Write(light);
                var check = Look.Read(light);
                if(!check.fog || Mathf.Abs(check.Transmission(20)-Mathf.Exp(-1))>.0001f ||
                    (light && !Mathf.Approximately(light.intensity,trial.intensity)))
                    throw new InvalidOperationException("Environment preview failed.");
            }
            finally { original.Write(light); }
            if(!original.Equals(Look.Read(light))) throw new InvalidOperationException("Environment restore failed.");
        }
    }
}
