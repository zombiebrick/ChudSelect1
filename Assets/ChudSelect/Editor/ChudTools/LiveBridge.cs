using System;
using System.IO;
using System.Text;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChudSelect.Frontend;
using Object=UnityEngine.Object;

namespace ChudSelect.Editor
{
    // Opt-in, local mailbox in a disposable project copy. No listener, code
    // evaluation, arbitrary file paths or type/member names in the protocol.
    public sealed class TitanStudies : EditorWindow
    {
        [MenuItem("Chud Select/Tools/Titan Hunt studies")]
        static void Open()=>GetWindow<TitanStudies>("Titan Hunt studies");
        readonly string[] studies={"Standard encounter","01   Fault Hunter","02   The Drowned Bell",
            "03   The Ravenous Choir","04   Thunder Keep","05   Red Guillotine","06   Crown of Winter",
            "07   The Soul Well","08   Ash Dancer","09   The Jade Vein","10   Black Sun"};
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Choose before entering a solo Titan Hunt. Applies for this Editor session. Parties always use the standard encounter.",MessageType.Info);
            int current=SessionState.GetInt("Chud.HuntTrial",0);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                for(int i=0;i<studies.Length;i++)
                    if(GUILayout.Toggle(i==current,studies[i],"Button") && i!=current)
                        SessionState.SetInt("Chud.HuntTrial",i);
            }
        }
    }

    [InitializeOnLoad]
    public static class LiveBridge
    {
        const string Key="Chud.Tools.Worker", Hero=Key+".Hero";
        const string Dir="Library/ChudTools/";
        static readonly string[] Ids={"rat","burger","pickle","crab","kaiser","zombiebrick"};
        static readonly int Pid=System.Diagnostics.Process.GetCurrentProcess().Id;
        static string Mail=>Dir+Pid+"/";
        [Serializable] sealed class Request
        {
            public string command,hero,action,property;
            public int ticks,id,frame;
            public float x,z,yaw,pitch,distance,value,range;
            public bool sprint;
        }
        [Serializable] sealed class Reply
        {
            public bool sector;
            public float lightWeight,inhaleWeight,drag,channel,rush,exhale,dig;
            public int fieldCount,boulderCount,boulderTicks,blastTicks,tabDown,tabDream;
            public int pack,bricks,brickRecall,pawTicks;
            public bool divine;
            public float eyeY,boom; public float bossHp,shellRatio,fleshRatio; public int hitSection,hitCell,reactionAge,activeCell,mutationAge,feeding,broodAlive; public int roll,rollCooldown; public bool evading; public int mog,flex,clash,guard,blocks,stamina,lockout,attempts,defences,maceFrame,maceSwing; public float facing;
            public float maxHp;
            public bool ok;
            public string result,hero,phase;
            public int frame,hits,charge,bladeState,life,ritual,returnTicks,winner,huntTick,finale;
            public bool exposed;
            public float cameraPitch,cameraYaw,cameraRoll,cameraFov;
            public float hp,damage,x,y,z,deck,aimX,aimZ;
            public int side,age,venom,legWounds,severAt;
            public bool onTine;
            public int[] ruined;
            public int eastStairs,westStairs;
            public float[] cooldown;
        }
        static OnlineArena arena;
        static Request run,filmView;
        static int left,frame;
        static int filmStart=-1,filmLast;
        static StringBuilder cameraTrace;
        static int cameraFrame;
        static Vector3 previousEye;
        static Quaternion previousView;
        static readonly System.Collections.Generic.List<string> film=new System.Collections.Generic.List<string>();
        static bool joining,finish;
        static string ticket;
        static double next,deadline;
        static bool Enabled=>SessionState.GetBool(Key,false);
        static LiveBridge()
        {
            EditorApplication.update+=Pump;
            EditorApplication.playModeStateChanged+=s=>{
                if(!Enabled)return;
                if(s==PlayModeStateChange.EnteredPlayMode)
                {
                    // -noaudio can still open a Windows mixer session. FrontDoor
                    // restores its own levels, so pause the listener as well.
                    AudioListener.pause=true;
                    AudioListener.volume=0;
                    if(SessionState.GetBool("Front.Review",false))return;
                    joining=true;
                    Application.runInBackground=true;
                    Time.captureFramerate=60;
                    ChudSelect.Champions.Crickykaiser.KaiserView.ReviewCue=(clip,gain,pitch)=>
                        Debug.Log(FormattableString.Invariant($"[CrickCue] {frame} {clip} {gain} {pitch}"));
                    frame=0;
                }
                if(s==PlayModeStateChange.ExitingPlayMode)
                {
                    OnlineArena.WorkshopInput=null;
                    Time.captureFramerate=0;
                    if(ticket!=null)Respond(false,"Play ended during request");
                    ChudSelect.Champions.Crickykaiser.KaiserView.ReviewCue=null;
                    cameraTrace=null;filmStart=-1;film.Clear();arena=null; joining=false; run=null; finish=false;
                }
            };
        }
        public static void Boot()
        {
            if(!File.Exists("Library/ChudTools/isolated") || EditorApplication.isPlayingOrWillChangePlaymode ||
               UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Start this worker with Chud.ps1 in the isolated project.");
            SessionState.SetBool(Key,true);
            Directory.CreateDirectory(Mail);
            File.WriteAllText(Dir+"worker.pid",Pid.ToString());
            StartHero(Environment.GetEnvironmentVariable("CHUD_HERO")??"pickle");
        }
        static void StartHero(string hero)
        {
            SessionState.SetBool(Key+".Lane",hero.StartsWith("aram-"));
            if(hero.StartsWith("aram-"))hero=hero.Substring(5);
            SessionState.SetBool(Key+".Titan",hero=="titan" || hero.StartsWith("titan-"));
            if(hero.StartsWith("titan-"))hero=hero.Substring(6);
            int concept=0;
            if(hero.StartsWith("study") && int.TryParse(hero.Substring(5),out concept) && concept>=1 && concept<=10)hero="pickle";
            if(hero=="titan")hero="rat";
            if(Array.IndexOf(Ids,hero)<0)throw new ArgumentException("Unknown champion ID");
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Use stop before play.");
            SessionState.SetInt("Chud.HuntTrial",concept);
            SessionState.SetString(Hero,hero);
            EditorSceneManager.OpenScene(TrainingScene.Path);
            EditorApplication.isPlaying=true;
        }
        static string Phase=>EditorApplication.isCompiling?"compiling":!EditorApplication.isPlaying?"edit":
            !arena || arena.WorkshopBattle?.Ready!=true || !arena.WorkshopBody?"loading":
            EditorApplication.isPaused?"paused":"playing";
        // Hidden editors may stop dispatching GUI delayCall after leaving Play.
        static void RefreshWorker()
        {
            EditorApplication.update-=RefreshWorker;
            AssetDatabase.Refresh();
        }
        static void CloseWorker()
        {
            EditorApplication.update-=CloseWorker;
            EditorApplication.Exit(0);
        }
        static void Pump()
        {
            if(!Enabled || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            try
            {
                if(EditorApplication.isPlaying && !AudioListener.pause)AudioListener.pause=true;
                if(SessionState.GetBool("Front.Review",false) && EditorApplication.isPlaying)return;
                if(joining && EditorApplication.isPlaying)
                {
                    var menu=Object.FindObjectOfType<FrontDoor>();
                    if(menu && menu.Loaded)
                    {
                        joining=false;
                        menu.Host(true);
                        menu.Session.SetMode(SessionState.GetBool(Key+".Titan",false)?"titan":SessionState.GetBool(Key+".Lane",false)?"aram":"training");
                        menu.Feature(Array.IndexOf(Ids,SessionState.GetString(Hero,"pickle")));
                        menu.Session.Ready(true);
                    }
                }
                if(EditorApplication.isPlaying && !arena)arena=Object.FindObjectOfType<OnlineArena>();
                if(arena && arena.WorkshopBody && OnlineArena.WorkshopInput==null)
                {
                    var door=Object.FindObjectOfType<FrontDoor>();
                    if(door && door.Session.IsHost && door.Session.Members.Count==1 &&
                        door.Session.Code=="" && (arena.WorkshopBattle.Practice || arena.WorkshopBattle.Lane && SessionState.GetBool(Key+".Lane",false)))
                    {
                        OnlineArena.WorkshopInput=Drive;
                        EditorApplication.isPaused=true;
                    }
                }
                if(cameraTrace!=null && frame>cameraFrame && arena)
                {
                    var camera=arena.WorkshopCamera;
                    var eye=camera.transform.position;
                    var rot=camera.transform.rotation;
                    var b=arena.WorkshopBattle;
                    float move=Vector3.Distance(previousEye,eye),turn=Quaternion.Angle(previousView,rot);
                    float pitch=Mathf.DeltaAngle(0,rot.eulerAngles.x);
                    cameraTrace.AppendLine(FormattableString.Invariant($"{frame},{b.HuntTick},{b.MutationAge},{eye.x},{eye.y},{eye.z},{rot.eulerAngles.y},{pitch},{camera.fieldOfView},{move},{turn}"));
                    previousEye=eye;previousView=rot;cameraFrame=frame;
                }
                if(filmStart>=0 && frame>filmLast && (frame-filmStart)%2==0)
                {
                    filmLast=frame;
                    try { film.Add(Capture(filmView,arena.WorkshopBody)); }
                    catch { filmStart=-1;finish=false;run=null;EditorApplication.isPaused=true;throw; }
                }
                if(finish)
                {
                    EditorApplication.isPaused=true;finish=false;
                    string result=cameraTrace!=null?cameraTrace.ToString():filmStart<0?"Stepped":string.Join("\n",film);
                    cameraTrace=null;
                    filmStart=-1;film.Clear();Respond(true,result);
                }
                if(ticket!=null)
                {
                    if(EditorApplication.timeSinceStartup>deadline)
                    {
                        cameraTrace=null;filmStart=-1;run=null;EditorApplication.isPaused=true;Respond(false,"Timed out while stepping.");
                    }
                    return;
                }
                if(EditorApplication.timeSinceStartup<next)return;
                next=EditorApplication.timeSinceStartup+.075;
                var path=Directory.GetFiles(Mail,"*.request").OrderBy(File.GetCreationTimeUtc).FirstOrDefault();
                if(path==null)return;
                // Claim before dispatch. A locked request remains queued, never
                // both rejected and executed on the following editor update.
                string claimed=Path.ChangeExtension(path,"processing");
                try { File.Move(path,claimed); }
                catch(IOException) { return; }
                ticket=Path.ChangeExtension(path,"reply");
                string json=File.ReadAllText(claimed);
                try { File.Delete(claimed); } catch(IOException) { /* disposable mailbox */ }
                if(json.Length>4096)throw new ArgumentException("Request too large");
                Dispatch(JsonUtility.FromJson<Request>(json));
            }
            catch(Exception e)
            {
                if(ticket!=null)Respond(false,e.GetType().Name+" "+e.Message);
                else { Debug.LogException(e); SessionState.SetBool(Key,false); }
            }
        }
        static void Drive(SharedBattle b)
        {
            if(run==null || left<=0)return;
            bool first=left==run.ticks;
            string key=run.action;
            bool boke=b.Me.Champion=="burger" && (run.property=="boke" || run.property=="bokeScope");
            arena.WorkshopAim((key=="ads" || run.property=="scoped" || run.property=="bokeScope") && (b.Me.Champion=="burger" || b.Me.Champion=="zombiebrick"));
            if(first && (key=="win" || key=="lose"))b.WorkshopFinishHunt(key=="win");
            if(b.Lane && b.Me.Augments.Count==0)
            {
                var card=b.Me.Augments.Offer(b.Me,1,0);
                if(card!=null)b.Request(2,0,card.Id);
            }
            if(first && (key=="look" || key=="forward" || run.property=="flickShot"))arena.WorkshopLook(run.yaw,run.pitch);
            if(first && key=="gauntlet")b.ToggleGauntlet();
            if(first && key=="drill")b.NextDrill();
            int cast=first && boke && !b.Me.Spewing?1:first && key=="charge" && b.Me.Champion!="zombiebrick" && b.Me.MaceFrame<0?1:first?Array.IndexOf(new[]{"idle","q","e","c","r"},key):0;
            bool attack=key=="hold" || (first && key=="tap");
            var move=key=="forward"?OnlineArena.CameraMove(run.yaw,0,1):new Vector3(run.x,0,run.z);
            b.Step(1f/60,move.x,move.z,run.yaw,attack,run.sprint,first && key=="jump",Math.Max(0,cast),
                run.range,first && attack && b.Me.Charges==0,null,first && key=="spin",key=="block" || key=="roll",key=="charge" || boke || key=="hold" && b.Me.Champion=="zombiebrick",key=="crouch",(boke || run.property=="flickShot" || run.property=="crosshair" || run.property=="scoped")?arena.Crosshair():(SightLine?)null);
            frame++;
            if(--left==0){run=null;finish=true;}
        }
        static void Respond(bool ok,string message)
        {
            var p=arena?arena.WorkshopBattle?.Me:null;
            var lens=arena?arena.WorkshopCamera:null;
            var rotation=lens?lens.transform.eulerAngles:Vector3.zero;
            var response=new Reply{fieldCount=p?.FieldCount??0,boulderCount=p?.BoulderCount??0,boulderTicks=p?.BoulderTicks??0,blastTicks=p?.BlastTicks??0,tabDown=p?.TabDown??0,tabDream=p?.TabDream??0,bricks=p?.Bricks??0,brickRecall=p?.BrickRecall??0,pawTicks=p?.PawTicks??0,boom=lens && p!=null?Vector3.Distance(lens.transform.position,new Vector3(p.X,p.Y+p.Deck+2,p.Z)):0,eyeY=lens?lens.transform.position.y:0,cameraPitch=rotation.x,cameraYaw=rotation.y,cameraRoll=rotation.z,cameraFov=lens?lens.fieldOfView:0,mog=p?.MogTicks??0,flex=p?.FlexTicks??0,divine=p?.Divine??false,maceFrame=p?.MaceFrame??-1,maceSwing=p?.MaceSwing??0,facing=p?.Yaw??0,ok=ok,result=message,phase=Phase,frame=frame,
                winner=arena?arena.WorkshopBattle?.Winner??-1:-1,huntTick=arena?arena.WorkshopBattle?.HuntTick??0:0,
                finale=arena?arena.WorkshopBattle?.FinaleAge??-1:-1,exposed=arena && arena.WorkshopBattle?.Exposed==true,
                attempts=arena?arena.WorkshopBattle?.Attempts??0:0,defences=arena?arena.WorkshopBattle?.Defences??0:0,
                bossHp=arena?arena.WorkshopBattle?.Claw?.Hp??0:0,
                shellRatio=arena?arena.WorkshopBattle?.ShellHealth??0:0,
                fleshRatio=arena?arena.WorkshopBattle?.FleshHealth??0:0,
                feeding=arena && arena.WorkshopBattle?.Brood!=null?Array.FindAll(arena.WorkshopBattle.Brood,v=>v.Hp>0 && v.Feeds>0).Length:0,
                broodAlive=arena && arena.WorkshopBattle?.Brood!=null?Array.FindAll(arena.WorkshopBattle.Brood,v=>v.Hp>0).Length:0,
                hitSection=arena?arena.WorkshopBattle?.HitSection??-1:-1,
                hitCell=arena?arena.WorkshopBattle?.HitCell??-1:-1,
                reactionAge=arena?arena.WorkshopBattle?.ReactionAge??-1:-1,
                activeCell=arena?arena.WorkshopBattle?.ActiveCell??-1:-1,
                mutationAge=arena?arena.WorkshopBattle?.MutationAge??-1:-1,
                roll=p?.RollTicks??0,rollCooldown=p?.RollCooldown??0,evading=p?.Evading??false,stamina=p?.GuardStamina??0,lockout=p?.GuardCooldown??0,blocks=arena?arena.BlockCues:0,clash=p?.ClashTicks??0,guard=p?.GuardTicks??0,hero=p?.Champion,hits=p?.Hits??0,hp=p?.Hp??0,maxHp=p?.MaxHp??0,damage=p?.Damage??0,
                x=p?.X??0,y=p?.Y??0,z=p?.Z??0,deck=p?.Deck??0,
                aimX=arena?arena.WorkshopBattle?.AimX??0:0,aimZ=arena?arena.WorkshopBattle?.AimZ??0:0,
                age=arena?arena.WorkshopBattle?.Age??0:0,side=arena?(int)(arena.WorkshopBattle?.Side??0):0,
                legWounds=arena && arena.WorkshopBattle?.Titan==true?arena.WorkshopBattle.Wound(1):0,
                severAt=arena && arena.WorkshopBattle?.Titan==true?arena.WorkshopBattle.CutTick(1):0,
                onTine=arena && (arena.WorkshopBattle?.OnTine??false),venom=arena?arena.WorkshopBattle?.BroodCharge??0:0,
                ruined=arena && arena.WorkshopBattle?.Titan==true?arena.WorkshopBattle.RuinTick:null,bladeState=p?.Charges??0,charge=p?.SlamTicks??0,
                life=p?.Life??0,ritual=p?.Ritual??0,returnTicks=p?.Return??0,cooldown=p?.Cd};
            if(arena && arena.WorkshopBattle?.Titan==true && p!=null && p.X>30)
            {
                foreach(var piece in arena.GetComponentsInChildren<Renderer>())
                {
                    if(!piece.name.StartsWith("Fracture_2_Step") || piece.bounds.max.y<5)continue;
                    if(piece.bounds.center.x<0)response.westStairs++;else response.eastStairs++;
                }
            }
            if(p?.Rat!=null && arena.WorkshopBody)
            {
                var k=p.Rat;
                response.drag=k.N.Drag;response.channel=k.N.Channel;response.rush=k.N.Rush;
                response.pack=k.N.Pack;response.exhale=k.N.Exhale;response.dig=k.Dig;
                response.lightWeight=arena.LightWeight;response.inhaleWeight=arena.InhaleWeight;
                var sector=arena.WorkshopBody.Find("Cast sector");
                response.sector=sector && sector.GetComponent<LineRenderer>().enabled;
            }
            string path=ticket;ticket=null;
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(response));
            File.Move(path+".tmp",path);
        }
        static void Dispatch(Request q)
        {
            switch(q.command)
            {
                case "status": Respond(true,"Worker online");return;
                case "shutdown":
                    Respond(true,"Closing worker");SessionState.SetBool(Key,false);
                    EditorApplication.update+=CloseWorker;return;
                case "play":StartHero(q.hero);Respond(true,"Starting");return;
                case "stop":Respond(true,"Stopping");EditorApplication.isPlaying=false;return;
                case "front":
                    if(Phase!="edit")throw new InvalidOperationException("Stop training first");
                    Respond(true,"Starting front door check");
                    FrontCheck.Run();
                    return;
                case "refresh":
                    if(Phase!="edit")throw new InvalidOperationException("Stop Play before syncing");
                    Respond(true,"Refreshing");EditorApplication.update+=RefreshWorker;return;
                case "visual":
                    string path=ChampionCreator.Scan();
                    Respond(true,Path.GetFullPath(path)+" review="+File.ReadLines(path).Count(s=>s.StartsWith("Review") || s.Contains("REVIEW")));return;
                case "coverage":Respond(true,ChangeReview.Verify());return;
                case "verify":RatCombatChecks.Check();Respond(true,CombatLab.Verify());return;
            }
            if(Phase!="paused" || OnlineArena.WorkshopInput!=Drive)
                throw new InvalidOperationException("Requires paused solo practice");
            Transform root=arena.WorkshopBody;
            string result;
            switch(q.command)
            {
                case "run":
                    if(!new[]{"idle","look","forward","tap","hold","q","charge","e","c","r","jump","spin","drill","roll","block","gauntlet","crouch","win","lose","retry","plate","flank","finishclaw","bank","strip","scavenge","masonry","bulk","ads","stock","fatal"}.Contains(q.action) ||
                        q.ticks<1 || q.ticks>600 || Math.Abs(q.x)>1 || Math.Abs(q.z)>1)
                        throw new ArgumentException("Check action, ticks (1-600) and movement (-1 to 1)");
                    if(q.action=="stock" || q.action=="fatal")
                    {
                        var test=arena.WorkshopBattle;
                        var subject=test.Me;
                        if(!test.Practice || test.Titan || subject.Champion!="zombiebrick")
                            throw new ArgumentException("Requires Zombie Brick in offline practice");
                        if(q.action=="fatal")
                        {
                            subject.Hp=.1f;subject.Cd[2]=0;subject.Burn=.7f;
                            typeof(BattlePlayer).GetField("FireFrom",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                                .SetValue(subject,test.Players.FirstOrDefault(other=>other!=subject));
                        }
                        else
                        {
                            subject.Bricks=0;
                            subject.FieldCount=Mathf.Clamp(q.id,1,subject.BrickPoints.Length);
                            for(int i=0;i<subject.FieldCount;i++)
                            {
                                float a=i*2.399963f,radiusOfField=.26f*Mathf.Sqrt(i+1);
                                subject.BrickPoints[i]=new System.Numerics.Vector2(subject.X+radiusOfField*Mathf.Sin(a),subject.Z+radiusOfField*Mathf.Cos(a));
                            }
                        }
                    }
                    if(q.action=="bulk")
                    {
                        var test=arena.WorkshopBattle;
                        if(!test.Practice || test.Titan || test.Me.Champion!="burger")
                            throw new ArgumentException("Requires Ben in offline practice");
                        test.Me.Hp=test.Me.MaxHp*Mathf.Clamp(q.value,.01f,1);
                        test.Me.Fat=Mathf.Clamp(q.id,0f,test.Me.MaxHp);
                    }
                    if((q.action=="win" || q.action=="lose") && (!arena.WorkshopBattle.Titan ||
                        arena.WorkshopBattle.EnteringCourt || arena.WorkshopBattle.Winner>=0))
                        throw new ArgumentException("Step into an active Titan court first");
                    if(q.action=="masonry" || q.action=="scavenge" || q.action=="strip" || q.action=="plate" || q.action=="flank" || q.action=="finishclaw" || q.action=="bank")
                    {
                        var test=arena.WorkshopBattle;
                        if(!test.Titan || test.Trial!=0 || test.EnteringCourt || test.Winner>=0 || test.Mutating)
                            throw new ArgumentException("Requires an active standard hunt");
                        if(q.action=="masonry")
                        {
                            var stops=new[]{new Vector2(12,-10.53f),new Vector2(12,-4.75f),
                                new Vector2(-5,14.75f),new Vector2(12,-14),new Vector2(32,-9),new Vector2(18,-14)};
                            var stop=stops[Mathf.Clamp((int)q.yaw,0,stops.Length-1)];
                            test.Me.X=stop.x;test.Me.Z=stop.y;test.Me.Deck=0;
                            test.Me.Y=0;
                        }
                        else if(q.action=="bank"){test.Me.X=0;test.Me.Z=-9;}
                        else
                        {
                            if(!test.Exposed)throw new ArgumentException("Wait for the claw to land");
                            if(q.action=="flank")
                            {
                                // Reposition only. A subsequent combat input must create the wound.
                                int run=Mathf.Clamp(q.id,2,38);
                                var point=test.JawPoint(run);
                                test.Me.X=point.X;test.Me.Z=point.Z-(run>30?7.25f:run>18?5.6f:3.7f);
                                test.Me.Y=0;test.Me.Deck=test.WalkingFloor(test.Me.X,test.Me.Z);
                            }
                            else if(q.action=="scavenge")
                            {
                                int index=Array.FindIndex(test.Meat,m=>m.Born>0 && !m.Eaten);
                                if(index<0)throw new ArgumentException("Break a plate first");
                                var meal=test.Meat[index];
                                var scavenger=test.Brood[test.Brood.Length-1];
                                scavenger.X=meal.X+3;scavenger.Z=meal.Z;
                                scavenger.Hp=scavenger.MaxHp=48;scavenger.Bite=0;
                                scavenger.Born=test.HuntTick;scavenger.Feeds=0;
                                test.Me.X=meal.X-2;test.Me.Z=meal.Z-2;
                            }
                            else if(q.action=="strip")
                            {
                                for(int i=0;i<SharedBattle.ShellSections;i++)test.WorkshopPlate(i,q.x==0?0:i==1 || i==4 || i==7?0:i==3?.45f:1);
                                test.Me.X=test.AimX+test.Side*14;test.Me.Z=test.AimZ-14;
                            }
                            else
                            {
                                test.WorkshopPlate(0,q.action=="plate"?.004f:0);
                                if(q.action=="finishclaw"){
                                    // This offline checkpoint skips full rounds of healing and dodging.
                                    test.Me.Hp=test.Me.MaxHp;
                                    if(test.Trial!=0)test.Claw.Hp=1;
                                    else{
                                        for(int i=0;i<SharedBattle.ShellSections;i++)test.WorkshopPlate(i,test.SecondClaw?0:.126f);
                                        if(test.SecondClaw){
                                            test.WorkshopCell(test.ActiveCell,.001f);
                                        }
                                    }
                                }
                                test.Me.X=test.AimX;test.Me.Z=test.AimZ-1.65f;
                            }
                        }
                        test.Me.Deck=q.action=="masonry"?test.ScarHeight(test.Me.X,test.Me.Z):test.WalkingFloor(test.Me.X,test.Me.Z);
                    }
                    if(q.action=="retry" && !arena.WorkshopBattle.RetryHunt())
                        throw new ArgumentException("Requires a completed Titan hunt");
                    cameraTrace=null;
                    if(q.property=="camera")
                    {
                        cameraFrame=frame;
                        previousEye=arena.WorkshopCamera.transform.position;
                        previousView=arena.WorkshopCamera.transform.rotation;
                        cameraTrace=new StringBuilder("frame,tick,mutation,x,y,z,yaw,pitch,fov,metres,degrees\n");
                    }
                    filmView=q.property=="orbitFilm"
                        ?new Request{action="orbit",yaw=q.id,pitch=q.pitch,distance=q.distance,value=q.value}
                        :new Request();
                    film.Clear();filmStart=q.property=="film" || q.property=="orbitFilm"?frame:-1;filmLast=frame;
                    run=q;left=q.ticks;deadline=EditorApplication.timeSinceStartup+120;
                    EditorApplication.isPaused=false;return;
                case "target":
                    var b=arena.WorkshopBattle;
                    var d=b.Players.Single(t=>t.Id<0);
                    d.X=Mathf.Clamp(b.Me.X+q.x,-9,9);d.Z=Mathf.Clamp(b.Me.Z+q.z,-19,19);
                    result=$"Target {d.X}, {d.Z}";break;
                case "inspect":
                    result=string.Join("\n",root.GetComponentsInChildren<Transform>(true)
                        .Where(t=>t.name.IndexOf(q.property??"",StringComparison.OrdinalIgnoreCase)>=0)
                        .Take(200).Select(t=>$"{t.name} {t.position:F3} "+string.Join(",",t.GetComponents<Component>().Select(c=>c?c.GetType().Name:"missing"))));
                    break;
                case "frame":
                    if(q.property=="inspection")
                    {
                        if(!arena.WorkshopBattle.SoloHunt || q.id<0 || q.id>8)throw new ArgumentException("Expected solo inspection state");
                        var inspection=arena.GetComponent<ArenaGrade>();
                        if(q.id==8)inspection.PreviewFlight();
                        else inspection.Inspection((q.id&1)!=0,(q.id&2)!=0,(q.id&4)!=0);
                    }
                    if(q.property=="preset" || q.property=="panel" || q.property=="compare" || q.property=="adjust"){
                        var style=arena.GetComponent<ArenaGrade>();
                        if(q.property=="preset"){
                            if(q.id<0 || q.id>=ArenaGrade.ProfileCount)throw new ArgumentOutOfRangeException(nameof(q.id));
                            style.SetPreset(q.id);
                        }
                        if(q.property=="panel")style.Panel(q.id==1);
                        if(q.property=="compare")style.Compare(q.id==1);
                        if(q.property=="adjust" && q.id>=1 && q.id<=6)style.ChangeRow(q.id,1);
                    }
                    if(q.action=="look")
                    {
                        if(q.id<0 || q.id>=ArenaGrade.ClearCount)throw new ArgumentOutOfRangeException(nameof(q.id));
                        arena.GetComponent<ArenaGrade>().SelectLook(ArenaGrade.FirstClear+q.id);
                    }
                    if(q.action=="hud")
                    {
                        deadline=EditorApplication.timeSinceStartup+15;
                        arena.StartCoroutine(CaptureHud(ticket));
                        EditorApplication.Step();
                        return;
                    }
                    result=Capture(q,root);break;
                case "replay":result=ReplayInspector.Command(q.action,root.gameObject,q.frame,q.yaw,q.pitch,q.distance);break;
                case "vfx":result=VfxStudio.Command(q.action,q.id,q.property,q.value);break;
                case "anim":
                    switch(q.action)
                    {
                        case "record":AnimationWorkshop.StartCapture(root);break;
                        case "stop":AnimationWorkshop.StopCapture();break;
                        case "seek":AnimationWorkshop.SelectFrame(q.frame);break;
                        case "export":Respond(true,AnimationWorkshop.Export());return;
                        case "status":break;
                        default:throw new ArgumentException("Expected record, stop, status, seek or export");
                    }
                    result="frames="+AnimationWorkshop.Count;break;
                case "smoke":
                    AnimationWorkshop.SmokeTest();VfxStudio.SmokeTest();
                    EnvironmentStudio.SmokeTest();ChampionCreator.SmokeTest();SoundStudio.SmokeTest();
                    result="Animation, VFX, environment, creator and sound checks passed";break;
                case "profile":result=PerformanceLab.Command(q.action);break;
                default:throw new ArgumentException("Unknown command");
            }
            Respond(true,result);
        }

        // Render a single Game view frame, including OnGUI. Drive has no
        // queued input here, so the authoritative tick stays unchanged.
        static System.Collections.IEnumerator CaptureHud(string request)
        {
            yield return new WaitForEndOfFrame();
            if(ticket!=request)yield break;
            Texture2D shot=null;
            try
            {
                shot=ScreenCapture.CaptureScreenshotAsTexture();
                if(!shot)throw new InvalidOperationException("Game view did not render");
                string path=Dir+$"hud-{frame:D5}-{DateTime.UtcNow:HHmmssfff}.png";
                File.WriteAllBytes(path,shot.EncodeToPNG());
                Respond(true,Path.GetFullPath(path));
            }
            catch(Exception e){Respond(false,e.Message);}
            finally {if(shot)Object.Destroy(shot);}
        }

        static string Capture(Request q,Transform root)
        {
            if(q.action=="gallery" || q.action=="portrait" || q.action=="hall")
            {
                bool hall=q.action=="hall",portrait=q.action=="portrait";
                using(var stage=hall?null:new HeroStage(4,portrait))
                using(var room=hall?new CathedralHall():null)
                {
                    stage?.Show(q.hero);
                    for(int i=0;i<32;i++){stage?.Tick(.066f,0);room?.Tick(.066f);}
                    var preview=Object.FindObjectsOfType<Camera>().First(c=>hall?c.name=="Choir":c.targetTexture==stage.Image);
                    if(hall)Object.FindObjectsOfType<Camera>().First(c=>c.name=="Marble reflection").Render();
                    return Snapshot(q,root,preview,hall?1280:800,hall?720:800);
                }
            }
            if(q.property=="uhd")return Snapshot(q,root,arena.WorkshopCamera,3840,2160);
            return Snapshot(q,root,arena.WorkshopCamera,1280,720);
        }

        static string Snapshot(Request q,Transform root,Camera camera,int width,int height)
        {
            var t=camera.transform;var pos=t.position;var rot=t.rotation;
            var old=camera.targetTexture;var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(width,height,24);
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                if(q.action=="orbit")
                {
                    t.rotation=Quaternion.Euler(Mathf.Clamp(q.pitch,-85,85),q.yaw,0);
                    t.position=root.position+Vector3.up*(1.25f+Mathf.Clamp(q.value,-1,1))-t.forward*Mathf.Clamp(q.distance,.5f,50);
                }
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
                string path=Dir+$"{arena.WorkshopBattle.Me.Champion}-{frame:D5}-{DateTime.UtcNow:HHmmssfff}.png";
                File.WriteAllBytes(path,tex.EncodeToPNG());
                var px=tex.GetRawTextureData<byte>();
                int lo=255,hi=0;
                for(int i=0;i<px.Length;i+=93)
                {
                    int v=(px[i]+2*px[i+1]+px[i+2])/4;
                    lo=Math.Min(v,lo);hi=Math.Max(v,hi);
                }
                if(hi-lo<12)throw new InvalidOperationException("Blank or low contrast frame "+path);
                return Path.GetFullPath(path);
            }
            finally
            {
                t.SetPositionAndRotation(pos,rot);camera.targetTexture=old;RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
            }
        }
    }
}
