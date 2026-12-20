using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Unity.Profiling;

namespace ChudSelect.Editor
{
    public sealed class PerformanceLab:EditorWindow
    {
        static ProfilerRecorder main,draws,alloc;
        static int last;
        static readonly List<long[]> rows=new List<long[]>();
        static bool active;
        string output="";
        [MenuItem("Chud Select/Tools/Performance Profiler")]
        static void Open()=>GetWindow<PerformanceLab>("Performance");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Editor samples include tooling overhead. Missing counters report -1. Capture stops at 3600 samples.",MessageType.Info);
            using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
                if(GUILayout.Button(active?"Stop capture":"Start capture"))output=Command(active?"stop":"record");
            EditorGUILayout.LabelField(rows.Count+" samples");
            if(rows.Count>0 && GUILayout.Button("Export CSV"))output=Command("export");
            EditorGUILayout.HelpBox(output,MessageType.None);
        }
        void OnInspectorUpdate(){if(active)Repaint();}
        static void Finish()
        {
            if(!active)return;
            active=false;
            EditorApplication.update-=Sample;
            AssemblyReloadEvents.beforeAssemblyReload-=Finish;
            main.Dispose();draws.Dispose();alloc.Dispose();
        }
        static long Read(ProfilerRecorder r)=>r.Valid && r.Count>0?r.LastValue:-1;
        static void Sample()
        {
            if(!EditorApplication.isPlaying || rows.Count>=3600){Finish();return;}
            if(EditorApplication.isPaused || last==Time.frameCount)return;
            last=Time.frameCount;
            rows.Add(new long[]{last,Read(main),Read(draws),Read(alloc)});
        }
        internal static string Command(string action)
        {
            switch(action)
            {
                case "record":
                    Finish();rows.Clear();last=Time.frameCount;
                    main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread");
                    draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                    alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
                    active=true;
                    EditorApplication.update+=Sample;
                    AssemblyReloadEvents.beforeAssemblyReload+=Finish;break;
                case "stop":Finish();break;
                case "status":break;
                case "export":
                    if(rows.Count==0)throw new InvalidOperationException("No samples");
                    Directory.CreateDirectory("Library/ChudTools");
                    string path=Path.GetFullPath($"Library/ChudTools/perf-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.csv");
                    File.WriteAllLines(path,new[]{"frame,main_ns,draw_calls,gc_bytes"}.Concat(rows.Select(r=>string.Join(",",r))));
                    return path;
                default:throw new ArgumentException("Expected record, stop, status or export");
            }
            var timings=rows.Select(r=>r[1]).Where(v=>v>0).OrderBy(v=>v).ToArray();
            return $"recording={active} samples={rows.Count} "+(timings.Length==0?"":$"main p95={timings[(timings.Length-1)*95/100]/1e6:F2}ms");
        }
    }
}
