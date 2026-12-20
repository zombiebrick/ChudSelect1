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
            Check(report,"Shared champion HUD layout",()=>{
                // Guard against a second Titan-specific champion panel even when
                // it uses the same portrait assets. Boss overlays belong in HuntHud.
                string dir=System.IO.Path.Combine(Application.dataPath,"ChudSelect/Frontend/Match");
                string ui=System.IO.File.ReadAllText(System.IO.Path.Combine(dir,"LaneInterface.cs"));
                int start=ui.IndexOf("void DrawLoadout(",StringComparison.Ordinal);
                if(start<0)throw new Exception("Shared loadout missing");
                int end=ui.IndexOf("\n        }",start,StringComparison.Ordinal);
                if(end<0)throw new Exception("Check DrawLoadout method boundary");
                string panel=ui.Substring(start,end-start);
                if(System.Text.RegularExpressions.Regex.IsMatch(panel,@"\b(Titan|HuntVitals|HuntWine)\b"))
                    throw new Exception("Keep Titan overlays separate from the champion panel");
                string arena=System.IO.File.ReadAllText(System.IO.Path.Combine(dir,"OnlineArena.cs"));
                if(!panel.Contains("inventory.Draw(") || !panel.Contains("frameArt") ||
                    !arena.Contains("own.DrawCigaretteHud(") || !arena.Contains("DrawLoadout(w,h,me)"))
                    throw new Exception("Check shared portrait, frame and cigarette handoff");
            });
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
            Check(report,"Shoulder and sprint cameras track forward input",()=>{
                var go=new GameObject("Bearing check"){hideFlags=HideFlags.HideAndDontSave};
                try
                {
                    var lens=go.AddComponent<Camera>();
                    lens.enabled=false;
                    var tracker=new ChampionOrbit.Tracker();
                    foreach(float yaw in new[]{0f,90f,180f,-47f,359f})
                    foreach(float zoom in new[]{3f,7.6f,12f})
                    foreach(float pitch in new[]{-10f,14f,48f})
                    foreach(float shot in new[]{0f,.5f,1f})
                    {
                        ChampionOrbit.ShoulderView(lens,Vector3.up,pitch,yaw,zoom,shot,0);
                        if(Mathf.Abs(Mathf.DeltaAngle(yaw,lens.transform.eulerAngles.y))>.002f)
                            throw new Exception("camera steers away from W");
                        tracker.Tick(lens,Vector3.up,pitch,yaw,zoom,0,true,1f/60);
                        if(Mathf.Abs(Mathf.DeltaAngle(yaw,lens.transform.eulerAngles.y))>.002f)
                            throw new Exception("sprint turns away from W");
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
            });
            Check(report,"Shared elevation follow, landing and relocation",()=>{
                foreach(int hz in new[]{30,60,120})
                {
                    var spring=new ChampionOrbit.Elevation();
                    float last=spring.Follow(8,1f/hz);
                    for(int i=0;i<hz;i++)
                    {
                        float next=spring.Follow(0,1f/hz);
                        if(next>last+.001f || next<0 || last-next>1.5f)throw new Exception("vertical jump at "+hz);
                        last=next;
                    }
                    if(last>.03f || spring.Follow(23,1f/hz,true)!=23)throw new Exception("follow did not settle");
                }
            });
            Check(report,"Maple cutout",()=>Asset<Texture2D>("Titan/October"));
            Check(report,"Maple shader",()=>Asset<Shader>("Titan/Maple"));
            Check(report,"Claw muscle atlas",()=>Asset<Texture2D>("Titan/SystolePaint"));
            Check(report,"Claw material",()=>Asset<Shader>("Titan/Vespers"));
            Check(report,"Brood face paint",()=>Asset<Texture2D>("Titan/BroodFace"));
            foreach(string key in new[]{"Hall","SkyIsles","Kacper/titan","Titan/Reach"})
                Check(report,"Stage resource / "+key,()=>Asset<TextAsset>(key));
            foreach(string key in new[]{"Aram/Parish","Titan/Abbey","Titan/Escarpment","Titan/Caldera","Titan/Bell","Titan/City","Titan/Shell","Titan/Claw","Titan/Relic","Titan/Splinters","Titan/Hatchling","Titan/Oculus","Titan/Precinct","Titan/Fault","Titan/Basin","Titan/Keep","Titan/Ward","Titan/Keystone","Titan/Talon","Titan/Autumn","Titan/CastlePassage","Titan/Fragments"})
                Check(report,"Map model / "+key,()=>Asset<GameObject>(key));
            return report.ToString();
        }
    }
}
