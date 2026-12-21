using UnityEngine;
using UnityEditor;
using ChudSelect.Frontend;
using System.IO;
using UnityEngine.SceneManagement;

namespace ChudSelect.Editor
{
    [InitializeOnLoad]
    static class FrontCheck
    {
        const string flag="Front.Review",result="Library/Front.result";
        static int step,champ;
        static PartySession[] others;
        static int frame;
        static float elapsed;
        static FrontDoor menu;
        static PartySession guest;
        static string failure;
        static FrontCheck()
        {
            EditorApplication.delayCall+=()=>{
                if(File.Exists("Library/Front.test") && !EditorApplication.isPlayingOrWillChangePlaymode)
                { File.Delete("Library/Front.test"); Run(); }
            };
            EditorApplication.playModeStateChanged+=s=>{
                if(!SessionState.GetBool(flag,false)||SessionState.GetBool("Front.Online",false)) return;
                if(s==PlayModeStateChange.EnteredPlayMode)
                {
                    step=champ=0;others=null;frame=-1;failure=null;elapsed=Time.time;
                    Application.logMessageReceived+=Log;
                    EditorApplication.update+=Tick;
                }
                if(s==PlayModeStateChange.ExitingPlayMode)
                {
                    guest?.Dispose();guest=null;
                    if(others!=null)foreach(var g in others)g.Dispose();
                    SessionState.EraseBool(flag);
                    EditorApplication.update-=Tick;
                    Application.logMessageReceived-=Log;
                }
            };
        }
        [MenuItem("Chud Select/Test front door")]
        internal static void Run()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="RatTraining" || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
            {File.WriteAllText(result,"Needs clean RatTraining scene in Edit mode.");return;}
            if(!File.Exists("Assets/ChudSelect/Frontend/Stage/Resources/StageDaniel.asset")) StageReferences.Rebuild();
            Directory.CreateDirectory("Docs/Previews/Front");
            File.WriteAllText(result,"Starting");
            SessionState.SetBool(flag,true);
            EditorApplication.isPlaying=true;
        }
        static void Log(string text,string trace,LogType type)
        {
            if(type==LogType.Exception||type==LogType.Error) failure=failure??(text+" "+trace);
        }
        static void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot("Docs/Previews/Front/"+name+".png");
        }
        static void Next()
        {
            step++; elapsed=Time.time;
            File.AppendAllText(result," "+step);
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            try
            {
                if(failure!=null) throw new System.Exception(failure);
                if(frame==Time.frameCount)return;
                frame=Time.frameCount;
                guest?.Tick(Time.unscaledDeltaTime);
                if(others!=null)foreach(var g in others)g.Tick(Time.unscaledDeltaTime);
                var t=Time.time-elapsed;
                if(t>48) throw new System.Exception("Timed out");
                if(!menu) menu=Object.FindObjectOfType<FrontDoor>();
                if(!menu || !menu.Loaded || t<.45f) return;
                var p=menu.Session;
                switch(step)
                {
                    case 0: if(t<1.6f)return; Shot("Title");Next();break;
                    case 1: menu.Open("profile");step=30;Next();break;
                    case 31: Shot("Profile");step=31;Next();break;
                    case 32: step=1;menu.Open("friends"); Next();break;
                    case 2: Shot("Friends");Next();break;
                    case 3: menu.Open("settings");Next();break;
                    case 4: Shot("Settings");Next();break;
                    case 5:
                        menu.Host(false,true);
                        guest=new PartySession(true);
                        guest.Join("Arthur",menu.Session.Code);
                        Next();break;
                    case 6:
                        if(!guest.Connected || p.Members.Count!=2)return;
                        guest.Pick("crab");guest.Say("Ready for the hunt?");guest.Ready(true);
                        p.Say("Training first!");Next();break;
                    case 7: if(!p.Members[1].Ready||p.Chat.Count<2)return; Shot("Party");Next();break;
                    case 8: menu.Open("mode");Next();break;
                    case 9: Shot("Modes"); Next();break;
                    case 10:
                        menu.Open("");
                        others=new[]{new PartySession(true),new PartySession(true),new PartySession(true)};
                        for(int i=0;i<others.Length;i++)others[i].Join(new[]{"Eleanor","Simon","Agnes"}[i],p.Code);
                        Next();break;
                    case 11:
                        if(p.Members.Count!=5||System.Array.Exists(others,g=>!g.Connected))return;
                        guest.Ready(true);
                        for(int i=0;i<others.Length;i++)
                        {
                            others[i].Pick(new[]{"burger","pickle","kaiser"}[i]);
                            others[i].Ready(true);
                        }
                        Next();break;
                    case 12:
                        if(!p.Members.TrueForAll(m=>m.Id==1||m.Ready)||t<1.1f)return;
                        Shot("Five");Next();break;
                    case 13: p.Ready(true);Next();break;
                    case 14:
                        if(p.Phase!=PartyPhase.Loading||guest.Phase!=PartyPhase.Loading||t<1.1f)return;
                        Shot("Loading");step=17;Next();break;
                    case 18: if(!menu.InGame)return; Next();break;
                    case 19: if(t<1.5f||guest.Phase!=PartyPhase.Playing)return;Shot("Training");Next();break;
                    case 20: menu.Open("pause");step=32;Next();break;
                    case 33: Shot("GameMenu");Next();break;
                    case 34: menu.Open("settings");Next();break;
                    case 35: if(!FrontPrefs.MenuOpen)throw new System.Exception("Missing menu");Shot("GameSettings");Next();break;
                    case 36: menu.Open("");step=20;p.ReturnToLobby();Next();break;
                    case 21:
                        if(menu.InGame||p.Phase!=PartyPhase.Lobby)return;
                        guest.Dispose();guest=null;
                        foreach(var g in others)g.Dispose();
                        others=null;menu.Host(true);champ=1;
                        Next();break;
                    case 22:
                        if(champ==1) { if(t<2.8f)return;Shot("Lobby");step=28;elapsed=Time.time;break; }
                        p.SetMode(champ%2==0?"titan":"aram");menu.Feature(champ);
                        p.Ready(true);if(p.Phase!=PartyPhase.Loading)throw new System.Exception("Additional solo pick");
                        Next();break;
                    case 28: menu.PreviewAbility(3);step=36;Next();break;
                    case 37: Shot("Pose");Next();break;
                    case 38: step=28;p.SetMode("aram");menu.Feature(champ);p.Ready(true);step=22;Next();break;
                    case 23: if(!menu.InGame || t<1.3f)return;Shot("Arena"+champ);Next();break;
                    case 24: p.ReturnToLobby();if(++champ<PartySession.Heroes.Count)step=21;Next();break;
                    case 25: if(menu.InGame)return; p.Leave();Next();break;
                    case 26: if(p.Phase!=PartyPhase.Offline)return;Shot("Return");Next();break;
                    case 27:
                        File.AppendAllText(result," PASS all roster entries. Relay compiled="+PartySession.RelayAvailable);
                        EditorApplication.update-=Tick;
                        EditorApplication.isPlaying=false;break;
                }
            }
            catch(System.Exception e)
            {
                File.AppendAllText(result," FAIL "+e);
                EditorApplication.update-=Tick;
                EditorApplication.isPlaying=false;
            }
        }
    }
}




