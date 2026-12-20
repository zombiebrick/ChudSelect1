using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ChudSelect.Editor
{
    // Build this entry point explicitly so unrelated user scenes retain their build order.
    [InitializeOnLoad]
    static class FrontBuild
    {
        const string request="Library/Front.build";
        const string report="Library/Front.buildresult";
        static FrontBuild()
        {
            EditorApplication.delayCall+=()=>{
                if(!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(request);
                Build();
            };
        }
        [MenuItem("Chud Select/Build Windows frontend")]
        static void Build()
        {
            if(BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.WriteAllText(report,"Building Windows player");
            try
            {
                Directory.CreateDirectory("Builds/ChudSelect");
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    target=BuildTarget.StandaloneWindows64,
                    scenes=new[]{"Assets/ChudSelect/Scenes/RatTraining.unity"},
                    locationPathName="Builds/ChudSelect/ChudSelect.exe",
                    options=BuildOptions.CompressWithLz4
                }).summary;
                File.WriteAllText(report,$"{result.result} errors={result.totalErrors} warnings={result.totalWarnings} bytes={result.totalSize}");
            }
            catch(System.Exception e) { File.WriteAllText(report,e.ToString());throw; }
        }
    }
}


