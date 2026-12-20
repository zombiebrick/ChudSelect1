using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Sloan = ChudSelect.Champions.Broccosloan.PickleController;

namespace ChudSelect.Editor
{
    // Numerical poses only. Never evaluate a clip on the user's character.
    public sealed class AnimationWorkshop : EditorWindow
    {
        const int Limit=900;
        struct Joint
        {
            public Vector3 p,s;
            public Quaternion q;
            public Matrix4x4 Matrix => Matrix4x4.TRS(p,q,s);
            public static Joint Blend(Joint a,Joint b,float t)=>new Joint {
                p=Vector3.Lerp(a.p,b.p,t),s=Vector3.Lerp(a.s,b.s,t),q=Quaternion.Slerp(a.q,b.q,t)};
        }
        sealed class Pose
        {
            public Joint[] joints;
            public long tick;
            public float time;
            public int frame;
            public string action;
            public bool embedded,weapon;
            public Vector3 tip,hilt;
            public float floorMin=float.NaN, slip=float.NaN, grip=float.NaN, drift=float.NaN;
            public bool Issue=>floorMin<-.025f || slip>.65f || grip>.24f || drift>.05f;
        }
        sealed class Track
        {
            public Transform root;
            public Sloan sloan;
            public Transform[] nodes;
            public string[] paths;
            public int[] parent,feet;
            public int hand=-1;
            public readonly List<Pose> frames=new List<Pose>();
            public float floor,sole;
            public Track(Transform target,float ground,float foot)
            {
                if(!target)throw new ArgumentException("Select a rig root.");
                root=target;
                floor=ground;sole=foot;
                sloan=root.GetComponent<Sloan>();
                var bones=new HashSet<Transform>{root};
                foreach(var skin in target.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var chain=skin.bones;
                    foreach(var tip in chain)
                        if(tip && tip.IsChildOf(root))
                            for(var bone=tip;bone!=root && bones.Add(bone);bone=bone.parent){}
                    if(sloan && chain.Length>40 && chain[29] && chain[29].position==sloan.TestAnkle)
                    {
                        handBone=chain[4];ankles=new[]{chain[29],chain[35]};
                    }
                }
                var hierarchy=target.GetComponentsInChildren<Transform>(true);
                nodes=bones.Count>1?hierarchy.Where(bones.Contains).ToArray():hierarchy;
                if(nodes.Length>512)throw new ArgumentException("Select a smaller rig (512 transforms maximum).");
                paths=nodes.Select(t=>AnimationUtility.CalculateTransformPath(t,target)).ToArray();
                parent=nodes.Select(t=>Array.IndexOf(nodes,t.parent)).ToArray();
                hand=Array.IndexOf(nodes,handBone);
                feet=Enumerable.Range(0,nodes.Length).Where(i=>ankles!=null?ankles.Contains(nodes[i]):
                    System.Text.RegularExpressions.Regex.IsMatch(nodes[i].name,"foot|ankle",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToArray();
            }
            Transform handBone;
            Transform[] ankles;
            public Pose Snapshot()
            {
                var pose=new Pose { joints=new Joint[nodes.Length],tick=Time.frameCount,frame=Time.frameCount,
                    time=Time.time,action="Pose" };
                for(int i=0;i<nodes.Length;i++)
                {
                    var t=nodes[i];
                    pose.joints[i]=i==0?new Joint{p=t.position,q=t.rotation,s=t.lossyScale}:
                        new Joint{p=t.localPosition,q=t.localRotation,s=t.localScale};
                }
                if(sloan)
                {
                    var k=sloan.State;
                    pose.tick=k.Tick;
                    pose.action=k.Action+" "+k.Combo+" / "+k.BladeAge;
                    pose.embedded=k.Embedded;
                    pose.weapon=!k.Transformed;
                    if(pose.weapon)
                    {
                        pose.tip=sloan.BladeTip;pose.hilt=sloan.SwordGrip;
                        pose.floorMin=pose.tip.y-floor;
                        if(hand>=0 && !pose.embedded && k.Combo>0 && k.EFrame<0)
                            pose.grip=Vector3.Distance(nodes[hand].position,pose.hilt);
                    }
                }
                return pose;
            }
            public Matrix4x4[] World(Pose a,Pose b,float mix)
            {
                var result=new Matrix4x4[nodes.Length];
                for(int i=0;i<nodes.Length;i++)
                {
                    int prev=parent[i];
                    var m=Joint.Blend(a.joints[i],b.joints[i],mix).Matrix;
                    result[i]=prev<0?m:result[prev]*m;
                }
                return result;
            }
            public void Append(Pose pose)
            {
                var world=World(pose,pose,0);
                var last=frames.LastOrDefault();
                var prior=last!=null?World(last,last,0):null;
                foreach(int i in feet)
                {
                    Vector3 p=world[i].GetColumn(3);
                    float y=p.y-floor;
                    pose.floorMin=float.IsNaN(pose.floorMin)?y:Mathf.Min(y,pose.floorMin);
                    if(last==null || y>sole || pose.time<=last.time)continue;
                    Vector3 old=prior[i].GetColumn(3);
                    if(old.y-floor>sole)continue;
                    float speed=Vector3.ProjectOnPlane(p-old,Vector3.up).magnitude/(pose.time-last.time);
                    pose.slip=float.IsNaN(pose.slip)?speed:Mathf.Max(pose.slip,speed);
                }
                if(pose.embedded)
                {
                    if(last==null || !last.embedded)plant=pose.tip;
                    pose.drift=Vector3.Distance(plant,pose.tip);
                }
                frames.Add(pose);
            }
            Vector3 plant;
            public void Sample(AnimationClip clip)
            {
                if(!clip || clip.humanMotion)throw new ArgumentException("Choose a Generic transform clip. Record Humanoid animation live.");
                var bindings=new List<(int bone,int channel,int axis,AnimationCurve curve)>();
                foreach(var b in AnimationUtility.GetCurveBindings(clip))
                {
                    int i=Array.IndexOf(paths,b.path);
                    if(i<0 || b.type!=typeof(Transform))continue;
                    var key=b.propertyName.Split('.');
                    if(key.Length!=2 || key[1].Length!=1)continue;
                    int axis="xyzw".IndexOf(key[1],StringComparison.Ordinal);
                    int channel=key[0] switch{
                        "m_LocalPosition"=>0, "localPosition"=>0,
                        "m_LocalRotation"=>1, "localRotation"=>1,
                        "m_LocalScale"=>2, "localScale"=>2,
                        _=>-1};
                    if(channel<0 || axis<0 || (axis==3 && channel!=1))continue;
                    var curve=AnimationUtility.GetEditorCurve(clip,b);
                    if(curve!=null)bindings.Add((i,channel,axis,curve));
                }
                if(bindings.Count==0)throw new ArgumentException("No matching position, quaternion or scale curves. Select the clip's model root.");
                var source=Snapshot();
                int count=Mathf.Clamp(Mathf.CeilToInt(clip.length*60)+1,2,Limit);
                for(int f=0;f<count;f++)
                {
                    float time=f*clip.length/(count-1);
                    var p=new Pose{joints=(Joint[])source.joints.Clone(),frame=f,tick=f,time=time,action="Clip"};
                    foreach(var b in bindings)
                    {
                        ref Joint j=ref p.joints[b.bone];
                        float v=b.curve.Evaluate(time);
                        if(b.channel==0)j.p[b.axis]=v;
                        else if(b.channel==1)j.q[b.axis]=v;
                        else j.s[b.axis]=v;
                    }
                    for(int j=0;j<p.joints.Length;j++)p.joints[j].q=p.joints[j].q.normalized;
                    Append(p);
                }
            }
        }

        static Track track;
        static int cursor,pin;
        static bool recording;
        static float mix;
        public static int Count=>track?.frames.Count??0;
        [MenuItem("Chud Select/Tools/Animation Workshop")]
        static void Open()=>GetWindow<AnimationWorkshop>("Animation Workshop");
        public static void StartCapture(Transform root)=>Begin(root,0,.4f);
        static void Begin(Transform root,float floor,float sole)
        {
            if(!Application.isPlaying || !root || !root.gameObject.scene.isLoaded)
                throw new InvalidOperationException("Enter Play and choose a live character root.");
            var next=new Track(root,floor,sole);
            next.Append(next.Snapshot());
            StopCapture();track=next;cursor=pin=0;mix=0;playing=false;
            recording=true;
            EditorApplication.update+=Capture;
        }
        static void Capture()
        {
            if(!Application.isPlaying || !track.root || Count>=Limit){StopCapture();return;}
            if(Time.frameCount==track.frames[Count-1].frame)return;
            if(Array.Exists(track.nodes,n=>!n)){StopCapture();return;}
            track.Append(track.Snapshot());
            cursor=Count-1;
        }
        public static void StopCapture(){recording=false;EditorApplication.update-=Capture;}
        public static void SelectFrame(int index)
        {
            if(index<0 || index>=Count)throw new ArgumentOutOfRangeException(nameof(index));
            StopCapture();cursor=index;mix=0;playing=false;
            if(HasOpenInstances<AnimationWorkshop>())GetWindow<AnimationWorkshop>(false,null,false).Repaint();
        }
        public static string Export()
        {
            if(Count==0)throw new InvalidOperationException("No samples to export.");
            var dir=Directory.CreateDirectory("Library/ChudTools");
            var path=Path.Combine(dir.FullName,"Motion-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".csv");
            using(var file=new StreamWriter(path))
            {
                file.WriteLine("index,frame,tick,seconds,action,min_y_m,near_floor_speed_mps,hilt_gap_m,plant_drift_m,review");
                int i=0;
                foreach(var s in track.frames)
                    file.WriteLine(FormattableString.Invariant($"{i++},{s.frame},{s.tick},{s.time:F4},{s.action},{s.floorMin:F4},{s.slip:F4},{s.grip:F4},{s.drift:F4},{s.Issue}"));
            }
            return path;
        }

        Transform target;
        AnimationClip clip;
        float ground,foot=.4f,yaw=37,pitch=14,zoom=1;
        int bone;
        string message;
        Vector2 scroll;
        static bool playing;
        bool ghost=true;
        double nextFrame;
        static readonly Color Gold=new Color(1,.73f,.29f),Mint=new Color(.39f,.91f,.74f);
        static string Number(float x)=>float.IsNaN(x)?"—":x.ToString("0.000",CultureInfo.InvariantCulture);
        void OnEnable(){minSize=new Vector2(370,520);}
        void Update()
        {
            if(recording){playing=false;Repaint();}
            if(!playing || Count<2 || EditorApplication.timeSinceStartup<nextFrame)return;
            cursor=(cursor+1)%Count;
            float dt=cursor+1<Count?track.frames[cursor+1].time-track.frames[cursor].time:1/30f;
            nextFrame=EditorApplication.timeSinceStartup+Mathf.Clamp(dt,.005f,.3f);
            Repaint();
        }
        void Run(System.Action action)
        {
            try{message=null;playing=false;action();}
            catch(Exception ex){message=ex.Message;}
        }
        void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            using(new EditorGUILayout.HorizontalScope())
            {
                target=(Transform)EditorGUILayout.ObjectField("Rig root",target,typeof(Transform),true);
                if(GUILayout.Button("Selected",GUILayout.Width(66)))target=Selection.activeTransform;
                if(GUILayout.Button("Sloan",GUILayout.Width(52)))
                {
                    var hero=FindObjectsOfType<Sloan>().FirstOrDefault(x=>!x.Hostile);
                    if(hero){target=hero.transform;message=null;}
                    else message="No friendly Sloan in Play. Enter training as Sloan.";
                }
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Floor Y",GUILayout.Width(50));ground=EditorGUILayout.FloatField(ground);
                GUILayout.Label("Ankle band (m)",GUILayout.Width(92));foot=Mathf.Max(0,EditorGUILayout.FloatField(foot));
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUI.DisabledScope(!Application.isPlaying || !target || recording))
                    if(GUILayout.Button("Record live"))Run(()=>Begin(target,ground,foot));
                using(new EditorGUI.DisabledScope(!recording))
                    if(GUILayout.Button("Stop"))StopCapture();
                using(new EditorGUI.DisabledScope(Count==0))
                    if(GUILayout.Button("Export CSV"))Run(()=>message=Export());
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                clip=(AnimationClip)EditorGUILayout.ObjectField("Generic clip",clip,typeof(AnimationClip),false);
                using(new EditorGUI.DisabledScope(!target || !clip || recording))
                    if(GUILayout.Button("Sample",GUILayout.Width(64)))Run(()=>{
                        var next=new Track(target,ground,foot);next.Sample(clip);
                        track=next;cursor=pin=0;mix=0;
                    });
            }
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,MessageType.Info);
            if(Count==0)EditorGUILayout.HelpBox(
                "Select a character root and record in Play. For Sloan choose the quick target above. Alternatively sample a matching Generic clip. A new take replaces the previous one.",MessageType.Info);
            else Timeline();
            EditorGUILayout.EndScrollView();
        }
        void Timeline()
        {
            var frames=track.frames;
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label((recording?"● Recording   ":"Take   ")+Count+" / "+Limit,EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(track.nodes.Length+" joints   •   "+track.feet.Length+" feet");
            }
            var rect=GUILayoutUtility.GetRect(120,Mathf.Max(190,position.height-364),GUILayout.ExpandWidth(true));
            if(rect.Contains(Event.current.mousePosition))
            {
                var e=Event.current;
                if(e.type==EventType.MouseDrag)
                {
                    yaw+=e.delta.x*.65f;pitch=Mathf.Clamp(pitch-e.delta.y*.5f,-85,85);
                    e.Use();Repaint();
                }
                else if(e.type==EventType.ScrollWheel)
                {
                    zoom=Mathf.Clamp(zoom*Mathf.Pow(.93f,e.delta.y),.1f,12);
                    e.Use();Repaint();
                }
            }
            if(Event.current.type==EventType.Repaint)Draw(rect);
            var flags=GUILayoutUtility.GetRect(100,7,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(flags,new Color(.09f,.2f,.18f));
            for(int i=0;i<Count;i++)
                if(frames[i].Issue)EditorGUI.DrawRect(new Rect(flags.x+i*flags.width/Count,flags.y,Mathf.Max(1,flags.width/Count),7),Gold);
            EditorGUI.DrawRect(new Rect(flags.x+cursor*flags.width/Count,flags.y,2,7),Color.white);
            using(new EditorGUI.DisabledScope(recording))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button(playing?"Pause":"Play",GUILayout.Width(50)))playing=!playing;
                    if(GUILayout.Button("‹",GUILayout.Width(26))){playing=false;cursor=Mathf.Max(0,cursor-1);}
                    int f=EditorGUILayout.IntSlider(cursor,0,Count-1);
                    if(f!=cursor){cursor=f;playing=false;}
                    if(GUILayout.Button("›",GUILayout.Width(26))){playing=false;cursor=Mathf.Min(Count-1,cursor+1);}
                    if(GUILayout.Button("Next flag",GUILayout.Width(77)))
                    {
                        playing=false;
                        for(int j=1;j<=Count;j++)
                        {
                            int n=(cursor+j)%Count;
                            if(frames[n].Issue){cursor=n;break;}
                        }
                    }
                }
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("Pin "+cursor,GUILayout.Width(70))){pin=cursor;mix=0;}
                    ghost=GUILayout.Toggle(ghost,"Ghost",GUILayout.Width(60));
                    GUILayout.Label("Blend to "+pin,GUILayout.Width(85));
                    mix=EditorGUILayout.Slider(mix,0,1);
                }
            }
            bone=Mathf.Clamp(bone,0,track.paths.Length-1);
            bone=EditorGUILayout.Popup("Track joint",bone,track.paths);
            var pose=frames[cursor];
            var at=track.World(pose,pose,0)[bone].GetColumn(3);
            GUILayout.Label("Frame "+pose.frame+"    Tick "+pose.tick+"    "+pose.action+"    "+pose.time.ToString("0.000")+" s",EditorStyles.boldLabel);
            GUILayout.Label("Joint XYZ    "+Number(at.x)+"    "+Number(at.y)+"    "+Number(at.z)+" m");
            GUILayout.Label("Lowest    "+Number(pose.floorMin)+" m       Slide    "+Number(pose.slip)+" m/s");
            GUILayout.Label("Hilt gap    "+Number(pose.grip)+" m       Plant drift    "+Number(pose.drift)+" m");
            EditorGUILayout.HelpBox("Amber marks need review. Metrics use the raw cursor pose. Drag to orbit, scroll to zoom.",MessageType.None);
        }
        void Draw(Rect r)
        {
            EditorGUI.DrawRect(r,new Color(.048f,.081f,.101f));
            var view=Quaternion.Euler(pitch,yaw,0);
            var here=track.frames[cursor];
            Vector3 origin=here.joints[0].p;
            var pose=track.World(here,track.frames[pin],mix);
            float scale=Mathf.Min(r.width,r.height)*.185f*zoom;
            Vector3 Project(Vector3 p)
            {
                var q=view*(p-origin);
                return new Vector3(r.width*.5f+q.x*scale,r.height*.73f-q.y*scale,0);
            }
            Handles.BeginGUI();
            GUI.BeginGroup(r);
            var restore=Handles.color;
            try
            {
                Handles.color=new Color(.14f,.25f,.28f);
                var floor=new Vector3(origin.x,track.floor,origin.z);
                for(int j=-5;j<=5;j++)
                {
                    var a=floor+Vector3.right*j;var b=floor+Vector3.forward*j;
                    Handles.DrawLine(Project(a-Vector3.forward*5),Project(a+Vector3.forward*5));
                    Handles.DrawLine(Project(b-Vector3.right*5),Project(b+Vector3.right*5));
                }
                void Skeleton(Matrix4x4[] joints,Color tint)
                {
                    Handles.color=tint;
                    for(int j=1;j<joints.Length;j++)
                    {
                        int k=track.parent[j];
                        if(k<0)continue;
                        Handles.DrawLine(Project(joints[j].GetColumn(3)),Project(joints[k].GetColumn(3)),1.7f);
                    }
                }
                if(ghost && pin!=cursor)Skeleton(track.World(track.frames[pin],track.frames[pin],0),new Color(.67f,.69f,.82f,.45f));
                Skeleton(pose,Mint);
                if(here.weapon && mix==0)
                {
                    Handles.color=Gold;
                    Handles.DrawLine(Project(here.hilt),Project(here.tip),4);
                    for(int i=Mathf.Max(1,cursor-20);i<=cursor;i++)
                    {
                        var a=track.frames[i-1];var b=track.frames[i];
                        if(a.weapon && b.weapon)Handles.DrawLine(Project(a.tip),Project(b.tip));
                    }
                }
                var focus=Project(pose[Mathf.Clamp(bone,0,pose.Length-1)].GetColumn(3));
                EditorGUI.DrawRect(new Rect(focus.x-3,focus.y-3,6,6),Gold);
            }
            finally{Handles.color=restore;GUI.EndGroup();Handles.EndGUI();}
        }
        public static void SmokeTest()
        {
            var root=EditorUtility.CreateGameObjectWithHideFlags("Workshop check",HideFlags.HideAndDontSave);
            var clip=new AnimationClip{legacy=true,hideFlags=HideFlags.HideAndDontSave};
            try
            {
                var foot=EditorUtility.CreateGameObjectWithHideFlags("Foot",HideFlags.HideAndDontSave);
                foot.transform.SetParent(root.transform,false);
                clip.SetCurve("Foot",typeof(Transform),"m_LocalPosition.x",AnimationCurve.Linear(0,0,1,1));
                clip.SetCurve("Foot",typeof(Transform),"m_LocalPosition.y",AnimationCurve.Linear(0,0,1,-.2f));
                var test=new Track(root.transform,0,.4f);
                test.Sample(clip);
                var last=test.frames.Last();
                var blended=test.World(test.frames[0],last,.5f)[1].GetColumn(3);
                if(test.frames.Count!=61 || !last.Issue || Mathf.Abs(last.slip-1)>.01f ||
                    Mathf.Abs(blended.x-.5f)>.001f || Mathf.Abs(last.floorMin+.2f)>.001f || foot.transform.localPosition!=Vector3.zero)
                    throw new InvalidOperationException("Workshop pose sampling or contact detection failed.");
            }
            finally{DestroyImmediate(clip);DestroyImmediate(root);}
        }
    }
}
