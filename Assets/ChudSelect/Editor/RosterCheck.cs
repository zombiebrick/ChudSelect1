using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using ChudSelect.Frontend;
using ChudSelect.Champions.Broccosloan;
using System.IO;
using System.Linq;
namespace ChudSelect.Editor
{
    [InitializeOnLoad]
    static class RosterCheck
    {
        const string Key="Roster.Batch";
        static HeroStage stage;
        static BriarSpring trail;
        static int frame,last,errors;
        static System.Numerics.Vector2 recallOrigin;
        static Camera garden,front;
        static ChampionOrbit.Tracker tracker;
        static float previousDelta;
        static PickleController hero;
        static readonly Enemy[] empty=new Enemy[0];
        static int[] samples={4,25,47,66,80,94,111,124,143,162,173,191,210,226,247,258,282,299,307};
        static int contacts,walkingTicks,autoSteps,shed;
        static float bodyYaw,maxLeaf,restLeaf,edgeDown;
        static Transform[] leaves;
        static float tipBend;
        static int scattered,contactsOnBody;
        static float hanging,rising,hem;
        static float MeasureLeaves()
        {
            var skin=hero.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.sharedMesh.name=="Broccosloan • split bark");
            var baked=new Mesh();
            skin.BakeMesh(baked);
            var points=baked.vertices;
            var mesh=skin.sharedMesh;
            var rest=mesh.vertices;var uv=mesh.uv;var weights=mesh.boneWeights;
            var bones=skin.bones;var bind=mesh.bindposes;
            float lift=0;int total=0;
            for(int i=0;i<points.Length;i++)
            {
                if(uv[i].x<6.99f)continue;
                int j=weights[i].boneIndex0;
                if(rest[i-32].y<1.8f)
                {
                    lift+=skin.transform.TransformVector(points[i]-points[i-32]).y;
                    total++;
                }
                var fixedPoint=bones[j].parent.parent.TransformPoint(bind[j].MultiplyPoint3x4(rest[i]));
                tipBend=Mathf.Max(tipBend,Vector3.Distance(fixedPoint,skin.transform.TransformPoint(points[i])));
            }
            Object.Destroy(baked);
            return lift/Mathf.Max(1,total);
        }
        static void Photograph(int index, Camera angle=null)
        {
            var old=RenderTexture.active;
            RenderTexture.active=(angle?angle:garden).targetTexture;
            var shot=new Texture2D(960,540,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,960,540),0,0);
            shot.Apply();
            var path=(angle?"Library/FrontRoot":"Library/Root")+index+".png";
            byte[] bytes=shot.EncodeToPNG();
            try
            {
                for(int attempt=0;;attempt++)
                {
                    try { File.WriteAllBytes(path,bytes); break; }
                    catch(IOException) when(attempt<4) { System.Threading.Thread.Sleep(25); }
                }
            }
            finally
            {
                RenderTexture.active=old;
                Object.Destroy(shot);
            }
        }
        static readonly string[] roster={"pickle","pickle","burger","crab","kaiser"};
        public static void Run()
        {
            if(!Application.isBatchMode) return;
            EditorSceneManager.OpenScene("Assets/ChudSelect/Scenes/RatTraining.unity",OpenSceneMode.Single);
            File.WriteAllText("Library/Roster.result","Starting");
            SessionState.SetBool(Key,true);
            EditorApplication.isPlaying=true;
        }
        static RosterCheck()
        {
            EditorApplication.delayCall+=()=>{
                if(!File.Exists("Library/Roster.test")||EditorApplication.isPlayingOrWillChangePlaymode)return;
                var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if(scene.name!="RatTraining"||scene.isDirty)return;
                File.Delete("Library/Roster.test");
                File.WriteAllText("Library/Roster.result","Starting");
                SessionState.SetBool(Key,true);
                EditorApplication.isPlaying=true;
            };
            EditorApplication.playModeStateChanged+=state=>{
                if(!SessionState.GetBool(Key,false))return;
                if(state==PlayModeStateChange.EnteredPlayMode)
                {
                    Application.logMessageReceived+=(s,trace,type)=>{if(type==LogType.Error||type==LogType.Exception)errors++;};
                    EditorApplication.update+=Tick;
                }
                if(state==PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.EraseBool(Key);
                    int code=SessionState.GetInt(Key+"Exit",1);
                    File.AppendAllText("Library/Roster.result",code==0?" PASS":" FAIL");
                    if(Application.isBatchMode)EditorApplication.Exit(code);
                }
            };
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying||last==Time.frameCount)return;
            last=Time.frameCount;
            try
            {
                if(frame==0)
                {
                    var pilot=Object.FindObjectOfType<TrainingPlayer>();
                    if(pilot)
                    {
                        pilot.enabled=false;
                        pilot.GetComponent<CharacterController>().enabled=false;
                        pilot.model.gameObject.SetActive(false);
                        pilot.dummy.gameObject.SetActive(false);
                    }
                    previousDelta=Time.captureDeltaTime;
                    Time.captureFramerate=60;
                    stage=new HeroStage();
                    hero=new GameObject("Rootbreaker test").AddComponent<PickleController>();
                    hero.State.Position=new System.Numerics.Vector2(-1,-20.5f);
                    trail=hero.Growth;
                    garden=new GameObject("Sword camera").AddComponent<Camera>();
                    garden.targetTexture=new RenderTexture(960,540,24);
                    garden.fieldOfView=38;
                    front=new GameObject("Grip camera").AddComponent<Camera>();
                    front.targetTexture=new RenderTexture(960,540,24);
                    front.fieldOfView=35;
                    ArenaGrade.Attach(garden.gameObject,garden);
                    ArenaGrade.Attach(front.gameObject,front);
                    tracker=new ChampionOrbit.Tracker();
                    contacts=walkingTicks=autoSteps=shed=0;
                    bodyYaw=maxLeaf=restLeaf=0;
                    edgeDown=1;
                    tipBend=scattered=0;
                    contactsOnBody=0;
                    rising=-1;
                    foreach(var clip in new[]{"BriarStrike","BriarQuake","BriarPlant","BriarPull"})
                        if(!Resources.Load<AudioClip>(clip))errors++;
                    leaves=hero.GetComponentsInChildren<Transform>().Where(x=>x.name=="Leaf spring").ToArray();
                    for(int voice=0;voice<10;voice++)
                        if(!SwordSounds.Clip(true,voice)||!SwordSounds.Clip(false,voice))errors++;
                    foreach(float zoom in new[]{3f,9f,12f})
                    foreach(float pitch in new[]{-10f,0f,20f,50f,78f})
                    {
                        var focus=Vector3.up*1.45f;
                        ChampionOrbit.Follow(garden,focus,pitch,0,zoom,0,true);
                        if(garden.transform.position.y<1.119f ||
                           Mathf.Abs(Mathf.DeltaAngle(garden.transform.eulerAngles.x,pitch))>1.5f)errors++;
                        var mark=new Vector3(1.3f,0,4.3f);
                        var uv=garden.WorldToViewportPoint(mark);
                        if(!VineAim.Project(garden,uv,out var landing) || Vector3.Distance(landing,mark)>.01f)errors++;
                        if(VineAim.CanStand(21.2f,0) || !VineAim.CanStand(16,8))errors++;
                    }
                    if(ChampionOrbit.Face(20,140,0,0,false,.02f)!=20 ||
                       ChampionOrbit.Face(20,140,0,0,true,.02f)!=140 ||
                       Mathf.Abs(ChampionOrbit.Face(0,120,1,1,false,1)-45)>.01f)errors++;
                }
                if(frame>0 && (frame%2==0 || System.Array.IndexOf(samples,frame-120)>=0))Photograph(frame);
                if(frame>=232 && frame<=686 && frame%2==0)Photograph(frame,front);
                if(frame<60)
                {
                    if(frame%12==0)stage.Show(roster[frame/12]);
                    if(frame==15)stage.ActionPose(0);
                    stage.Tick(1/20f,0);
                }
                // Keep the existing input landmarks; give both extraction clips real simulation time.
                int tick=frame-120;
                if(tick>=421)tick-=Mathf.Min(66,tick-421);
                bool run=tick>=9 && tick<64;
                var forward=System.Numerics.Vector2.UnitY;
                bool heave=tick>=246 && tick<441;
                var step=run && tick<29?new System.Numerics.Vector2(.707107f,.707107f):run?forward:
                    heave?(tick<295?forward:tick<332?new System.Numerics.Vector2(.707107f,-.707107f):
                    new System.Numerics.Vector2(-.707107f,.707107f)):System.Numerics.Vector2.Zero;
                bool basic=tick>=112 && tick<219;
                if(tick>=64 && tick<112)step=System.Numerics.Vector2.UnitY;
                if(basic)
                    step=tick<141?new System.Numerics.Vector2(.707107f,.707107f):
                        tick<173?-System.Numerics.Vector2.UnitX:
                        tick<198?new System.Numerics.Vector2(.707107f,-.707107f):forward;
                float steer=heave?38*Mathf.Sin((tick-246)*.054f):basic?21*Mathf.Sin((tick-112)*.08f):tick<0?frame*2:0;
                bodyYaw=ChampionOrbit.SwordFace(bodyYaw,steer,step.X,step.Y,basic||heave,1f/60);
                var facing=Quaternion.Euler(0,bodyYaw,0)*Vector3.forward;
                var start=hero.State.Position;
                var key=tick==246 || tick==301 || tick==442?Button.Q:tick==330||tick==367?Button.E:Button.None;
                bool sprint=tick>=24;
                int capture=frame;
                int review=frame-Mathf.Clamp(frame-541,0,66);
                review-=Mathf.Clamp(review-1111,0,44);
                if(review>=622)
                {
                    if(review==622)hero.State.Position=new System.Numerics.Vector2(2,-20);
                    step=review<772?forward:review>=931 && review<989?System.Numerics.Vector2.UnitX:System.Numerics.Vector2.Zero;
                    facing=Vector3.forward;
                    sprint=review>=712 && review<772;
                    if(review==890)key=Button.E;
                    if(review==1150 || review==1200 || review==1264)key=Button.Q;
                }
                System.Numerics.Vector2? castPoint=null;
                if(review==890)
                {
                    if(!VineAim.Project(garden,new Vector2(.5f,.6f),out var mark))errors++;
                    else
                    {
                        castPoint=new System.Numerics.Vector2(mark.x,mark.z);
                        File.AppendAllText("Library/Roster.result"," quick cast "+System.Numerics.Vector2.Distance(hero.State.Position,castPoint.Value));
                    }
                }
                hero.Step(new Command{ThrowPoint=castPoint,Aim=new System.Numerics.Vector2(facing.x,facing.z),Move=step,Sprint=sprint,Jump=tick==64 || tick==173 || review==877 || review==1140 || review==1195 || review==1251,Attack=tick>=112 && tick<211 || review==1142,Click=tick==372 || review==1074 || review==1167,Cast=key,ThrowRange=review>=622?8.3f:4.5f},empty);
                if(review==890 && (hero.State.EFrame!=0 || hero.State.Height<1))errors++;
                if(review==1166 && (hero.State.Height!=0 || hero.State.DiveZoom<.9f || !hero.State.Events.Any(e=>e.Kind==ActionId.Fault)))errors++;
                if(review==1172 && (hero.State.Action!=ActionId.Blade || hero.State.Combo!=2))errors++;
                if(review==1224 && (hero.State.Height<1 || !hero.State.Events.Any(e=>e.Kind==ActionId.Spin)))errors++;
                if(review==1276 && (hero.State.Height!=0 || !hero.State.Events.Any(e=>e.Kind==ActionId.Slam)))errors++;
                if(tick==188 && (!hero.State.FastThird || hero.State.Height!=0 || !hero.State.Events.Any(e=>e.Damage==156)))errors++;
                if(tick==474 && (hero.State.Vaulting || !hero.State.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==275)))errors++;
                if(review==1073 && hero.State.VaultWindow<=0)errors++;
                if(review==1086 && (!hero.State.Vaulting || !hero.State.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==340)))errors++;
                if(review==112 || review==170)
                {
                    var fabric=hero.transform.Find("Briar mantle").GetComponent<MeshFilter>().sharedMesh;
                    var cloth=fabric.vertices;
                    float depth=cloth[325].z-cloth[10].z;
                    if(review==112)hem=depth;
                    else if(hem-depth<.35f)errors++;
                    File.AppendAllText("Library/Roster.result"," hem "+depth);
                }
                if(review==112 && hero.Holster<.99f || review==142 && hero.Holster<.9f || review==166 && hero.Holster>.01f)errors++;
                if(review==700 || review==760)
                {
                    File.AppendAllText("Library/Roster.result"," tufts "+trail.GrowingTufts+" marks "+trail.DragMarks);
                    if(trail.GrowingTufts<1 || trail.DragMarks<5 || hero.State.Sprinting!=sprint)errors++;
                }
                if(review==1047 && (!hero.State.Waiting || hero.State.WaitTicks!=120))errors++;
                if(tick==368)recallOrigin=start;
                if(tick==388 && (!hero.State.AirCatch || hero.State.Height<3.3 ||
                    System.Numerics.Vector2.Distance(hero.State.Position,(recallOrigin+hero.State.Landing)*.5f)>.01f ||
                    Vector3.Distance(hero.ThrowHand,hero.SwordGrip)>.1f))errors++;
                if(tick==403 && (hero.State.Height<=0 || hero.State.Events.Any(e=>e.Kind==ActionId.Slam)))errors++;
                if(tick==418 && (hero.BladeTip.y>-.9f || hero.BladeTip.y< -2.15f))errors++;
                if(review==1062 && !hero.State.Events.Any(e=>e.Kind==ActionId.Roots && e.Damage==115))errors++;
                if(basic && hero.State.Action==ActionId.Blade)
                {
                    if(Mathf.Abs(System.Numerics.Vector2.Distance(start,hero.State.Position)*60-Rootstock.SwingSpeed)<.01f)autoSteps++;
                    shed=Mathf.Max(shed,trail.LooseLeaves);
                }
                if(review<530)foreach(var leaf in leaves)
                {
                    if(review>40 && review<120)restLeaf=Mathf.Max(restLeaf,leaf.localPosition.magnitude);
                    if(run || heave)maxLeaf=Mathf.Max(maxLeaf,leaf.localPosition.magnitude);
                }
                if(heave && Mathf.Abs(System.Numerics.Vector2.Distance(start,hero.State.Position)*60-Rootstock.WalkSpeed)<.002f)walkingTicks++;
                if(hero.State.EFrame==52 && System.Numerics.Vector2.Distance(hero.State.Position,hero.State.Landing)>.002f)errors++;
                if(tick==404 && (!hero.State.Vaulting || hero.State.Height!=0 ||
                    !hero.State.Events.Any(e=>e.Kind==ActionId.Roots && e.Damage==115) ||
                    !hero.State.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==340)))errors++;
                if(capture==608 && hero.State.Vaulting)errors++;
                if(run && tick%6==0){MeasureLeaves();scattered=Mathf.Max(scattered,trail.BranchLeaves);}
                if(tick==-10)hanging=MeasureLeaves();
                if(tick>=96 && tick<107)rising=Mathf.Max(rising,MeasureLeaves());
                contactsOnBody=Mathf.Max(contactsOnBody,hero.LeafContacts);
                if(tick<0 && Vector3.Angle(hero.transform.forward,Vector3.forward)>.01f)errors++;
                if(run && hero.Dragging && Mathf.Abs(hero.BladeTip.y)<.115f)contacts++;
                if(tick>=34 && tick<64)edgeDown=Mathf.Min(edgeDown,hero.BladeEdgeDown);
                if(heave && !hero.State.Vaulting && Rootstock.Beat(hero.State.QFrame)>0 && Vector3.Angle(hero.transform.forward,facing)>.1f)errors++;
                var look=hero.transform.position;
                float q=Mathf.SmoothStep(0,1,Mathf.InverseLerp(229,263,tick));
                float cuts=Mathf.SmoothStep(0,1,Mathf.InverseLerp(88,115,tick))*(1-q);
                float leap=Mathf.SmoothStep(0,1,Mathf.InverseLerp(49,76,tick))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(90,119,tick)));
                float opening=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-100,10,tick));
                look.y=1.38f+leap*1.14f+.88f*q+.1f*opening+.63f*cuts;
                look.z+=-.74f+.74f*opening+1.1f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(99,129,tick))+.44f*q;
                float yaw=-77+opening*94+q*10;
                garden.transform.position=look+Quaternion.Euler(0,yaw,0)*new Vector3(0,1.2f+q*2.6f+cuts*.77f,7.5f+cuts*1.05f+1.8f*leap+1.84f*q-opening*3.12f);
                float vault=Mathf.SmoothStep(0,1,Mathf.InverseLerp(380,401,tick))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(432,456,tick)));
                look.y-=vault*.32f;
                if(review<78)
                {
                    float close=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,78,review));
                    look.y+=close*.43f;
                    garden.transform.position=Vector3.Lerp(garden.transform.position,look+new Vector3(.23f,.12f,1.35f),close);
                }
                if(tick>=370 && tick<486)
                {
                    float wide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(370,400,tick))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(460,486,tick)));
                    garden.fieldOfView=38+14*wide;
                    front.fieldOfView=35+14*wide;
                }
                if(review>=622)
                {
                    float spin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(622,800,review));
                    look=hero.transform.position+Vector3.up*1.28f;
                    garden.transform.position=look+Quaternion.Euler(0,158+198*spin,0)*new Vector3(0,1.5f,5.4f);
                }
                garden.transform.LookAt(look);
                if(review>=622)
                {
                    garden.fieldOfView=55;
                    float tilt=19+56*Mathf.SmoothStep(0,1,Mathf.InverseLerp(713,778,review))
                        -58*Mathf.SmoothStep(0,1,Mathf.InverseLerp(792,853,review));
                    tilt+=11*Mathf.SmoothStep(0,1,Mathf.InverseLerp(860,880,review));
                    tracker.Tick(garden,hero.transform.position+Vector3.up*1.45f,tilt,0,8,0,hero.State.Sprinting,1f/60,hero.State.DiveZoom);
                    if(review==787 && garden.transform.forward.y>-.95f)errors++;
                }
                front.enabled=review>=231 && review<621;
                front.transform.position=look+new Vector3(2.5f,1.5f,9.6f);
                front.transform.LookAt(look);
                if(frame<60 && frame%12==11)
                {
                    foreach(var skin in Object.FindObjectsOfType<SkinnedMeshRenderer>())
                    {
                        if(!skin.enabled||skin.gameObject.layer!=28)continue;
                        var baked=new Mesh();skin.BakeMesh(baked);baked.RecalculateBounds();
                        Debug.Log("Stage mesh "+skin.name+" c="+(skin.transform.TransformPoint(baked.bounds.center)-new Vector3(180,0,180))+" size="+baked.bounds.size+" scale="+skin.transform.lossyScale);
                        Object.Destroy(baked);
                    }
                    var old=RenderTexture.active;
                    RenderTexture.active=(RenderTexture)stage.Image;
                    var tex=new Texture2D(stage.Image.width,stage.Image.height,TextureFormat.RGBA32,false);
                    tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
                    tex.Apply();
                    File.WriteAllBytes("Library/Roster"+frame/12+".png",tex.EncodeToPNG());
                    RenderTexture.active=old;
                    Object.Destroy(tex);
                }
                if(tick==59 && hero.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length!=2)errors++;
                if(tick==59)
                {
                    var systems=trail.GetComponentsInChildren<ParticleSystem>();
                    int emitted=systems.Sum(s=>s.particleCount);
                    File.AppendAllText("Library/Roster.result"," particles "+emitted+" contacts "+contacts);
                    if(emitted==0 || systems.Length!=5 || trail.Grass(Vector3.zero) || !trail.Grass(new Vector3(5,0,3)) || contacts<30)
                        errors++;
                }
                if(++frame<1420)return;
                if(autoSteps!=99 || shed<8)errors++;
                File.AppendAllText("Library/Roster.result",$" min sprint edge down {edgeDown:F3}");
                File.AppendAllText("Library/Roster.result",$" skinned tip bend {tipBend:F3} shed during travel {scattered}");
                File.AppendAllText("Library/Roster.result",$" idle tip {hanging:F3} falling tip {rising:F3} colliding leaves {contactsOnBody}");
                if(hanging>=0 || rising<=hanging+.08f || contactsOnBody==0)errors++;
                if(edgeDown<.75f || leaves.Length!=10 || tipBend<.18f || scattered<6)errors++;
                File.AppendAllText("Library/Roster.result",$" moving autos {autoSteps} loose leaves {shed} leaf groups {leaves.Length} rest {restLeaf:F3} moving {maxLeaf:F3}");
                var skins=hero.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                int triangles=skins.Sum(s=>s.sharedMesh.triangles.Length/3);
                if(skins.Count(s=>s.enabled)!=2 || !skins.Any(s=>s.enabled && s.sharedMesh.name=="Broccosloan • split bark") || !skins.Any(s=>s.enabled && s.sharedMesh.name=="Broccosloan"))errors++;
                File.AppendAllText("Library/Roster.result"," triangles "+triangles+" walking Q "+walkingTicks+" visible "+string.Join(",",skins.Where(s=>s.enabled).Select(s=>s.sharedMesh.name))+" errors "+errors);
                if(walkingTicks!=107 || triangles>30000)errors++;
                var extra=front.targetTexture;
                front.targetTexture=null;front.enabled=false;
                extra.Release();Object.Destroy(extra);
                var target=garden.targetTexture;
                garden.targetTexture=null;garden.enabled=false;
                target.Release();Object.Destroy(target);
                stage.Dispose();
                Debug.Log("Roster check errors "+errors);
                SessionState.SetInt(Key+"Exit",errors==0?0:1);
            }
            catch(System.Exception e){File.AppendAllText("Library/Roster.result",e.ToString());Debug.LogException(e);SessionState.SetInt(Key+"Exit",1);}
            Time.captureDeltaTime=previousDelta;
            EditorApplication.update-=Tick;
            EditorApplication.isPlaying=false;
        }
    }
}





