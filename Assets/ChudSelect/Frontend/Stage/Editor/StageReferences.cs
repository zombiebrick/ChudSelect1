using UnityEditor;
using UnityEngine;

namespace ChudSelect.Frontend
{
    public sealed class StageBuildCheck : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            if(StageReferences.Complete()) return;
            StageReferences.Rebuild();
            if(!StageReferences.Complete())
                throw new UnityEditor.Build.BuildFailedException("Missing Daniel lobby art. Import Daniel and rebind his lobby references.");
        }
    }

    public static class StageReferences
    {
        const string Asset="Assets/ChudSelect/Frontend/Stage/Resources/StageDaniel.asset";

        internal static bool Complete()
        {
            var d=AssetDatabase.LoadAssetAtPath<StageDaniel>(Asset);
            return d && d.model && d.actions!=null && d.actions.Length>=9 && !System.Array.Exists(d.actions,c=>!c)
                && d.coat!=null && d.coat.Length==11 && !System.Array.Exists(d.coat,m=>!m);
        }

        [InitializeOnLoadMethod]
        static void Schedule()
        {
            EditorApplication.delayCall+=Ensure;
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall+=Ensure;
            };
        }

        static void Ensure()
        {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !AssetDatabase.LoadAssetAtPath<StageDaniel>(Asset))
                Rebuild();
        }

        [MenuItem("Chud Select/Rebind lobby Daniel")]
        public static void Rebuild()
        {
            var data=StageDaniel.Collect();
            if(!data) return;
            if(data.actions.Length<9 || System.Array.Exists(data.coat,m=>!m))
            {
                Debug.LogError("Lobby Daniel is missing a clip or material. Rebind after importing his art.");
                Object.DestroyImmediate(data);
                return;
            }
            var old=AssetDatabase.LoadAssetAtPath<StageDaniel>(Asset);
            if(!old) AssetDatabase.CreateAsset(data,Asset);
            else
            {
                EditorUtility.CopySerialized(data,old);
                Object.DestroyImmediate(data);
                AssetDatabase.SaveAssetIfDirty(old);
            }
        }
    }
}


