using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Editor
{
    public sealed class SoundStudio : EditorWindow
    {
        const int Rate=48000, MaxSeconds=12;
        const string Folder="UserSettings/ChudTools/Sound";
        [Serializable] sealed class Layer
        {
            public string guid;
            public int delayMs;
            public float gain, semitones;
            public bool mute, solo;
            [NonSerialized] public AudioClip clip;
        }
        [Serializable] sealed class Recipe
        {
            public float master=-3;
            public List<Layer> layers=new List<Layer>();
        }
        sealed class Mix
        {
            public float[] samples;
            public float peak, rms;
            public int clipped, first=-1;
            public bool truncated;
        }

        [SerializeField] Recipe recipe=new Recipe();
        [SerializeField] string preset="Heavy impact";
        Vector2 scroll;
        Mix mix;
        AudioClip preview;
        string message;
        [MenuItem("Chud Select/Tools/Sound Design Studio")]
        public static void Open()
        {
            var w=GetWindow<SoundStudio>("Sound Design");
            w.minSize=new Vector2(465,400);
            w.Show();
        }
        void OnEnable()
        {
            Resolve(recipe);
            if(recipe.layers.Count==0) recipe.layers.Add(new Layer());
        }
        static void Resolve(Recipe r)
        {
            foreach(var l in r.layers)
                if(!string.IsNullOrEmpty(l.guid))
                    l.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(l.guid));
        }
        static float Amp(float db)=>Pow(10,db/20f);
        static string Db(float amp)=>amp<=0?"silent":(20*Log10(amp)).ToString("0.0")+" dBFS";

        static Mix Render(Recipe r)
        {
            bool solo=r.layers.Any(l=>l.solo && !l.mute);
            var result=new Mix();
            var output=new float[Rate*MaxSeconds*2];
            int end=0;
            foreach(var l in r.layers)
            {
                if(l.mute || (solo && !l.solo)) continue;
                var c=l.clip;
                if(!c)
                {
                    if(!string.IsNullOrEmpty(l.guid)) throw new Exception("Missing clip "+l.guid);
                    continue;
                }
                if(c.channels>2 || c.loadType!=AudioClipLoadType.DecompressOnLoad)
                    throw new Exception(c.name+" needs a mono or stereo Decompress On Load clip.");
                if(c.loadState!=AudioDataLoadState.Loaded && (!c.LoadAudioData() || c.loadState!=AudioDataLoadState.Loaded))
                    throw new Exception(c.name+" is still loading. Retry once loaded.");
                int start=Clamp(l.delayMs,0,10000)*(Rate/1000);
                double step=(double)c.frequency/Rate*Pow(2,Clamp(l.semitones,-12,12)/12f);
                int count=Min(Rate*MaxSeconds-start,CeilToInt((float)(c.samples/step)));
                if(c.samples/step>count+0.001) result.truncated=true;
                int n=Min(c.samples,CeilToInt((float)(count*step))+1);
                var data=new float[n*c.channels];
                if(n==0 || !c.GetData(data,0)) throw new Exception("Could not read "+c.name);
                float gain=Amp(Clamp(l.gain,-48,12)+Clamp(r.master,-48,12));
                for(int i=0;i<count;i++)
                {
                    double pos=i*step;
                    int a=Min((int)pos,n-1),b=Min(a+1,n-1);
                    for(int channel=0;channel<2;channel++)
                    {
                        int k=channel%c.channels;
                        output[(start+i)*2+channel]+=gain*Lerp(data[a*c.channels+k],data[b*c.channels+k],(float)(pos-a));
                    }
                }
                end=Max(end,start+count);
            }
            if(end==0) throw new Exception("Add at least one active clip.");
            Array.Resize(ref output,end*2);
            result.samples=output;
            double energy=0;
            for(int i=0;i<output.Length;i++)
            {
                float v=Abs(output[i]);
                result.peak=Max(result.peak,v);
                energy+=v*v;
                if(v>1)
                {
                    result.clipped++;
                    if(result.first<0) result.first=i/2;
                }
            }
            result.rms=Sqrt((float)(energy/output.Length));
            return result;
        }
        static MethodInfo PreviewMethod(string name)
        {
            var tool=typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil") ??
                typeof(EditorWindow).Assembly.GetType("UnityEditor.AudioUtil");
            return tool?.GetMethod(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
                ?? throw new Exception("Unity preview unavailable. Export WAV to audition.");
        }
        void OnDisable()=>Stop();
        void Stop()
        {
            if(!preview)return;
            try { PreviewMethod("StopAllPreviewClips").Invoke(null,null); }
            finally { DestroyImmediate(preview); preview=null; }
        }
        void Audition()
        {
            Stop();
            mix=Render(recipe);
            preview=AudioClip.Create("Sound Studio take",mix.samples.Length/2,2,Rate,false);
            if(!preview.SetData(mix.samples.Select(v=>Clamp(v,-1,1)).ToArray(),0))
                throw new Exception("Failed to write preview.");
            PreviewMethod("PlayPreviewClip").Invoke(null,new object[]{preview,0,false});
        }
        static void Wave(BinaryWriter w,Mix m)
        {
            int bytes=m.samples.Length*2;
            w.Write(0x46464952); w.Write(bytes+36); w.Write(0x45564157);
            w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)2);
            w.Write(Rate); w.Write(Rate*4); w.Write((short)4); w.Write((short)16);
            w.Write(0x61746164); w.Write(bytes);
            foreach(float s in m.samples) w.Write((short)RoundToInt(Clamp(s,-1,1)*32767));
        }
        void Export()
        {
            mix=Render(recipe);
            if(mix.clipped>0)throw new Exception("Reduce master gain before exporting.");
            Directory.CreateDirectory("Library/ChudTools/Sound");
            string path=Path.GetFullPath("Library/ChudTools/Sound/Mix-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".wav");
            using(var w=new BinaryWriter(File.Open(path,FileMode.CreateNew)))Wave(w,mix);
            message=path;
            EditorUtility.RevealInFinder(path);
        }
        void Attempt(Action action)
        {
            message="";
            try { action(); }
            catch(Exception ex){ message=ex.GetBaseException().Message; }
        }
        void Save()
        {
            string key=preset.Trim();
            if(key.Length<1 || key.Length>64 || key.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
               key.Contains("/") || key.Contains("\\"))throw new Exception("Choose a valid preset name.");
            Directory.CreateDirectory(Folder);
            var file=Path.Combine(Folder,key+".json");
            if(File.Exists(file) && !EditorUtility.DisplayDialog("Update local preset?",key,"Update","Cancel"))return;
            File.WriteAllText(file,JsonUtility.ToJson(recipe,true));
            message="Saved "+file;
        }
        void LoadMenu()
        {
            var menu=new GenericMenu();
            if(Directory.Exists(Folder))
                foreach(var path in Directory.GetFiles(Folder,"*.json").OrderBy(p=>p))
                {
                    string key=Path.GetFileNameWithoutExtension(path);
                    menu.AddItem(new GUIContent(key),false,()=>Attempt(()=>{
                        var r=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));
                        Resolve(r);
                        Stop(); recipe=r; preset=key; mix=null; Repaint();
                    }));
                }
            if(menu.GetItemCount()==0)menu.AddDisabledItem(new GUIContent("No local presets"));
            menu.ShowAsContext();
        }

        void OnGUI()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            preset=GUILayout.TextField(preset,EditorStyles.toolbarTextField);
            if(GUILayout.Button("Save preset",EditorStyles.toolbarButton))Attempt(Save);
            if(GUILayout.Button("Load",EditorStyles.toolbarDropDown))LoadMenu();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Audition"))Attempt(Audition);
            if(GUILayout.Button("Stop"))Attempt(Stop);
            if(GUILayout.Button("Analyze"))Attempt(()=>mix=Render(recipe));
            if(GUILayout.Button("Export WAV"))Attempt(Export);
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            recipe.master=EditorGUILayout.Slider("Master (dB)",recipe.master,-48,12);
            var rect=GUILayoutUtility.GetRect(32,65,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect,new Color(.05f,.09f,.11f));
            if(mix!=null)
            {
                if(Event.current.type==EventType.Repaint)
                {
                    int width=Max(1,(int)rect.width);
                    for(int x=0;x<width;x++)
                    {
                        float v=0;
                        for(int j=(int)((long)x*mix.samples.Length/width);j<(int)((long)(x+1)*mix.samples.Length/width);j++)v=Max(v,Abs(mix.samples[j]));
                        float h=Max(1,Clamp01(v)*rect.height);
                        EditorGUI.DrawRect(new Rect(rect.x+x,rect.center.y-h*.5f,1,h),v>1?Color.red:new Color(.31f,.83f,.7f));
                    }
                }
                EditorGUILayout.LabelField($"{mix.samples.Length/(2f*Rate):0.000}s    Peak {Db(mix.peak)}    RMS {Db(mix.rms)}    Clips {mix.clipped}");
                if(mix.clipped>0) EditorGUILayout.HelpBox($"First clip at {mix.first*1000f/Rate:0.0} ms. Reduce master by at least {20*Log10(mix.peak)+.1f:0.0} dB.",MessageType.Warning);
                if(mix.truncated)EditorGUILayout.HelpBox("Preview and export limited to 12 seconds.",MessageType.Warning);
            }
            else EditorGUILayout.LabelField("Add layers, then audition or analyze the mix.");
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,MessageType.Info);
            if(GUILayout.Button("+ Add layer")){recipe.layers.Add(new Layer());mix=null;}
            scroll=EditorGUILayout.BeginScrollView(scroll);
            int remove=-1;
            for(int i=0;i<recipe.layers.Count;i++)
            {
                var l=recipe.layers[i];
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label((i+1).ToString("00"),GUILayout.Width(22));
                var c=(AudioClip)EditorGUILayout.ObjectField(l.clip,typeof(AudioClip),false);
                if(c!=l.clip)
                {
                    l.clip=c;
                    l.guid=c?AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c)):"";
                }
                l.mute=GUILayout.Toggle(l.mute,"Mute",EditorStyles.miniButtonLeft,GUILayout.Width(50));
                l.solo=GUILayout.Toggle(l.solo,"Solo",EditorStyles.miniButtonRight,GUILayout.Width(50));
                if(GUILayout.Button("Remove",GUILayout.Width(65)))remove=i;
                EditorGUILayout.EndHorizontal();
                if(!l.clip && !string.IsNullOrEmpty(l.guid))EditorGUILayout.HelpBox("Missing clip "+l.guid,MessageType.Warning);
                l.delayMs=EditorGUILayout.IntSlider("Start (ms)",l.delayMs,0,10000);
                l.gain=EditorGUILayout.Slider("Gain (dB)",l.gain,-48,12);
                l.semitones=EditorGUILayout.Slider("Pitch (semitones)",l.semitones,-12,12);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
            if(remove>=0){recipe.layers.RemoveAt(remove);mix=null;}
            if(EditorGUI.EndChangeCheck())mix=null;
        }

        public static void SmokeTest()
        {
            var clip=AudioClip.Create("Studio smoke",480,1,Rate,false);
            try
            {
                var data=new float[480]; data[0]=.75f;
                if(!clip.SetData(data,0))throw new Exception("Could not prepare test impulse");
                var r=new Recipe{master=0};
                r.layers.Add(new Layer{clip=clip,delayMs=10});
                r.layers.Add(new Layer{clip=clip,delayMs=10});
                var m=Render(r);
                if(m.clipped!=2 || m.first!=480 || !Approximately(m.peak,1.5f))throw new Exception("Mix peak or timing mismatch");
                r.layers[0].solo=true;
                m=Render(r);
                if(m.clipped!=0 || !Approximately(m.peak,.75f))throw new Exception("Solo failed");
                using(var w=new BinaryWriter(new MemoryStream()))
                {
                    Wave(w,m);
                    if(w.BaseStream.Length!=44+960*4)throw new Exception("WAV length mismatch");
                }
                var saved=JsonUtility.FromJson<Recipe>(JsonUtility.ToJson(r));
                if(saved.layers.Count!=2 || !saved.layers[0].solo || saved.layers[0].delayMs!=10)
                    throw new Exception("Preset roundtrip failed");
                PreviewMethod("PlayPreviewClip");
                PreviewMethod("StopAllPreviewClips");
            }
            finally {DestroyImmediate(clip);}
        }
    }
}

