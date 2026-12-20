using System.IO;
using Sloan=ChudSelect.Champions.Broccosloan;
using System.Reflection;
using ChudSelect.Frontend;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChudSelect.Editor
{
    [InitializeOnLoad]
    static class AramReview
    {
        const string Key="Aram.Review", Report="Library/Aram.result";
        static bool Showcase=>System.Environment.GetEnvironmentVariable("FILM_SHOWCASE")=="1";
        static bool Film=>System.Environment.GetEnvironmentVariable("FILM_SLOAN")=="1";
        static int ritualSample,wardSample;
        static int frame,step,last,hero,initialHits;
        static float pauseCd;
        static bool secondContact;
        static readonly int[] Roster={3,2,1,4,0,2,2,1,4,3,0};
        static string error;
        static AramReview()
        {
            EditorApplication.delayCall+=()=>{
                if(File.Exists("Library/Aram.test") && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    File.Delete("Library/Aram.test");
                    Run();
                }
            };
            EditorApplication.playModeStateChanged+=state=>{
                if(!SessionState.GetBool(Key,false))return;
                if(state==PlayModeStateChange.EnteredPlayMode)
                {
                    frame=step=hero=0;last=-1;error=null;
                    Application.runInBackground=true;
                    Application.logMessageReceived+=Log;
                    EditorApplication.update+=Tick;
                }
                if(state==PlayModeStateChange.ExitingPlayMode)
                {
                    Application.logMessageReceived-=Log;
                    EditorApplication.update-=Tick;
                }
                if(state==PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.EraseBool(Key);
                    if(SessionState.GetBool("Aram.Automatic",false))
                    {
                        SessionState.EraseBool("Aram.Automatic");
                        EditorApplication.Exit(File.ReadAllText(Report).Contains("PASS")?0:1);
                    }
                }
            };
        }
        public static void Automatic()
        {
            if(SceneManager.GetActiveScene().isDirty)throw new System.Exception("Save scene before review");
            EditorSceneManager.OpenScene(TrainingScene.Path);
            SessionState.SetBool("Aram.Automatic",true);
            Run();
        }
        [MenuItem("Chud Select/Test ARAM lane")]
        static void Run()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.isDirty || scene.path!=TrainingScene.Path || EditorApplication.isPlayingOrWillChangePlaymode)return;
            File.WriteAllText(Report,"Start");
            SessionState.SetBool(Key,true);
            EditorApplication.isPlaying=true;
        }
        static void Log(string message,string trace,LogType type)
        {
            if(type==LogType.Exception || type==LogType.Error)error=error??message+" "+trace;
        }
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Tick()
        {
            if(!EditorApplication.isPlaying || last==Time.frameCount)return;
            last=Time.frameCount;
            try
            {
                if(error!=null || Time.time>270)throw new System.Exception(error??"timeout");
                var menu=Object.FindObjectOfType<FrontDoor>();
                if(!menu || !menu.Loaded)return;
                if(step==0)
                {
                    var sample=new GameObject("Standalone art test");
                    foreach(ParishPiece.Model model in System.Enum.GetValues(typeof(ParishPiece.Model)))
                    {
                        var a=ParishAssets.Spawn(model,sample.transform);
                        var b=ParishAssets.Spawn(model,sample.transform);
                        a.Pose(.016f,4,1);
                        if(a.Kind!=model || !a.GetComponent<Renderer>().sharedMaterial)throw new System.Exception("Missing "+model);
                        if((int)model<2)
                        {
                            var left=a.GetComponent<SkinnedMeshRenderer>();
                            var right=b.GetComponent<SkinnedMeshRenderer>();
                            if(left.sharedMesh!=right.sharedMesh || left.bones[0]==right.bones[0])throw new System.Exception("Skin isolation");
                        }
                    }
                    Object.Destroy(sample);
                    File.AppendAllText(Report," Prefabs");
                    if(Showcase)hero=5;
                    menu.Host(true);menu.Session.SetMode(Showcase?"training":"aram");menu.Feature(Roster[hero]);menu.Session.Ready(true);
                    step++;return;
                }
                if(step==3)
                {
                    if(++frame==16)Shot("Gallery");
                    if(frame<19)return;
                    frame=0;hero=1;step=1;menu.Session.Ready(true);return;
                }
                if(step==2)
                {
                    if(menu.InGame || Object.FindObjectOfType<AramDistrict>())return;
                    if(hero==0)
                    {
                        menu.Feature(Roster[1]);frame=0;step=3;return;
                    }
                    if(!Showcase && ++hero<Roster.Length)
                    {
                        frame=0;step=1;
                        if(hero>=5)menu.Session.SetMode(hero==6?"cove":"training");
                        menu.Feature(Roster[hero]);menu.Session.Ready(true);return;
                    }
                    File.AppendAllText(Report," PASS");
                    EditorApplication.isPlaying=false;
                    return;
                }
                var arena=Object.FindObjectOfType<OnlineArena>();
                if(!arena || !menu.InGame)return;
                var sim=(SharedBattle)typeof(OnlineArena).GetField("battle",Private).GetValue(arena);
                var market=(AramMarket)typeof(OnlineArena).GetField("market",Private).GetValue(arena);
                if(!sim.Ready || sim.Players.Count!=2 || sim.Units.Count!=(hero>=5?0:30))throw new System.Exception("Missing lane");
                frame++;
                if(frame==5)HeroVisualChecklist.Capture("Library/HeroVisual-"+hero+".txt");
                if(frame==5 && sim.Practice)
                {
                    if(market.Open || market.Opening || sim.Request(0,1) || sim.Request(2,0,sim.Me.Augments.Offer(sim.Me,1,0).Id) ||
                        sim.Me.Augments.Count!=0 || sim.Me.Build.Gold!=0)throw new System.Exception("Practice economy enabled");
                }
                if(frame==5 && !sim.Practice)
                {
                    market.Close();
                    if(!market.Opening || !market.Open || sim.Me.Augments.Count!=0)throw new System.Exception("Opening draft dismissed");
                    if(hero==0)Shot("Opening");
                }
                if(frame==7 && !sim.Practice)
                {
                    int choice=hero%3;
                    var offer=sim.Me.Augments.Offer(sim.Me,1,choice);
                    if(offer==null || !sim.Request(2,choice,offer.Id))throw new System.Exception("First choice");
                }
                if(frame==10 && (market.Open || sim.Me.Augments.Count!=(sim.Practice?0:1)))throw new System.Exception("Draft gate still active");
                if(hero>=5)
                {
                    if(frame==11)
                    {
                        if(sim.Lane || sim.Players[1].Champion!=(hero==6?"boss":"dummy") ||
                            arena.GetComponent<ArenaGrade>().LookName!="Moonstone" ||
                            (!sim.Practice && (!sim.Request(0,1) || !sim.Me.Build.Owns(1))))
                            throw new System.Exception("Shared practice setup");
                        if(hero==5)
                        {
                            // In reach after a one-second hold, outside the minimum slam.
                            sim.Players[1].X=sim.Me.X;sim.Players[1].Z=sim.Me.Z+7;
                            for(int n=0;n<5;n++)sim.Step(.25f,0,0,0,true,false,false,0);
                            if(sim.Me.Charges!=1 || sim.Me.Hits!=0)throw new System.Exception("Held slam fired early");
                            sim.Step(.25f,0,0,0,false,false,false,0);
                            sim.Step(.24f,0,0,0,false,false,false,0);
                            if(sim.Me.Charges!=2 || sim.Me.Hits!=1)throw new System.Exception($"Expected one planted slam, state {sim.Me.Charges}, hits {sim.Me.Hits}");
                        }
                        else if(sim.Me.Champion=="pickle")
                        {
                            sim.Step(.018f,0,0,0,false,false,false,3);
                            sim.Step(.018f,0,0,0,true,false,false,1);
                            if(sim.Me.Cd[1]<7 || sim.Me.Bark<=0 || sim.Me.Grove!=0)
                                throw new System.Exception("Practice has a different Sloan kit");
                        }
                    }
                    if(frame==12 && hero==5)Shot("RipWindow");
                    if(frame==13 && hero==5)
                    {
                        sim.Step(.14f,0,0,0,false,false,false,0);
                        Shot("RipClosing");
                    }
                    if(frame==14 && hero==5)
                    {
                        sim.Step(.018f,0,0,0,false,false,false,1);
                        if(sim.Me.Charges!=0 || sim.Me.Cd[1]<7)throw new System.Exception("Rip from idle failed");
                    }
                    if(frame==15 && hero==5)
                    {
                        if(audit==null)audit=StrokeAudit();
                        if(audit.MoveNext()){frame--;return;}
                        audit=null;
                    }
                    if(hero==5 && frame==20)
                    {
                        var dummy=sim.Players[1];
                        dummy.X=sim.Me.X;dummy.Z=sim.Me.Z+2;
                        for(int i=0;i<400 && dummy.RootTicks==0;i++)
                        {
                            bool tap=i%80==0;
                            sim.Step(1f/60,0,0,0,tap,false,false,0,click:tap);
                        }
                        if(dummy.LastMagicBonus<=0)throw new System.Exception("Missing mark damage");
                    }
                    if(hero==5 && frame==22)Shot("RootBurst");
                    if(frame==28)Shot((hero==6?"Cove":"Trial")+sim.Me.Champion);
                    if(hero==5 && Showcase && frame==28)
                    {
                        for(int i=0;i<185;i++)sim.Step(1f/60,0,0,0,false,false,false,0);
                        sim.Players[1].X=sim.Me.X+1;sim.Players[1].Z=sim.Me.Z+2;
                        Time.captureFramerate=30;OnlineArena.SloanRecording=0;
                    }
                    if(hero==5 && Showcase && frame>=29)
                    {
                        int reel=OnlineArena.SloanRecording;
                        if(reel==170 && sim.Me.Charges!=1)throw new System.Exception("Premature slam");
                        if(reel==196 && sim.Me.Charges!=2)throw new System.Exception("Slam did not land");
                        if(reel==268 && sim.Me.Canopy<=0)throw new System.Exception("Shield absent");
                        if(reel==491 && sim.Me.Ritual<=0)throw new System.Exception("No ritual");
                        if(reel==600 && sim.Me.Life<=0)throw new System.Exception("No walk");
                        if(reel==1120 && sim.Me.Return<=0)throw new System.Exception("Return absent");
                        var lens=Camera.main.transform;
                        var feet=new Vector3(sim.Me.X,0,sim.Me.Z);
                        bool side=reel>=575 && reel<1109;
                        var eye=side?feet+new Vector3(7,3.3f,7.5f):lens.position;
                        var target=side?feet+new Vector3(0,2.1f,1.35f):eye+lens.forward*10;
                        if(reel==1090 || reel==175 || reel==341)Shot("WardenHUD"+reel);
                        if(reel>=193 && reel<=207 && reel%2==1)
                            Detail("GroundTear"+reel,feet+new Vector3(6,9,3),feet+new Vector3(0,0,5));
                        if(reel==148 || reel==175 || reel==182)
                            Detail("HeldSide"+reel,feet+new Vector3(6,2.2f,.16f),feet+new Vector3(0,1.77f,0));
                        Detail("AwakeShow"+reel.ToString("000"),eye,target);
                        if(++OnlineArena.SloanRecording<1248){frame--;return;}
                        OnlineArena.SloanRecording=-1;Time.captureFramerate=0;
                        if(sim.Me.Protected)throw new System.Exception("Sloan still locked");
                        File.AppendAllText(Report," Showcase");
                        menu.Session.ReturnToLobby();step++;return;
                    }
                    if(hero==5 && Film && frame==28)wardSample=-15;
                    if(hero==5 && Film && frame==29 && wardSample<113)
                    {
                        if(wardSample==-15)
                        {
                            Time.captureFramerate=30;
                            for(int i=0;i<95;i++)sim.Step(1f/60,0,0,0,false,false,false,0);
                            sim.Players[1].X=sim.Me.X+3;
                            sim.Players[1].Z=sim.Me.Z+1;
                        }
                        if(wardSample<0){wardSample++;frame--;return;}
                        if(wardSample==0)sim.Step(.034f,0,0,0,false,false,false,3);
                        ScreenCapture.CaptureScreenshot("Library/WardTake"+(wardSample++).ToString("000")+".png");
                        frame--;
                        return;
                    }
                    if(hero==5 && frame>=30)
                    {
                        if(frame==30)
                        {
                            ritualSample=0;
                            if(Film)Time.captureFramerate=30;
                            for(int i=0;i<100;i++)sim.Step(1f/60,0,0,0,false,false,false,0);
                            sim.Step(.035f,0,0,0,false,false,false,4);
                        }
                        if(frame>850)throw new System.Exception("Ritual playback timed out");
                        int age=Sloan.PickleCombat.RitualTicks-sim.Me.Ritual;
                        if(Film)
                        {
                            int movie=frame-30;
                            int grown=Sloan.PickleCombat.RitualTicks/2;
                            int active=movie-grown;
                            if(active==13 || active==46)sim.Step(1f/60,0,0,0,true,false,false,0,click:true);
                            if(active==78)sim.Step(1f/60,0,0,0,false,false,false,1);
                            if(active==132)sim.Step(.035f,0,0,0,false,false,false,4);
                            if(active<256)
                            {
                                var cam=Camera.main;
                                Detail("Awake"+movie.ToString("000"),cam.transform.position,
                                    cam.transform.position+cam.transform.forward*10);
                            }
                            if(active==140 && sim.Me.Return<=0)throw new System.Exception("No Warden release");
                            if(active==256 && sim.Me.Protected)throw new System.Exception("Return still protected");
                        }
                        if(ritualSample<13 && age>=ritualSample*(Sloan.PickleCombat.RitualTicks-12)/12)
                        {
                            if(!Film)Shot("Heart"+ritualSample);
                            ritualSample++;
                            return;
                        }
                        if(ritualSample<13 || (!Film && sim.Me.Life<=0))return;
                        if(Film && frame<30+Sloan.PickleCombat.RitualTicks/2+256)return;
                        if(Film)Time.captureFramerate=0;
                        Shot("Grown");
                    }
                    if(frame>=30){menu.Session.ReturnToLobby();step++;}
                    return;
                }
                if(frame==10 && (sim.Units[6].Champion!="chuddle" || sim.Units[7].Champion!="knight" ||
                    sim.Units[6].Hp<=0 || sim.Units[7].Hp<=0))throw new System.Exception("Missing first wave");
                if(frame==10)
                {
                    if(hero==0)
                    {
                        var faceMap=Resources.Load<Texture2D>("AramProps/ChuddleFace");
                        var shader=Resources.Load<Shader>("AramProps/ChuddleJade");
                        var thicket=Resources.Load<Shader>("Aram/Thicket");
                        if(!faceMap || faceMap.mipmapCount<2 || !shader || !shader.isSupported || !thicket || !thicket.isSupported ||
                            ShaderUtil.ShaderHasError(shader) || ShaderUtil.ShaderHasError(thicket))
                            throw new System.Exception("Chuddle or thicket material import");
                        File.AppendAllText(Report," Jade+Thicket");
                        foreach(string sound in new[]{"strike","rumble","clack","wood","glint","grip","crack","heartbeat"})
                            if(!(AudioClip)typeof(OnlineArena).GetField(sound,Private).GetValue(arena))
                                throw new System.Exception("Missing sound "+sound);
                        foreach(string cue in new[]{"warning","blast","coin"})
                        {
                            var clip=(AudioClip)typeof(OnlineArena).GetField(cue,Private).GetValue(arena);
                            var pcm=new float[clip.samples];
                            if(!clip.GetData(pcm,0))continue;
                            float peak=0;
                            foreach(float sample in pcm)peak=Mathf.Max(peak,Mathf.Abs(sample));
                            File.AppendAllText(Report," "+cue+"="+peak.ToString("0.00"));
                            if(peak>1 || peak<.01f)throw new System.Exception("Clipped or silent signal");
                        }
                    }
                    if(!sim.Request(0,2) || !sim.Request(0,3) || !sim.Request(0,4))throw new System.Exception("Purchase");
                    var grade=Object.FindObjectOfType<TrainingPlayer>().view.GetComponentInChildren<UnityEngine.Rendering.Volume>();
                    if(!grade || grade.sharedProfile.name!="Cold salt / firelight")throw new System.Exception("Missing trial grade");
                }
                if(frame==37)
                {
                    var inventory=(AramInventory)typeof(OnlineArena).GetField("inventory",Private).GetValue(arena);
                    var old=RenderTexture.active;
                    var face=new Texture2D(128,128,TextureFormat.RGBA32,false);
                    try
                    {
                        RenderTexture.active=inventory.ReviewFace;
                        face.ReadPixels(new Rect(64,64,128,128),0,0);
                        face.Apply();
                        int covered=System.Array.FindAll(face.GetPixels32(),pixel=>pixel.a>100).Length;
                        File.AppendAllText(Report," "+sim.Me.Champion+" pixels="+covered);
                        if(covered<2200)throw new System.Exception("Portrait empty "+sim.Me.Champion);
                    }
                    finally {RenderTexture.active=old;Object.Destroy(face);}
                }
                if(hero!=0)
                {
                    if(frame==14){sim.Me.Z=-25;typeof(OnlineArena).GetField("yaw",Private).SetValue(arena,180f);}
                    if(frame==38)Shot(sim.Me.Champion);
                    if(sim.Me.Champion=="pickle" && frame>=39)
                    {
                        var s=sim.Me;
                        var enemy=sim.Players[1];
                        if(frame==39)
                        {
                            s.X=enemy.X=0;s.Z=-15;enemy.Z=-12;
                            enemy.Stun=1.35f;
                            initialHits=s.Hits;
                            typeof(OnlineArena).GetField("yaw",Private).SetValue(arena,0f);
                            typeof(OnlineArena).GetField("bodyYaw",Private).SetValue(arena,0f);
                            sim.Step(.12f,0,0,0,true,false,false,1);
                            s.Stun=2;pauseCd=s.Cd[0];
                            if(s.Cd[1]<6)throw new System.Exception("Upheaval did not start");
                        }
                        if(frame==44)
                        {
                            if(s.Cd[1]<6 || s.Hits!=initialHits || Mathf.Abs(s.Cd[0]-pauseCd)>.001f)
                                throw new System.Exception($"Stun displaced Q {s.Cd[1]} {s.Hits-initialHits} {s.Cd[0]} {pauseCd}");
                            Shot("SloanPause");
                        }
                        if(frame==46)s.Stun=0;
                        if(frame>=48 && frame<98 && s.Hits>initialHits)
                        {
                            if(s.Hits!=initialHits+1)throw new System.Exception("Duplicate impact");
                            Shot("SloanHit");
                            File.AppendAllText(Report," QResume");
                            frame=101;
                            return;
                        }
                        if(frame==98)throw new System.Exception("No resumed hit");
                        if(frame<100)return;
                        var blade=Object.FindObjectOfType<ChudSelect.Champions.Broccosloan.PickleController>();
                        if(!blade || blade.StoneContacts==0)
                        {
                            if(frame>160)throw new System.Exception("No blade contact");
                            return;
                        }
                        if(frame<170)
                        {
                            secondContact=false;Shot("StoneLeft");frame=170;
                            return;
                        }
                        if(frame==172){enemy.Stun=4;Shot("StoneDust");sim.Step(.017f,0,0,0,false,false,false,3);}
                        if(frame==171)Detail("StoneBurst",new Vector3(-4,2,s.Z+.3f),new Vector3(0,.65f,s.Z+1.65f));
                        if(frame==175)
                        {
                            Detail("StoneSide",new Vector3(4,1.65f,s.Z-.5f),new Vector3(0,.58f,s.Z+1.6f));
                            enemy.X=8;
                        }
                        if(frame>=176 && blade.StoneContacts==1 && s.Cd[0]<=0)sim.Step(.017f,0,0,0,true,false,false,0,2,true);
                        if(blade.StoneContacts==1 && frame<300)return;
                        if(blade.StoneContacts<2)throw new System.Exception("Missing backswing");
                        if(!secondContact){secondContact=true;frame=240;return;}
                        if(frame==241)Shot("StoneRight");
                        if(frame<246)return;
                        if(frame==246)
                        {
                            if(s.Canopy<=0 || s.Bark<=0)throw new System.Exception("No leaf shield");
                            Shot("Leafburst");
                        }
                        if(frame==247)Detail("StoneScar",new Vector3(-3,3,s.Z+3),new Vector3(0,.3f,s.Z+2));
                        if(frame==248)
                        {
                            foreach(var key in new[]{"Jump","Land","Wind","Birds","Wildlife"})
                                if(!Sloan.SloanMix.Clip(key))throw new System.Exception("Missing mix cue "+key);
                            arena.GetComponent<SwordAudition>().ReviewOpen=true;
                            arena.GetComponent<SwordAudition>().Show();
                        }
                        if(frame==250)Shot("Mixer");
                        if(frame==252)
                        {
                            var mixer=arena.GetComponent<SwordAudition>();
                            if(!mixer.Open)throw new System.Exception("Mixer closed");
                            mixer.ReviewOpen=false;
                            mixer.enabled=false;
                            mixer.enabled=true;
                        }
                        if(frame>880)throw new System.Exception("Missing burst");
                        if(frame<248)return;
                        if(frame<560 && s.Canopy>0 && s.Canopy<.78f){Shot("LeafWarning");frame=560;return;}
                        if(s.Burst==0)return;
                        if(frame<850){frame=850;return;}
                        if(frame==853)Shot("LeafExplosion");
                        if(frame<855)return;
                        File.AppendAllText(Report," StonePair");frame=100;
                        File.AppendAllText(Report,$" windup={arena.CombatWindups} contact={arena.CombatContacts} freeze={arena.ControlFreezes} resume={arena.ControlResumes}");
                        if(arena.CombatWindups==0 || arena.CombatContacts==0 || arena.ControlFreezes==0 || arena.ControlResumes==0)
                            throw new System.Exception("Missing Sloan combat foley");
                    }
                    if(frame==43 || frame==100){menu.Session.ReturnToLobby();step++;}
                    return;
                }
                if(frame==13)Shot("Spawn");
                if(frame==27)Detail("NatureTower",new Vector3(6,3,-39),new Vector3(0,3,-30));
                if(frame==28)Detail("ParishTower",new Vector3(-6,3,21),new Vector3(0,3,30));
                if(frame==31)Detail("NatureCore",new Vector3(-6,3,-92),new Vector3(0,2,-86));
                if(frame==32)Detail("ParishCore",new Vector3(-5,3,78),new Vector3(0,2,86));
                if(frame==20)Detail("Wares",new Vector3(6.1f,1.72f,99.13f),new Vector3(6.53f,1.49f,100.3f));
                if(frame==18)Detail("Doctor",new Vector3(4.22f,2.42f,97.4f),new Vector3(5,2.28f,101));
                if(frame==17)Detail("Hollow",new Vector3(-3,2.8f,-92),new Vector3(-5,3.15f,-102));
                if(frame==19)Detail("Belfry",new Vector3(2,3,93),new Vector3(5,3,101));
                if(frame==12)Detail("FordEarly",new Vector3(6,3.3f,-72),new Vector3(0,.65f,-79));
                if(frame==14 || frame==16 || frame==29 || frame==34)
                {
                    var u=sim.Units[frame==14?6:frame==16?7:frame==34?8:9];
                    var focus=new Vector3(u.X,frame==14?.8f:1.08f,u.Z);
                    if(frame==34)
                    {
                        var edge=sim.Units[10];
                        if(edge.Hp>0)focus=new Vector3(edge.X,.76f,edge.Z);
                        Detail("Scuttle",focus+new Vector3(-1.34f,.62f,3.22f),focus-Vector3.up*.13f);
                    }
                    else Detail(frame==14?"Chuddle":frame==16?"Knights":"Vanguard",focus+new Vector3(Mathf.Sign(u.X)*(frame==29?2.3f:1.7f),1.05f,frame==14?3.55f:-4.1f),focus);
                }
                if(frame==15)typeof(AramMarket).GetProperty("Open").SetValue(market,true);
                if(frame==16)typeof(AramMarket).GetField("tab",Private).SetValue(market,1);
                if(frame==17)Shot("Catalogue");
                if(frame==18)typeof(AramMarket).GetField("tab",Private).SetValue(market,2);
                if(frame==19)Shot("Sets");
                if(frame==20)typeof(AramMarket).GetField("tab",Private).SetValue(market,0);
                if(frame==21)Shot("Shop");
                if(frame==22)typeof(AramMarket).GetField("selected",Private).SetValue(market,23);
                if(frame==24)Shot("Recipe");
                if(frame==23)
                {
                    var click=new Event{type=EventType.MouseDown,button=1,mousePosition=new Vector2(20,20)};
                    int gold=sim.Me.Build.Gold;
                    typeof(AramMarket).GetMethod("BuyPart",BindingFlags.Static|BindingFlags.NonPublic)
                        .Invoke(null,new object[]{sim,new Rect(0,0,44,66),5,true,click});
                    if(!sim.Me.Build.Owns(5) || !sim.Me.CanUndo || (int)typeof(AramMarket).GetField("selected",Private).GetValue(market)!=23 ||
                        !sim.Request(3,0) || sim.Me.Build.Gold!=gold || sim.Me.Build.Owns(5))throw new System.Exception("Right click / undo");
                    File.AppendAllText(Report," RightClickUndo");
                    if(!sim.Request(4,23) || sim.Me.Build.Gold>=gold || !sim.Request(3,0) || sim.Me.Build.Gold!=gold)
                        throw new System.Exception("Quick basket");
                    File.AppendAllText(Report," BasketUndo");
                }
                if(frame==26)
                {
                    var district=Object.FindObjectOfType<AramDistrict>();
                    int merchants=0;
                    foreach(var skin in district.GetComponentsInChildren<SkinnedMeshRenderer>())
                        if((skin.name=="AshKeeper" || skin.name=="MossKeeper") && skin.sharedMesh.blendShapeCount==3)merchants++;
                    if(merchants!=2 || !arena.GetComponent<AramWildlife>())throw new System.Exception("Merchant or wildlife import");
                    File.AppendAllText(Report," Merchants");
                }
                if(frame==25){sim.Me.Level=3;typeof(AramMarket).GetField("vows",Private).SetValue(market,true);}
                if(frame==30)Shot("Draft");
                if(frame==35){market.Close();sim.Me.X=4;sim.Me.Z=-50;}
                if(frame==38)
                {
                    var cycle=arena.GetComponent<ArenaGrade>();
                    if(!cycle || cycle.LookName!="Moonstone")throw new System.Exception("Moonstone default");
                    cycle.SelectLook(1);
                }
                if(frame==40)Shot("Sunbreak");
                if(frame==41)arena.GetComponent<ArenaGrade>().CycleLook();
                if(frame==43)Shot("Moonstone");
                if(frame==44)
                {
                    var cycle=arena.GetComponent<ArenaGrade>();
                    for(int i=0;i<7;i++)cycle.CycleLook();
                    if(cycle.LookName!="Moonstone" || sim.Me.Augments.Count!=1)throw new System.Exception("Camera cycle");
                    File.AppendAllText(Report," F7");
                }
                if(frame==47)Detail("Woods",new Vector3(4,3.25f,-34),new Vector3(-5,4,-66));
                if(frame==50)Detail("Forest",new Vector3(-3,2.2f,-48),new Vector3(-15,4,-64));
                if(frame==51)Detail("Ford",new Vector3(6,3.3f,-72),new Vector3(0,.65f,-79));
                if(frame==52)Detail("River",new Vector3(-8,2,-74),new Vector3(5,1,-80));
                if(frame==53){sim.Me.X=0;sim.Me.Z=-79;}
                if(frame==55)Detail("Splash",new Vector3(3.6f,2.6f,-74),new Vector3(0,.84f,-79));
                if(frame==59)Detail("Wake",new Vector3(3,3,-74),new Vector3(0,.6f,-79));
                if(frame==60)
                {
                    if(arena.GetComponent<ParishAir>().Impacts<5)throw new System.Exception("Missing river interactions");
                    File.AppendAllText(Report," RiverImpact");
                    sim.Me.X=4;sim.Me.Z=-50;
                }
                if(frame==60)arena.ReviewScoreboard=true;
                if(frame==62)Shot("Scoreboard");
                if(frame==63)arena.ReviewScoreboard=false;
                if(frame==64)Shot("Wild");
                if(frame==65){sim.Me.Z=-6;sim.Me.X=0;}
                if(frame==80)sim.Me.Hp-=185;
                if(frame==81)Shot("Damage");
                if(frame==84)Shot("Centre");
                if(frame==85)sim.Me.Stun=.5f;
                if(frame==86)Shot("Stun");
                if(frame==87){sim.Me.Z=36;sim.Me.X=-5;}
                if(frame==110)Shot("City");
                if(frame==114){sim.Me.Z=78;sim.Me.X=4;}
                if(frame==136)Shot("Chapel");
                if(frame==119)Shot("Danger");
                if(frame==142)
                {
                    sim.Me.X=-4;sim.Me.Z=42;sim.Me.Hp=sim.Me.MaxHp;
                    sim.Players[1].Z=82;
                    typeof(OnlineArena).GetField("pitch",Private).SetValue(arena,3f);
                }
                if(frame==164)Shot("Skyline");
                if(frame==168)
                {
                    sim.Me.X=4;sim.Me.Z=51;
                    typeof(OnlineArena).GetField("yaw",Private).SetValue(arena,61f);
                    typeof(OnlineArena).GetField("pitch",Private).SetValue(arena,9f);
                }
                if(frame==182)Detail("Street",new Vector3(5,2.6f,50),new Vector3(14,3.1f,57));
                if(frame==186)Detail("Alley",new Vector3(9,1.8f,51),new Vector3(20,3.3f,51));
                if(frame==189)Detail("Village",new Vector3(-6,2.6f,69),new Vector3(-15,2.8f,77));
                if(frame==192)Shot("Cottages");
                if(frame>=197 && frame<213)
                {
                    int index=frame-197;
                    float z=-91+26*(index/2), direction=index%2==0?1:-1;
                    var eye=new Vector3(direction*4,3.45f,z);
                    Detail("Walk"+index.ToString("00"),eye,new Vector3(-2*direction,2.35f,z+direction*17));
                }
                if(frame==213)
                {
                    ReviewAudio(arena);
                    menu.Session.ReturnToLobby();step++;
                }
            }
            catch(System.Exception e)
            {
                if(Showcase){OnlineArena.SloanRecording=-1;Time.captureFramerate=0;}
                File.AppendAllText(Report," FAIL "+e);
                EditorApplication.isPlaying=false;
            }
        }
        // Export a mono audition at the in-game gains, independent of device volume.
        // This checks the clip data and gain staging, not speaker hardware or spatial rolloff.
        static void ReviewAudio(OnlineArena arena)
        {
            const int rate=24000;
            float[] mix=new float[rate*15];
            var weather=arena.GetComponent<ParishAir>();
            void Add(object owner,string name,float time,float gain)
            {
                var clip=owner==null?Sloan.SloanMix.Clip(name):(AudioClip)owner.GetType().GetField(name,Private).GetValue(owner);
                if(!clip || clip.samples<=0)throw new System.Exception("Missing "+name);
                var samples=new float[clip.samples*clip.channels];
                if(!clip.GetData(samples,0))throw new System.Exception("Unreadable "+name);
                int start=(int)(time*rate);
                float peak=0;
                for(int j=0;start+j<mix.Length;j++)
                {
                    float cursor=j*(clip.frequency/(float)rate);
                    int n=(int)cursor;
                    if(n+1>=clip.samples)break;
                    float sample=0;
                    for(int k=0;k<clip.channels;k++)
                        sample+=Mathf.Lerp(samples[n*clip.channels+k],samples[(n+1)*clip.channels+k],cursor-n)/clip.channels;
                    peak=Mathf.Max(peak,Mathf.Abs(sample));
                    mix[start+j]+=gain*sample;
                }
                if(peak<.001f || float.IsNaN(peak))throw new System.Exception("Silent "+name);
            }
            Add(arena,"wood",.1f,.27f);
            Add(arena,"coin",.6f,.52f);Add(arena,"clack",.6f,.11f);
            Add(arena,"glint",1.4f,.4f);
            Add(arena,"warning",2.3f,.75f);
            Add(arena,"blast",2.86f,.69f);Add(arena,"rumble",2.86f,.36f);
            Add(arena,"strike",3.8f,.39f);Add(arena,"grip",4.2f,.32f);
            Add(arena,"crack",4.6f,.24f);Add(arena,"heartbeat",4.9f,.23f);
            Add(weather,"brook",5,.22f);Add(weather,"spray",5.8f,.71f);Add(weather,"spray",6.6f,.46f);
            // Separate the combat examples so individual stages are audible.
            Add(null,"Cast",9,.16f);
            Add(arena,"strike",9.28f,.39f);Add(arena,"ice",9.28f,.26f);
            Add(arena,"snap",9.68f,.24f);Add(arena,"release",9.68f,.17f);
            Add(null,"Crack",10.1f,.26f);Add(null,"Firm",10.1f,.18f);
            Add(arena,"slide",10.96f,.105f);
            Add(arena,"turn",11.6f,.29f);Add(arena,"grip",11.6f,.13f);
            Add(arena,"crack",11.683f,.39f);Add(arena,"weight",11.683f,.31f);
            Add(arena,"clawRush",12.4f,.125f);Add(arena,"shellHit",12.472f,.119f);
            Add(arena,"bladeRush",12.95f,.088f);Add(arena,"brickHit",13.022f,.119f);
            Add(arena,"towerFall",13.6f,.25f);
            float peak=0;
            foreach(float sample in mix)peak=Mathf.Max(peak,Mathf.Abs(sample));
            File.AppendAllText(Report," MixPeak="+peak.ToString("0.00"));
            if(peak>=1)throw new System.Exception("Audio review clipped");
            using(var file=new BinaryWriter(File.Create("Library/AramAudio.wav")))
            {
                file.Write(0x46464952);file.Write(36+mix.Length*2);file.Write(0x45564157);
                file.Write(0x20746d66);file.Write(16);file.Write((short)1);file.Write((short)1);
                file.Write(rate);file.Write(rate*2);file.Write((short)2);file.Write((short)16);
                file.Write(0x61746164);file.Write(mix.Length*2);
                foreach(float sample in mix)file.Write((short)(sample*32767));
            }
        }
        static System.Collections.IEnumerator audit;
        static System.Collections.IEnumerator StrokeAudit()
        {
            var go=new GameObject("Stroke audit");
            go.transform.position=new Vector3(5,0,1);
            try
            {
                var blade=go.AddComponent<Sloan.PickleController>();
                using(var trace=new StreamWriter("Library/BladeTrace.csv"))
                {
                    trace.WriteLine("stroke,tick,x,y,z");
                    bool record=System.Environment.GetEnvironmentVariable("RECORD_EARTHBREAKER")=="1";
                    var state=blade.State;
                    for(int pass=0;pass<3;pass++)
                    {
                        bool cancel=pass==2;
                        int planted=0;
                        for(int tick=0;tick<310;tick++)
                        {
                            bool rip=cancel && planted==15 && state.Embedded;
                            bool hold=tick==0 || tick==66 || pass!=0 && tick>=132 && tick<198;
                            blade.Step(new Sloan.Command{Attack=hold,Click=tick==0 || tick==66 || tick==132,Aim=System.Numerics.Vector2.UnitY,
                                Cast=rip?Sloan.Button.Q:Sloan.Button.None},System.Array.Empty<Sloan.Enemy>());
                            if(record && pass==2 && tick%2==0)
                            {
                                yield return null;
                                float drift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(223,265,tick));
                                Detail("Reel"+(tick/2).ToString("000"),new Vector3(11.5f+2*drift,2.7f+drift,4-3*drift),
                                    new Vector3(5,2,1.4f+3*drift));
                            }
                            if(rip && state.Combo!=6)throw new System.Exception("Extraction cancel failed");
                            if(state.Embedded)planted++;
                            if(pass==2 && tick==257)
                            {
                                yield return null;
                                Detail("Fault",new Vector3(12,3.3f,1),new Vector3(5,1,6));
                            }
                            if(state.Action!=Sloan.ActionId.Blade)
                            {
                                if(pass==2 && tick<(record?282:258))continue;
                                if(tick<205)throw new System.Exception("Dropped chain");
                                break;
                            }
                            int f=state.BladeAge,stroke=state.Combo;
                            var p=blade.BladeTip-go.transform.position;
                            if(state.Charging && tick==159)File.AppendAllText(Report," edge="+blade.BladeEdgeDown.ToString("F3"));
                            if(p.y<-.005f)throw new System.Exception($"Sword below ground {stroke}/{f} {p.y}");
                            trace.WriteLine(System.FormattableString.Invariant($"{stroke},{f},{p.x},{p.y},{p.z}"));
                            bool sample=pass==0 && (f==12 || f==26 || f==36 || f==52 || f==Sloan.PickleCombat.Contact(stroke) || f==Sloan.PickleCombat.Length(stroke)-4)
                                || pass==1 && stroke<=2 && f==19
                                || pass==1 && stroke==4 && (f==14 && tick==159 || f==29 || f==41 || f==51 || f==73 || f==86)
                                || pass==2 && stroke==6 && (f==1 || f==14 || f==22 || f==31);
                            if(sample)
                            {
                                yield return null;
                                Detail("Strike"+state.VisualStroke+"_"+f,new Vector3(11,2.65f,4),new Vector3(5,2,1.4f));
                            }
                        }
                        if(planted!=(pass==0?0:cancel?15:39))throw new System.Exception("Incorrect embed "+planted);
                        for(int idle=0;idle<90;idle++)
                        {
                            blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                            if(pass==1 && (idle==4 || idle==12 || idle==23))
                            {
                                yield return null;
                                Detail("Recovery"+idle,new Vector3(11,2.65f,4),new Vector3(5,2,1.4f));
                            }
                        }
                    }
                    for(int tick=0;tick<124;tick++)
                    {
                        blade.Step(new Sloan.Command{Cast=tick==0 || tick==78?Sloan.Button.E:Sloan.Button.None,
                            Aim=System.Numerics.Vector2.UnitY,ThrowRange=6},System.Array.Empty<Sloan.Enemy>());
                        if(tick==32 || tick==63 || tick==84 || tick==99)
                        {
                            yield return null;
                            var at=go.transform.position;
                            Detail("Hook"+tick,at+new Vector3(6,3.2f,-3),at+new Vector3(0,1,tick<80?3:1));
                        }
                    }
                    for(int idle=0;idle<440;idle++)blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                    bool resumed=false;
                    for(int tick=0;tick<160;tick++)
                    {
                        bool tap=state.VaultWindow>0 || state.Vaulting && state.QFrame==Sloan.PickleCombat.CatchHit+8;
                        blade.Step(new Sloan.Command{Cast=tick==0 || tick==37?Sloan.Button.E:Sloan.Button.None,
                            Click=tap,Aim=System.Numerics.Vector2.UnitY,ThrowRange=4.5f},System.Array.Empty<Sloan.Enemy>());
                        int age=state.QFrame-Sloan.PickleCombat.CatchHit;
                        resumed=state.Action==Sloan.ActionId.Blade && state.BladeAge==10;
                        if(resumed || state.Vaulting && (age==1 || age==19 || age==34 || age==47))
                        {
                            yield return null;
                            var at=go.transform.position;
                            Detail(resumed?"Rejoin":"Vault"+age,at+new Vector3(6,2.65f,3),at+new Vector3(0,1.8f,.4f));
                        }
                        if(resumed)break;
                    }
                    if(!resumed)throw new System.Exception("E follow-up tap lost");
                    for(int idle=0;idle<150;idle++)blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                    var plantedTip=Vector3.zero;
                    float driftMax=0,low=100,high=-100;
                    for(int i=0;i<155;i++)
                    {
                        blade.Step(new Sloan.Command{Click=i==0 || i==96,Aim=System.Numerics.Vector2.UnitY,
                            Move=i>=104?System.Numerics.Vector2.UnitX:System.Numerics.Vector2.Zero},System.Array.Empty<Sloan.Enemy>());
                        if(i==65)plantedTip=blade.BladeTip;
                        if(i>65 && i<=96)driftMax=Mathf.Max(driftMax,Vector3.Distance(plantedTip,blade.BladeTip));
                        if(i>114){low=Mathf.Min(low,blade.TestAnkle.y);high=Mathf.Max(high,blade.TestAnkle.y);}
                        if(i==65 || i==92 || i==99 || i>=115 && i%6==1)
                        {
                            yield return null;
                            var at=go.transform.position;
                            Detail("Stride"+i,at+new Vector3(5,1.55f,3),at+new Vector3(0,1.35f,0));
                        }
                    }
                    File.AppendAllText(Report,$" drift={driftMax:F3} ankle={high-low:F3}");
                    if(driftMax>.1f || high-low<.06f)throw new System.Exception("Plant or attack stride failed");
                    // Reset the test path after the vault and lateral stride so the
                    // moving camera never enters the foliage behind the practice ring.
                    state.Position=new System.Numerics.Vector2(-8,-11);
                    for(int idle=0;idle<175;idle++)blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                    var runTrace=new System.Text.StringBuilder("tick,root,blade,ankle\n");
                    for(int i=0;i<119;i++)
                    {
                        blade.Step(new Sloan.Command{Move=System.Numerics.Vector2.UnitY,Aim=System.Numerics.Vector2.UnitY,
                            Sprint=true,Jump=i==13 || i==68},System.Array.Empty<Sloan.Enemy>());
                        var at=go.transform.position;
                        runTrace.AppendLine($"{i},{at.y},{blade.BladeTip.y-at.y},{blade.TestAnkle.y-at.y}");
                        if(i==11 || i==33 || i==55 || i==88)
                        {
                            yield return null;
                            Detail("Bound"+i,at+new Vector3(6,1,1),at+new Vector3(0,1.2f,0));
                        }
                    }
                    File.WriteAllText("Library/SprintTrace.csv",runTrace.ToString());
                    state.Position=new System.Numerics.Vector2(-8,-11);
                    for(int idle=0;idle<175;idle++)blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                    for(int i=0;i<205;i++)
                    {
                        blade.Step(new Sloan.Command{Move=i<107?System.Numerics.Vector2.UnitY:System.Numerics.Vector2.Zero,
                            Aim=System.Numerics.Vector2.UnitY,Sprint=i>=25 && i<65,Jump=i==42,Click=i==53 || i==139,Cast=i==177?Sloan.Button.Q:Sloan.Button.None,
                            Spin=i==99},System.Array.Empty<Sloan.Enemy>());
                        if(i==127 && (state.Combo!=9 || !state.Flowing))throw new System.Exception("Missing spin after jump");
                        if(i==172 && (state.Combo!=2 || !state.Flowing))throw new System.Exception("Lost spin follow-up");
                        if(record && i%2==0 || i==20 || i==50 || i==71 || i==87 || i==108 || i>=124 && i<167 && i%6==4 || i==181)
                        {
                            yield return null;
                            var at=go.transform.position;
                            at.y=go.transform.position.y-(float)state.Height;
                            Detail("Whirl"+i,at+new Vector3(5,3.4f,-5),at+new Vector3(0,1.55f,0));
                        }
                    }
                    for(int i=0;i<120;i++)blade.Step(default,System.Array.Empty<Sloan.Enemy>());
                    for(int i=0;i<146;i++)
                    {
                        blade.Step(new Sloan.Command{Aim=System.Numerics.Vector2.UnitY,Click=i==0 || i==20,
                            Attack=i==0 || i>=20 && i<85},System.Array.Empty<Sloan.Enemy>());
                        if(i==75 && !state.Charging || i==120 && !state.Embedded)
                            throw new System.Exception("Second hold missed");
                        if(record && i%2==0)
                        {
                            yield return null;
                            var at=go.transform.position;
                            Detail("Whirl"+(206+i),at+new Vector3(6,2.25f,2),at+new Vector3(0,1.55f,0));
                        }
                    }
                    File.AppendAllText(Report," Earthbreaker Upheaval VaultRejoin SecondHold AirWhirl");
                }
            }
            finally {Object.Destroy(go);}
        }

        static void Detail(string name,Vector3 eye,Vector3 target)
        {
            var cam=Object.FindObjectOfType<TrainingPlayer>().view;
            var prior=cam.targetTexture;
            var position=cam.transform.position;var rotation=cam.transform.rotation;
            int w=name.StartsWith("Awake")?1280:name.StartsWith("Reel") || name.StartsWith("Whirl")?896:1600,h=w*9/16;
            var rt=RenderTexture.GetTemporary(w,h,24);
            var old=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                cam.transform.position=eye;cam.transform.LookAt(target);
                cam.targetTexture=rt;cam.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);
                tex.Apply();
                File.WriteAllBytes("Library/Aram"+name+".png",tex.EncodeToPNG());
            }
            finally
            {
                cam.transform.SetPositionAndRotation(position,rotation);
                cam.targetTexture=prior;RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
            }
        }
        static void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot("Library/Aram"+name+".png");
            File.AppendAllText(Report," "+name);
        }
    }
}
