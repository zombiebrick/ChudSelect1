using UnityEngine;

namespace ChudSelect.Frontend
{
    // Reference original sub-assets directly so the game and lobby share just one Daniel.
    public sealed class StageDaniel : ScriptableObject
    {
        public GameObject model;
        public Material[] coat;
        public AnimationClip[] actions;

#if UNITY_EDITOR
        public static StageDaniel Collect()
        {
            const string art="Assets/ChudSelect/Art/";
            const string path=art+"Rat/Daniel.fbx";
            var data=CreateInstance<StageDaniel>();
            data.model=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!data.model) { DestroyImmediate(data); return null; }
            var skin=data.model.GetComponentInChildren<SkinnedMeshRenderer>();
            data.coat=System.Array.ConvertAll(skin.sharedMaterials,
                m=>UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(art+"Daniel "+m.name+".mat"));
            var clips=new System.Collections.Generic.List<AnimationClip>();
            foreach(var item in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                if(item is AnimationClip c && !c.name.StartsWith("__preview__") && c.name.Contains("RAT_"))
                    clips.Add(c);
            data.actions=clips.ToArray();
            return data;
        }
#endif
    }
}
