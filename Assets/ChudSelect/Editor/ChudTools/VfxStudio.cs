using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace ChudSelect.Editor
{
    // Shared preview session for the window and the local editor bridge.
    // No sharedMaterial mutation, scene serialization or prefab instantiation.
    [InitializeOnLoad]
    internal sealed class VfxStudio : EditorWindow
    {
        [Serializable] sealed class Change { public string key; public float value; }
        [Serializable] sealed class Preset { public string shader, kind; public Change[] changes; }
        sealed class Dial
        {
            public string key;
            public float original,current,min,max;
            public Action<float> write;
            public bool changed;
            public void Validate(float v)
            {
                if(float.IsNaN(v)||v<min||v>max)
                    throw new ArgumentException($"{key} requires {min} to {max}");
            }
        }
        sealed class Preview
        {
            public readonly Renderer target;
            public readonly ParticleSystem emitter;
            public readonly Material material;
            public readonly int slot;
            readonly MaterialPropertyBlock original=new MaterialPropertyBlock();
            readonly MaterialPropertyBlock work=new MaterialPropertyBlock();
            readonly List<Dial> controls=new List<Dial>();
            bool wroteBlock;
            public bool live=true;
            public IEnumerable<Dial> Dials=>controls;
            public string ShaderName=>material?material.shader.name:"";
            public Preview(Renderer r,int index)
            {
                target=r;slot=index;
                var slots=r.sharedMaterials;
                material=index<slots.Length?slots[index]:null;
                if(r is ParticleSystemRenderer && r.TryGetComponent(out ParticleSystem ps))
                {
                    emitter=ps;
                    var main=ps.main;
                    Add("speed",main.simulationSpeed,0,5,v=>main.simulationSpeed=v);
                    Add("launch",main.startSpeedMultiplier,-50,50,v=>main.startSpeedMultiplier=v);
                    Add("gravity",main.gravityModifierMultiplier,-5,5,v=>main.gravityModifierMultiplier=v);
                    Add("lifetime",main.startLifetimeMultiplier,.01f,15,v=>main.startLifetimeMultiplier=v);
                    if(main.startSize3D)
                    {
                        Add("sizeX",main.startSizeXMultiplier,0,10,v=>main.startSizeXMultiplier=v);
                        Add("sizeY",main.startSizeYMultiplier,0,10,v=>main.startSizeYMultiplier=v);
                        Add("sizeZ",main.startSizeZMultiplier,0,10,v=>main.startSizeZMultiplier=v);
                    }
                    else Add("size",main.startSizeMultiplier,0,10,v=>main.startSizeMultiplier=v);
                    var emission=ps.emission;
                    Add("rate",emission.rateOverTimeMultiplier,0,300,v=>emission.rateOverTimeMultiplier=v);
                }
                if(r is TrailRenderer trail)
                {
                    Add("width",trail.widthMultiplier,0,5,v=>trail.widthMultiplier=v);
                    Add("duration",trail.time,0,5,v=>trail.time=v);
                }
                if(r is LineRenderer line)Add("width",line.widthMultiplier,0,5,v=>line.widthMultiplier=v);
                if(!material)return;
                r.GetPropertyBlock(original,index);
                r.GetPropertyBlock(work,index);
                if(work.isEmpty)r.GetPropertyBlock(work);
                var s=material.shader;
                for(int i=0;i<s.GetPropertyCount();i++)
                {
                    if((s.GetPropertyFlags(i)&ShaderPropertyFlags.HideInInspector)!=0)continue;
                    string key=s.GetPropertyName(i);
                    var type=s.GetPropertyType(i);
                    if(type==ShaderPropertyType.Range||type==ShaderPropertyType.Float)
                    {
                        var limits=type==ShaderPropertyType.Range?s.GetPropertyRangeLimits(i):new Vector2(-10,10);
                        float start=work.HasFloat(key)?work.GetFloat(key):material.GetFloat(key);
                        Add(key,start,limits.x,limits.y,v=>{work.SetFloat(key,v);Commit();});
                    }
                    else if(type==ShaderPropertyType.Color)
                    {
                        Color color=work.HasColor(key)?work.GetColor(key):material.GetColor(key);
                        for(int j=0;j<4;j++)
                        {
                            int channel=j;
                            Add(key+"."+"rgba"[j],color[j],0,j==3?1:8,v=>
                                {color[channel]=v;work.SetColor(key,color);Commit();});
                        }
                    }
                }
            }
            void Commit()
            {
                if(slot>=target.sharedMaterials.Length)return;
                target.SetPropertyBlock(work,slot);
                wroteBlock=true;
            }
            void Add(string key,float start,float lo,float hi,Action<float> write)
            {
                if(!float.IsFinite(start))return;
                controls.Add(new Dial{key=key,original=start,current=start,min=Mathf.Min(lo,start),
                    max=Mathf.Max(hi,start),write=write});
            }
            public Dial Get(string key)=>controls.FirstOrDefault(d=>d.key==key)
                ??throw new ArgumentException("Inspect target for supported properties");
            public void Set(Dial d,float value)
            {
                d.Validate(value);
                d.current=value;d.changed=true;
                if(live)d.write(value);
            }
            public void Toggle(bool on)
            {
                if(!target)return;
                foreach(var d in controls)if(d.changed)d.write(on?d.current:d.original);
                if(!on && wroteBlock)
                {
                    if(slot<target.sharedMaterials.Length)
                        target.SetPropertyBlock(original.isEmpty?null:original,slot);
                    wroteBlock=false;
                }
                live=on;
            }
            public void Emit(int n)
            {
                if(!emitter || !target.gameObject.activeInHierarchy || !target.enabled)
                    throw new InvalidOperationException("Select an active particle renderer");
                if(emitter.main.stopAction!=ParticleSystemStopAction.None || emitter.collision.enabled ||
                    emitter.trigger.enabled || emitter.subEmitters.enabled)
                    throw new InvalidOperationException("Use a visual-only emitter without callbacks, collision, stop actions or sub-emitters");
                if(n<1||n>128||emitter.particleCount+n>emitter.main.maxParticles)
                    throw new ArgumentException("Burst must fit remaining capacity and be 1 to 128 particles");
                emitter.Emit(n);
            }
            public Preset Save()=>new Preset{shader=ShaderName,kind=target.GetType().Name,
                changes=controls.Where(d=>d.changed).Select(d=>new Change{key=d.key,value=d.current}).ToArray()};
            public void Load(Preset p)
            {
                if(p==null||p.kind!=target.GetType().Name||p.shader!=ShaderName||p.changes==null)
                    throw new ArgumentException("Choose the matching renderer type and shader");
                foreach(var c in p.changes)Get(c.key).Validate(c.value);
                Toggle(false);
                foreach(var d in controls){d.current=d.original;d.changed=false;}
                live=true;
                foreach(var c in p.changes)Set(Get(c.key),c.value);
            }
        }

        static Preview active;
        static VfxStudio window;
        static VfxStudio()
        {
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.ExitingPlayMode)Restore();};
            AssemblyReloadEvents.beforeAssemblyReload+=Restore;
        }
        static void Restore()
        {
            var old=active;
            active=null;
            if(window){window.repeat=false;window.Repaint();}
            old?.Toggle(false);
        }
        static bool Valid(Renderer r)=>r&&r.gameObject.scene.isLoaded&&!EditorUtility.IsPersistent(r)
            &&Application.IsPlaying(r.gameObject);
        static string Name(Renderer r)
        {
            var m=r.sharedMaterial;
            return $"{r.GetInstanceID()}   {r.name}   {r.GetType().Name}   {(m?m.shader.name:"")}";
        }
        static Renderer[] Find(string query)
        {
            return Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.InstanceID)
                .Where(r=>Valid(r)&&(string.IsNullOrEmpty(query)?
                    r is ParticleSystemRenderer||r is TrailRenderer||r is LineRenderer:
                    Name(r).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)).Take(128).ToArray();
        }
        static Preview Select(Renderer r,int index=0)
        {
            if(!Valid(r))throw new ArgumentException("Choose a live Play mode renderer");
            if(active!=null&&active.target==r&&active.slot==index)return active;
            Restore();return active=new Preview(r,index);
        }
        internal static string Command(string action,int id,string property,float value)
        {
            if(action=="restore"){Restore();return "Restored";}
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play mode first");
            if(action=="list")return string.Join("\n",Find(property).Select(Name));
            var r=EditorUtility.InstanceIDToObject(id) as Renderer;
            if(!Valid(r))throw new ArgumentException("Unknown renderer. List effects again.");
            if(action=="inspect")
            {
                var preview=active!=null&&active.target==r?active:new Preview(r,0);
                return Name(r)+"\n"+string.Join("\n",preview.Dials.Select(d=>$"{d.key} {d.current} [{d.min}, {d.max}]"));
            }
            if(action=="replay")
            {
                if(!float.IsFinite(value)||value!=Mathf.Floor(value))throw new ArgumentException("Use an integer count");
                new Preview(r,0).Emit((int)value);return "Emitted "+value;
            }
            if(action!="edit")throw new ArgumentException("Expected list, inspect, edit, replay or restore");
            var p=active!=null&&active.target==r?active:new Preview(r,0);
            p.Get(property).Validate(value);
            p=Select(r,p.slot);
            if(!p.live)p.Toggle(true);
            p.Set(p.Get(property),value);
            if(window)window.Repaint();
            return $"{property} = {value}";
        }
        static string DirectoryPath=>Path.Combine("Library","ChudTools","Vfx");
        string query="",status="";
        Vector2 results,scroll;
        Renderer[] found=Array.Empty<Renderer>();
        string[] presets=Array.Empty<string>();
        int count=12,preset;
        bool repeat;
        float interval=1;
        double next;
        [MenuItem("Chud Select/Tools/VFX Studio")]
        internal static void Open()=>GetWindow<VfxStudio>("VFX Studio");
        void OnEnable()
        {
            window=this;
            minSize=new Vector2(385,460);
            Reload();
        }
        void OnDisable(){Restore();window=null;}
        void Reload()
        {
            presets=Directory.Exists(DirectoryPath)?Directory.GetFiles(DirectoryPath,"*.json")
                .Select(Path.GetFileNameWithoutExtension).OrderByDescending(x=>x).ToArray():Array.Empty<string>();
            preset=0;
        }
        void Update()
        {
            if(active==null)return;
            if(!Valid(active.target)){Restore();return;}
            if(!repeat||EditorApplication.isPaused||EditorApplication.timeSinceStartup<next)return;
            next=EditorApplication.timeSinceStartup+interval;
            Try(()=>active.Emit(count));
            Repaint();
        }
        void Try(Action action)
        {
            try{status="";action();SceneView.RepaintAll();}
            catch(Exception e){status=e.Message;repeat=false;}
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("VFX STUDIO    /    Live preview",EditorStyles.boldLabel);
            if(!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode, cast an ability, then scan or select its renderer. Changes are temporary.",MessageType.Info);
                return;
            }
            EditorGUILayout.BeginHorizontal();
            query=EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField);
            if(GUILayout.Button("Scan",GUILayout.Width(64)))found=Find(query);
            if(GUILayout.Button("Use selection",GUILayout.Width(104)))
                Try(()=>Select(Selection.activeGameObject?Selection.activeGameObject.GetComponentInChildren<Renderer>(true):null));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Blank finds emitters and trails. Search a shader or object for meshes.",EditorStyles.miniLabel);
            if(found.Length>0)
            {
                results=EditorGUILayout.BeginScrollView(results,GUILayout.Height(103));
                foreach(var r in found)if(r&&GUILayout.Button(Name(r),EditorStyles.miniButton))
                {
                    Try(()=>Select(r));EditorGUIUtility.PingObject(r);
                }
                EditorGUILayout.EndScrollView();
            }
            if(status.Length>0)EditorGUILayout.HelpBox(status,MessageType.Info);
            if(active==null||!active.target)return;
            var p=active;
            EditorGUILayout.LabelField(p.target.name,EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button(p.live?"Compare original":"Preview edits"))Try(()=>p.Toggle(!p.live));
            if(GUILayout.Button("Restore and release"))Restore();
            EditorGUILayout.EndHorizontal();
            if(active==null)return;
            var slots=p.target.sharedMaterials;
            if(slots.Length>1)
            {
                int selected=EditorGUILayout.Popup("Material",p.slot,slots.Select(m=>m?m.name:"Empty").ToArray());
                if(selected!=p.slot)p=Select(p.target,selected);
            }
            EditorGUILayout.LabelField(p.ShaderName,EditorStyles.miniLabel);
            if(p.emitter)
            {
                EditorGUILayout.LabelField($"Particles   {p.emitter.particleCount} / {p.emitter.main.maxParticles}");
                count=EditorGUILayout.IntSlider("Burst size",count,1,128);
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Emit burst"))Try(()=>{p.Emit(count);next=EditorApplication.timeSinceStartup+interval;});
                repeat=GUILayout.Toggle(repeat,"Repeat burst");
                EditorGUILayout.EndHorizontal();
                if(repeat)interval=EditorGUILayout.Slider("Seconds",interval,.2f,5);
            }
            scroll=EditorGUILayout.BeginScrollView(scroll);
            using(new EditorGUI.DisabledScope(!p.live))
            {
                foreach(var d in p.Dials)
                {
                    EditorGUI.BeginChangeCheck();
                    float value=EditorGUILayout.Slider(d.key,d.current,d.min,d.max);
                    if(EditorGUI.EndChangeCheck())Try(()=>p.Set(d,value));
                }
            }
            EditorGUILayout.EndScrollView();
            if(GUILayout.Button("Save edits as new preset"))Try(()=>
            {
                var settings=p.Save();
                if(settings.changes.Length==0)throw new InvalidOperationException("Edit a value first");
                Directory.CreateDirectory(DirectoryPath);
                string file=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+p.target.GetType().Name+".json";
                using(var output=new StreamWriter(File.Open(Path.Combine(DirectoryPath,file),FileMode.CreateNew)))
                    output.Write(JsonUtility.ToJson(settings,true));
                Reload();
                status="Saved "+file;
            });
            if(presets.Length>0)
            {
                EditorGUILayout.BeginHorizontal();
                preset=EditorGUILayout.Popup(preset,presets);
                if(GUILayout.Button("Load",GUILayout.Width(68)))Try(()=>
                {
                    var json=File.ReadAllText(Path.Combine(DirectoryPath,presets[preset]+".json"));
                    p.Load(JsonUtility.FromJson<Preset>(json));
                });
                if(GUILayout.Button("Folder",GUILayout.Width(68)))EditorUtility.RevealInFinder(DirectoryPath);
                EditorGUILayout.EndHorizontal();
            }
        }

        internal static void SmokeTest()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play mode required");
            var go=new GameObject("Temporary VFX Studio test"){hideFlags=HideFlags.HideAndDontSave};
            Material material=null;
            try
            {
                var ps=go.AddComponent<ParticleSystem>();
                var renderer=go.GetComponent<ParticleSystemRenderer>();
                material=new Material(Resources.Load<Shader>("LeafburstWard"));
                renderer.sharedMaterial=material;
                float before=ps.main.simulationSpeed;
                var p=new Preview(renderer,0);
                p.Set(p.Get("speed"),.37f);
                p.Set(p.Get("_Flow"),2);
                p.Emit(1);
                var block=new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block,0);
                if(block.GetFloat("_Flow")!=2||material.GetFloat("_Flow")!=0||ps.main.simulationSpeed!=.37f)
                    throw new Exception("VFX edits did not remain isolated");
                var preset=JsonUtility.FromJson<Preset>(JsonUtility.ToJson(p.Save()));
                p.Toggle(false);
                renderer.GetPropertyBlock(block,0);
                if(!block.isEmpty||ps.main.simulationSpeed!=before)throw new Exception("VFX restoration failed");
                p.Load(preset);
                if(ps.main.simulationSpeed!=.37f)throw new Exception("Preset round trip failed");
            }
            finally
            {
                Object.DestroyImmediate(go);
                if(material)Object.DestroyImmediate(material);
            }
        }
    }
}
