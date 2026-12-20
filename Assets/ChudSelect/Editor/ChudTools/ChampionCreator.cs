using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace ChudSelect.Editor
{
    public sealed class ChampionCreator : EditorWindow
    {
        const string Champions="Assets/ChudSelect/Champions/";
        const string Checklist="Assets/ChudSelect/Editor/HeroVisualChecklist.cs";
        const string Roster="Assets/ChudSelect/Frontend/FrontDoor.cs";
        string id="",status,report;
        Vector2 scroll;

        [MenuItem("Chud Select/Tools/Champion Creator")]
        static void Open()=>GetWindow<ChampionCreator>("Champion Creator");

        static string[] Roots(string key)=>new[]{Champions+key,"Authoring/Source/"+key,"Docs/Champions/"+key};
        static string Check(string key)
        {
            if(!Regex.IsMatch(key??"", @"\A[a-z][a-z0-9]{0,31}\z"))
                return "Use a lowercase ID starting with a letter, up to 32 letters and digits.";
            if(Regex.IsMatch(key,@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])$"))
                return "This name is reserved on Windows.";
            foreach(string path in Roots(key))
                if(Directory.Exists(path)||File.Exists(path)||File.Exists(path+".meta"))
                    return "Already exists · "+path;
            foreach(string path in new[]{Checklist,Roster})
                if(File.ReadAllText(path).Contains("\""+key+"\""))return "ID already mentioned in "+path;
            return null;
        }
        static Dictionary<string,string> Plan(string key)
        {
            var roots=Roots(key);
            string prefix="Hero"+char.ToUpperInvariant(key[0])+key.Substring(1);
            string ns="ChudSelect.Champions."+prefix;
            return new Dictionary<string,string>{
                [roots[0]+"/"+prefix+"Controller.cs"]=$@"namespace {ns}
{{
    // Advance from the shared solo or host simulation at 60 Hz.
    public sealed class {prefix}Controller
    {{
        public const string Id = ""{key}"";
        public int Tick {{ get; private set; }}
        public void Step()
        {{
            Tick++;
            // Resolve input, cooldowns, contact and recovery here.
        }}
    }}
}}
",
                [roots[0]+"/"+prefix+"View.cs"]=$@"using UnityEngine;

namespace {ns}
{{
    public sealed class {prefix}View : MonoBehaviour
    {{
        public int PresentedTick {{ get; private set; }} = -1;
        public void Present(int tick)
        {{
            if (tick == PresentedTick) return;
            // Consume cast identities and crossed events from the snapshot.
            PresentedTick = tick;
        }}
    }}
}}
",
                [roots[1]+"/README.md"]=$@"# {key} Blender sources

Keep editable blends here. Follow Authoring/README.md. Add a dedicated exporter and audit for this rig. Preview scale, material slots, contacts and clips before publishing to {roots[0]}/Resources/{key}/.
",
                [roots[2]+"/MIGRATION.md"]=$@"# {key} development

Scaffold only. Review AGENTS.md, MIGRATION.md, Docs/SourceMap.md, Docs/Champions/Development.md and Docs/READ_FIRST_VISUALS.md before integration.

- [ ] Define the silhouette, three failure cases and camera baseline.
- [ ] Record Blender audit, export paths, GUIDs and texture rights.
- [ ] Document 60 Hz ability timings, cancellations, recasts and tests.
- [ ] Coordinate roster, shared spawn path, HUD, portrait and network registration.
- [ ] Register {key}, {prefix}View and required assets in {Checklist}.
- [ ] Run the visual checklist in Edit and Play. Capture contact frames in Animation Workshop.
- [ ] Verify audio, casting feedback, host, guest and training separately.

## Evidence and outstanding issues

No tests recorded yet.
"};
        }
        public static void CreateScaffold(string key)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)
                throw new InvalidOperationException("Create in idle Edit mode.");
            var error=Check(key);
            if(error!=null)throw new ArgumentException(error);
            var files=Plan(key);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(string path in Roots(key))Directory.CreateDirectory(path);
                Directory.CreateDirectory(Champions+key+"/Resources/"+key);
                foreach(var pair in files)
                    using(var writer=new StreamWriter(new FileStream(pair.Key,FileMode.CreateNew,FileAccess.Write)))
                        writer.Write(pair.Value);
            }
            finally{AssetDatabase.StopAssetEditing();AssetDatabase.Refresh();}
        }
        public static string Scan()
        {
            var dir=Directory.CreateDirectory("Library/ChudTools");
            string file=Path.Combine(dir.FullName,"Heroes-"+Guid.NewGuid().ToString("N")+".txt");
            HeroVisualChecklist.Capture(file);
            string registry=File.ReadAllText(Checklist);
            using(var writer=File.AppendText(file))
            {
                writer.WriteLine("\nChampion folder coverage · source hints only");
                foreach(string path in Directory.GetDirectories(Champions).OrderBy(x=>x))
                {
                    string key=Path.GetFileName(path);
                    bool known=Regex.IsMatch(registry,"new\\s+Hero\\s*\\(\\s*\"[^\"]*\"\\s*,\\s*\""+Regex.Escape(key)+"\"");
                    writer.WriteLine(key+(known?" · checklist entry found":" · REVIEW missing checklist entry"));
                    if(!File.Exists("Docs/Champions/"+key+"/MIGRATION.md"))writer.WriteLine("  REVIEW missing migration log");
                }
            }
            return file;
        }
        void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("New champion",EditorStyles.boldLabel);
            id=EditorGUILayout.TextField("Champion ID",id);
            string error=Check(id);
            if(error!=null)EditorGUILayout.HelpBox(error,MessageType.Info);
            else
            {
                foreach(string path in Plan(id).Keys)GUILayout.Label(path,EditorStyles.miniLabel);
                GUILayout.Label(Champions+id+"/Resources/"+id,EditorStyles.miniLabel);
            }
            EditorGUILayout.HelpBox("Creates starter scripts and folders. Unity will recompile. Roster, network, checklist and scene registration remain manual.",MessageType.None);
            using(new EditorGUI.DisabledScope(error!=null||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating))
                if(GUILayout.Button("Create scaffold"))
                {
                    try{CreateScaffold(id);status="Created "+id+". Continue in Docs/Champions/"+id+"/MIGRATION.md";id="";}
                    catch(Exception e){status=e.Message;}
                }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Visual review",EditorStyles.boldLabel);
            if(GUILayout.Button("Scan all heroes and save report"))
            {
                try{report=Scan();status=report;}
                catch(Exception e){status=e.Message;}
            }
            if(File.Exists(report)&&GUILayout.Button("Reveal report"))EditorUtility.RevealInFinder(report);
            if(GUILayout.Button("Open manual checklist"))EditorApplication.ExecuteMenuItem("Chud Select/Hero visual checklist");
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            EditorGUILayout.EndScrollView();
        }
        public static void SmokeTest()
        {
            foreach(string invalid in new[]{"","../x","con","COM1","aux","bad/name","rat","pickle"})
                if(Check(invalid)==null)throw new InvalidOperationException("Accepted invalid ID "+invalid);
            var key="probe"+Guid.NewGuid().ToString("N").Substring(0,16);
            var files=Plan(key);
            if(Check(key)!=null||files.Count!=4||files.Keys.Any(p=>!Roots(key).Any(root=>p.StartsWith(root+"/",StringComparison.Ordinal))))
                throw new InvalidOperationException("Scaffold plan is invalid.");
        }
    }
}
