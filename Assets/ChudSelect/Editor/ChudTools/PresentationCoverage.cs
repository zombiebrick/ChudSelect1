using System;
using System.Linq;
using System.Text;
using ChudSelect.Frontend;
using UnityEditor;
using UnityEngine;

namespace ChudSelect.Editor
{
    internal static class PresentationCoverage
    {
        const string Entry="Assets/ChudSelect/Scenes/RatTraining.unity";
        static void Check(StringBuilder report,string name,Action test)
        {
            try {test();report.AppendLine("PASS "+name);}
            catch(Exception e){report.AppendLine("FAIL "+name+" / "+e.Message);}
        }

        static void Asset<T>(string key) where T:UnityEngine.Object
        {
            if(!Resources.Load<T>(key))throw new InvalidOperationException("Missing "+key);
        }

        static void Daniel()
        {
            var data=Resources.Load<StageDaniel>("StageDaniel");
            var expected=StageDaniel.Collect();
            try
            {
                if(!data || !expected || !data.model || data.model!=expected.model ||
                   data.coat.Any(m=>!m) || !data.coat.SequenceEqual(expected.coat) ||
                   data.actions.Length!=expected.actions.Length || data.actions.Any(c=>!c) ||
                   expected.actions.Except(data.actions).Any())
                    throw new InvalidOperationException("Recheck StageDaniel against imported FBX, clips and materials");
            }
            finally {if(expected)UnityEngine.Object.DestroyImmediate(expected);}
        }

        static void Preview()
        {
            var kit=new RatCombat(new RatTarget());
            HeroStage.DanielPreview(kit,0,0);
            if(kit.Attack!=RatCombat.BiteDuration)throw new Exception("Chomp anticipation");
            HeroStage.DanielPreview(kit,1,.1f);
            if(kit.Plunge<=0 || kit.Attack!=0)throw new Exception("Dive");
            HeroStage.DanielPreview(kit,1,.5f);
            if(kit.Erupt<=0 || kit.Plunge!=0)throw new Exception("Emerge");
            HeroStage.DanielPreview(kit,2,.1f);
            if(kit.N.Drag<=0 || kit.Erupt!=0)throw new Exception("Light");
            HeroStage.DanielPreview(kit,3,.1f);
            if(kit.N.Channel<=0 || kit.N.Drag!=0 || kit.Attack!=0)throw new Exception("Inhale");
            HeroStage.DanielPreview(kit,3,2.1f);
            if(kit.N.Channel!=0)throw new Exception("Return to idle");
        }

        internal static string Run()
        {
            var report=new StringBuilder();
            Check(report,"Gallery slots and mode descriptions",FrontDoor.CheckGallery);
            Check(report,"Daniel imported stage bindings",Daniel);
            Check(report,"Daniel gallery pose inputs",Preview);
            Check(report,"Daniel cigarette HUD and close-up",()=>{
                Asset<GameObject>("packet");Asset<GameObject>("lighter");
                Asset<Texture2D>("PackPhoto");Asset<Texture2D>("DanielHarbour/Insignia");
                Asset<Shader>("RatPack");Asset<Shader>("RatCutout");
            });
            foreach(string id in PartySession.Heroes)
                Check(report,"Checklist assets and HUD / "+id,()=>{
                    HeroVisualChecklist.CheckRegistration(id);
                    Asset<Texture2D>("Aram/Hud/"+id);
                    Asset<Texture2D>(id=="pickle"?"BriarDials":"Aram/Hud/Glyphs"+id);
                });
            Check(report,"Frontend entry scene",()=>{
                if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Entry))throw new Exception(Entry);
            });
            if(EditorBuildSettings.scenes.FirstOrDefault(s=>s.enabled)?.path!=Entry)
                report.AppendLine("REVIEW Saved Build Settings do not start RatTraining. Use Build Windows frontend.");
            foreach(string scene in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/ChudSelect"}).Select(AssetDatabase.GUIDToAssetPath))
                if(scene!=Entry)report.AppendLine("REVIEW Unregistered scene "+scene);
            foreach(string key in new[]{"Hall","SkyIsles","Kacper/titan","Titan/Reach"})
                Check(report,"Stage resource / "+key,()=>Asset<TextAsset>(key));
            foreach(string key in new[]{"Aram/Parish","Titan/Abbey","Titan/Bell","Titan/City","Titan/Shell","Titan/Claw","Titan/Relic","Titan/Splinters","Titan/Hatchling","Titan/Oculus","Titan/Precinct","Titan/Fault","Titan/Basin","Titan/Keep","Titan/Ward","Titan/Keystone","Titan/Talon","Titan/Autumn","Titan/CastlePassage"})
                Check(report,"Map model / "+key,()=>Asset<GameObject>(key));
            return report.ToString();
        }
    }
}
