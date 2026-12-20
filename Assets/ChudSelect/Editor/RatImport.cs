using UnityEditor;
using UnityEngine;

namespace ChudSelect.Editor
{
    sealed class RatImport : AssetPostprocessor
    {
        internal const string Folder = "Assets/ChudSelect/Art/Rat/";
        internal const string File = Folder + "Daniel.fbx";
        const string Motion = Folder + "Resources/Motion.fbx";
        void OnPreprocessModel()
        {
            if (assetPath != File && assetPath != Motion) return;
            var m = (ModelImporter)assetImporter;
            m.animationType = ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.preserveHierarchy = true;
            m.optimizeGameObjects = false;
            m.importAnimation = true;
            m.importBlendShapes = true;
            m.importNormals = ModelImporterNormals.Import;
            m.animationCompression = ModelImporterAnimationCompression.Off;
            m.skinWeights = ModelImporterSkinWeights.Custom;
            m.maxBonesPerVertex = 8;
            m.minBoneWeight = .00001f;
            m.useFileScale = true;
            m.globalScale = 1;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (assetPath != File && assetPath != Motion) return;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = clip.name.EndsWith("RAT_Scurry") || clip.name.EndsWith("RAT_Idle");
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }
    }
}
