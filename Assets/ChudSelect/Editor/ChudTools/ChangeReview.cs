using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ChudSelect.Editor
{
    public sealed class ChangeReview : EditorWindow
    {
        const string Report="Library/ChudSelect-Coverage.txt";
        const string Pending="ChudSelect.ChangeReview.Pending";
        Vector2 scroll;
        string report;
        [MenuItem("Chud Select/Tools/Change Review")]
        static void Open()=>GetWindow<ChangeReview>("Change Review");

        [InitializeOnLoadMethod]
        static void Reload()=>Queue();

        internal static void Queue()
        {
            SessionState.SetBool(Pending,true);
            EditorApplication.update-=CheckWhenIdle;
            EditorApplication.update+=CheckWhenIdle;
        }

        static void CheckWhenIdle()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)return;
            EditorApplication.update-=CheckWhenIdle;
            if(!SessionState.GetBool(Pending,false))return;
            try {Verify();}
            catch(Exception e){Debug.LogError(e.Message);}
        }

        public static string Verify()
        {
            string results=GameCoverage.Run()+SavedBindings.Run()+PresentationCoverage.Run();
            string text=DateTime.UtcNow.ToString("u")+"   Offline simulation and project bindings\n"+results+
                "\nSeparate evidence required for changed inputs, HUD, animation, audio, camera, guest replication and builds. See Docs/Tools/ChangeReview.md.";
            File.WriteAllText(Report,text);
            SessionState.SetBool(Pending,false);
            foreach(var window in Resources.FindObjectsOfTypeAll<ChangeReview>())
            {
                window.report=text;
                window.Repaint();
            }
            if(results.Contains("FAIL "))throw new InvalidOperationException("Change Review failed\n"+results);
            return text;
        }

        void OnEnable()=>report=File.Exists(Report)?File.ReadAllText(Report):"No run recorded.";
        void OnGUI()
        {
            EditorGUILayout.LabelField("Game rules across heroes and modes",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Shared requests apply to every player by default. Add a rule for the requested behaviour in GameCoverage.cs. Only use a hero filter for an explicit exception.",MessageType.Info);
            if(SessionState.GetBool(Pending,false))EditorGUILayout.HelpBox("Changes pending. Last report is stale until the editor is idle.",MessageType.Warning);
            if(GUILayout.Button("Run registered rules"))Verify();
            if(GUILayout.Button("Open review guide"))EditorUtility.OpenWithDefaultApp(Path.GetFullPath("Docs/Tools/ChangeReview.md"));
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach(string line in report.Split('\n'))
            {
                if(line.StartsWith("FAIL "))EditorGUILayout.HelpBox(line,MessageType.Error);
                else if(line.StartsWith("REVIEW "))EditorGUILayout.HelpBox(line,MessageType.Warning);
                else EditorGUILayout.LabelField(line,EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();
        }
    }

    sealed class ReviewImports : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] added,string[] deleted,string[] moved,string[] from)
        {
            if(added.Concat(deleted).Concat(moved).Concat(from).Any(path=>path.StartsWith("Assets/",StringComparison.Ordinal)))
                ChangeReview.Queue();
        }
    }

    sealed class ReviewBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder=>0;
        public void OnPreprocessBuild(BuildReport report)
        {
            try {ChangeReview.Verify();}
            catch(Exception e){throw new BuildFailedException(e.Message);}
        }
    }
}
