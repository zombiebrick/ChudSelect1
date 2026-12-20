using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect.Editor
{
    // Capture render geometry rather than AnimationClips. Several heroes drive bones
    // directly and rebuild their weapons, roots and impact meshes during play.
    public sealed class ReplayInspector : EditorWindow
    {
        sealed class Part
        {
            public Mesh mesh;
            public bool stroke;
            public Matrix4x4 local;
            public Material[] paint;
            public readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
            public MaterialPropertyBlock[] overrides;
        }
        sealed class Sample
        {
            public int frame;
            public double time;
            public Vector3 origin;
            public long bytes;
            public readonly List<Part> parts=new List<Part>();
            public readonly Dictionary<Material,Material> copies=new Dictionary<Material,Material>();

            public void Dispose()
            {
                foreach(var p in parts)if(p.mesh)DestroyImmediate(p.mesh);
                foreach(var m in copies.Values)if(m)DestroyImmediate(m);
                parts.Clear();
                copies.Clear();
            }

            public void Add(Renderer r,Camera camera)
            {
                if(!r || !r.enabled || r.forceRenderingOff || r.gameObject.layer==29 || r.gameObject.layer==30 ||
                    r.shadowCastingMode==ShadowCastingMode.ShadowsOnly)return;
                var local=Matrix4x4.Translate(-origin)*r.localToWorldMatrix;
                Mesh mesh;
                if(r is MeshRenderer)
                {
                    if(!r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || filter.sharedMesh.vertexCount==0)return;
                    mesh=Instantiate(filter.sharedMesh);
                }
                else
                {
                    var skin=r as SkinnedMeshRenderer;
                    var line=r as LineRenderer;
                    var trail=r as TrailRenderer;
                    if(skin ? !skin.sharedMesh : !camera || !(line && line.positionCount>=2 || trail && trail.positionCount>=2))return;
                    mesh=new Mesh();
                    try
                    {
                        if(skin){mesh.indexFormat=skin.sharedMesh.indexFormat;skin.BakeMesh(mesh,false);}
                        else if(line)
                        {
                            line.BakeMesh(mesh,camera,false);
                            if(line.useWorldSpace)local=Matrix4x4.Translate(-origin);
                        }
                        else
                        {
                            trail.BakeMesh(mesh,camera,false);
                            local=Matrix4x4.Translate(-origin);
                        }
                    }
                    catch { DestroyImmediate(mesh);throw; }
                }
                if(mesh.vertexCount==0){DestroyImmediate(mesh);return;}
                mesh.hideFlags=HideFlags.HideAndDontSave;
                var part=new Part{mesh=mesh,local=local,stroke=r is LineRenderer || r is TrailRenderer};
                parts.Add(part);
                r.GetPropertyBlock(part.properties);
                part.paint=r.sharedMaterials;
                if(r.HasPropertyBlock())part.overrides=new MaterialPropertyBlock[part.paint.Length];
                for(int i=0;i<part.paint.Length;i++)
                {
                    var original=part.paint[i];
                    if(!original)continue;
                    if(part.overrides!=null)
                    {
                        var slot=new MaterialPropertyBlock();
                        r.GetPropertyBlock(slot,i);
                        if(!slot.isEmpty)part.overrides[i]=slot;
                    }
                    if(!copies.TryGetValue(original,out var material))
                    {
                        material=new Material(original){hideFlags=HideFlags.HideAndDontSave};
                        copies.Add(original,material);
                        bytes+=4096;
                    }
                    part.paint[i]=material;
                }
                // Budget both host and device storage, with a margin for native buffers.
                bytes+=2048+mesh.vertexCount*144L;
                for(int i=0;i<mesh.subMeshCount;i++)bytes+=mesh.GetIndexCount(i)*8L;
            }
        }

        const long Budget=256L*1024*1024;
        const int Limit=360;
        readonly List<Sample> frames=new List<Sample>();
        readonly List<Renderer> renderers=new List<Renderer>();
        PreviewRenderUtility preview;
        Material clay;
        bool studio=true;
        GameObject subject,partner;
        bool recording,playing,follow=true;
        long bytes;
        int index,lastFrame=-1,rate=10;
        double nextSample,clock;
        float yaw=25,pitch=12,distance=5.8f,speed=1;
        Vector3 focus=new Vector3(0,1.3f,0);
        string notice="Enter Play and select a champion root in the Hierarchy.";
        bool dragging;
        [MenuItem("Chud Select/Tools/Replay Inspector")]
        public static void Open()=>GetWindow<ReplayInspector>("Replay Inspector");

        public static string Command(string action,GameObject target=null,int frame=-1,float yaw=25f,float pitch=12f,float distance=5f)
        {
            var w=GetWindow<ReplayInspector>("Replay Inspector",false);
            switch(action)
            {
                case "record": w.StartTake(target?target:Selection.activeGameObject,null);break;
                case "stop": w.Stop();break;
                case "seek": w.Seek(frame);break;
                case "orbit":
                    w.yaw=yaw;w.pitch=Clamp(pitch,-88,88);w.distance=Clamp(distance,.25f,100);
                    break;
                case "clear": w.Clear();break;
                case "studio": w.studio=true;break;
                case "materials": w.studio=false;break;
                case "export": if(frame>=0)w.Seek(frame);return w.Export();
                case "status": break;
                default: throw new ArgumentException("Expected record, stop, status, seek, orbit, studio, materials, clear or export");
            }
            w.Repaint();
            return w.Status();
        }

        string Status()=> $"recording={recording} frames={frames.Count} index={index} "+notice;
        void OnEnable()
        {
            minSize=new Vector2(405,330);
            EditorApplication.update+=Tick;
            EditorApplication.playModeStateChanged+=Mode;
        }
        void OnDisable()
        {
            EditorApplication.update-=Tick;
            EditorApplication.playModeStateChanged-=Mode;
            Clear();
        }
        void Mode(PlayModeStateChange change)
        {
            if(change==PlayModeStateChange.ExitingPlayMode || change==PlayModeStateChange.ExitingEditMode)Clear();
        }
        void Clear()
        {
            Stop();
            foreach(var frame in frames)frame.Dispose();
            frames.Clear();renderers.Clear();
            index=0;bytes=0;
            preview?.Cleanup();preview=null;
            if(clay)DestroyImmediate(clay);
            notice="Recording cleared.";
        }
        void Stop()
        {
            recording=playing=false;
            if(frames.Count>0)notice="Reviewing a snapshot. Gameplay is independent.";
        }

        void StartTake(GameObject target,GameObject other)
        {
            if(!EditorApplication.isPlaying || !target || !target.scene.IsValid() || !target.activeInHierarchy ||
                EditorUtility.IsPersistent(target))throw new InvalidOperationException("Select a live character root during Play.");
            if(other && (!other.scene.IsValid() || !other.activeInHierarchy || other.transform.IsChildOf(target.transform) ||
                target.transform.IsChildOf(other.transform)))throw new InvalidOperationException("Choose a separate live opponent or clear the second field.");
            target.GetComponentsInChildren(false,renderers);
            if(renderers.Count==0 || renderers.Count>256)throw new InvalidOperationException("Select a smaller character hierarchy containing 1–256 renderers.");
            Clear();
            subject=target;
            partner=other;
            focus=new Vector3(0,1.3f,0);
            recording=true;
            notice="Recording "+target.name+" · oldest frames roll off";
            nextSample=0;lastFrame=-1;
            Capture();
        }

        void Capture()
        {
            if(!subject || !subject.activeInHierarchy){Stop();return;}
            int frame=Time.frameCount;
            double now=Time.unscaledTimeAsDouble;
            if(frame==lastFrame || now+1e-5<nextSample)return;
            nextSample=MaxPeriod(nextSample,now,1.0/rate);
            lastFrame=frame;
            var shot=new Sample{frame=frame,time=now,origin=subject.transform.position};
            try
            {
                var camera=Camera.main;
                void Gather(GameObject actor)
                {
                    actor.GetComponentsInChildren(false,renderers);
                    if(renderers.Count>256)throw new InvalidOperationException("Choose an actor rather than the entire scene.");
                    foreach(var r in renderers)
                    {
                        shot.Add(r,camera);
                        if(shot.bytes>Budget)throw new InvalidOperationException("Single frame exceeds budget. Select a smaller hierarchy.");
                    }
                }
                Gather(subject);
                if(partner && partner.activeInHierarchy)Gather(partner);
                if(shot.parts.Count==0){notice="Waiting for a visible mesh.";return;}
            }
            catch
            {
                shot.Dispose();
                Stop();
                throw;
            }
            while(frames.Count>=Limit || bytes+shot.bytes>Budget)
            {
                bytes-=frames[0].bytes;frames[0].Dispose();frames.RemoveAt(0);
            }
            bytes+=shot.bytes;
            frames.Add(shot);
            index=frames.Count-1;
            Repaint();
        }
        static double MaxPeriod(double next,double now,double delta)=>next>now-delta?next+delta:now+delta;
        void Tick()
        {
            if(recording && EditorApplication.isPlaying && !EditorApplication.isPaused)
            {
                try{Capture();}catch(Exception e){notice=e.Message;Repaint();}
            }
            if(!playing || frames.Count<2)return;
            double now=EditorApplication.timeSinceStartup;
            double elapsed=(now-clock)*speed;
            if(elapsed>frames[frames.Count-1].time-frames[0].time)
            {
                index=0;clock=now;
            }
            while(index+1<frames.Count && frames[index+1].time-frames[0].time<=elapsed)index++;
            Repaint();
        }
        void Seek(int i)
        {
            if(i<0 || i>=frames.Count)throw new ArgumentOutOfRangeException(nameof(i),"Choose a recorded frame.");
            Stop();index=i;Repaint();
        }

        Texture DrawPose(Rect rect)
        {
            if(preview==null)
            {
                preview=new PreviewRenderUtility();
                preview.lights[0].intensity=3.5f;
                preview.lights[0].transform.rotation=Quaternion.Euler(42,35,0);
                preview.lights[1].intensity=2f;
                preview.lights[1].transform.rotation=Quaternion.Euler(28,-145,0);
                preview.ambientColor=new Color(.75f,.79f,.83f);
            }
            if(studio && !clay)
            {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/ChudSelect/Editor/ChudTools/ReplayClay.shader");
                if(shader)clay=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            var shot=frames[index];
            var offset=follow?Vector3.zero:shot.origin-frames[0].origin;
            var lens=preview.camera;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(.07f,.089f,.109f);
            lens.nearClipPlane=.018f;lens.farClipPlane=220;lens.fieldOfView=40;
            var turn=Quaternion.Euler(pitch,180+yaw,0);
            lens.transform.SetPositionAndRotation(focus-turn*Vector3.forward*distance,turn);
            preview.BeginPreview(rect,GUIStyle.none);
            Texture image;
            try
            {
                lens.clearFlags=CameraClearFlags.SolidColor;
                lens.backgroundColor=new Color(.21f,.27f,.33f);
                foreach(var p in shot.parts)
                {
                    var matrix=Matrix4x4.Translate(offset)*p.local;
                    if(studio && clay)
                    {
                        if(p.stroke)continue;
                        for(int i=0;i<Min(p.paint.Length,p.mesh.subMeshCount);i++)
                            if(p.paint[i] && p.paint[i].renderQueue<2900)preview.DrawMesh(p.mesh,matrix,clay,i,null);
                        continue;
                    }
                    for(int i=0;i<p.paint.Length && p.mesh.subMeshCount>0;i++)
                        if(p.paint[i])preview.DrawMesh(p.mesh,matrix,p.paint[i],Min(i,p.mesh.subMeshCount-1),p.overrides?[i]??p.properties);
                }
                preview.Render(true);
            }
            finally{image=preview.EndPreview();}
            return image;
        }

        string Export()
        {
            if(frames.Count==0)throw new InvalidOperationException("Record a frame before exporting.");
            Stop();
            string path=Path.GetFullPath("Library/ChudTools/Replay/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffff")+"-"+frames[index].frame+".png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var old=RenderTexture.active;
            Texture2D tex=null;
            try
            {
                var output=DrawPose(new Rect(0,0,960,540)) as RenderTexture;
                if(!output)throw new InvalidOperationException("Preview texture is unavailable.");
                RenderTexture.active=output;
                tex=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,output.width,output.height),0,0);
                tex.Apply();
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally{RenderTexture.active=old;if(tex)DestroyImmediate(tex);}
            notice=path;
            Repaint();
            return path;
        }

        void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUI.DisabledScope(recording))
                {
                    subject=(GameObject)EditorGUILayout.ObjectField(subject,typeof(GameObject),true);
                    if(GUILayout.Button("Selection",GUILayout.Width(80)))subject=Selection.activeGameObject;
                    rate=EditorGUILayout.IntPopup(rate,new[]{"2 Hz","5 Hz","10 Hz","15 Hz","30 Hz","60 Hz"},new[]{2,5,10,15,30,60},GUILayout.Width(70));
                }
                if(GUILayout.Button(recording?"Stop":"Record",GUILayout.Width(72)))
                {
                    try{if(recording)Stop();else StartTake(subject,partner);}catch(Exception e){notice=e.Message;}
                }
            }
            using(new EditorGUI.DisabledScope(recording))
                partner=(GameObject)EditorGUILayout.ObjectField("Second actor (optional)",partner,typeof(GameObject),true);
            var rect=GUILayoutUtility.GetRect(100,120,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            var ev=Event.current;
            if(ev.type==EventType.MouseDown && rect.Contains(ev.mousePosition)){dragging=true;ev.Use();}
            if(ev.type==EventType.MouseUp)dragging=false;
            if(ev.type==EventType.MouseDrag && dragging)
            {
                if(ev.button==0&&!ev.shift){yaw+=ev.delta.x*.55f;pitch=Clamp(pitch+ev.delta.y*.55f,-88,88);}
                else focus+=Quaternion.Euler(pitch,180+yaw,0)*new Vector3(-ev.delta.x,ev.delta.y,0)*distance*.00165f;
                ev.Use();Repaint();
            }
            if(ev.type==EventType.ScrollWheel && rect.Contains(ev.mousePosition))
            {
                distance=Clamp(distance*Exp(.05f*ev.delta.y),.25f,100);ev.Use();Repaint();
            }
            if(ev.type==EventType.Repaint)
            {
                EditorGUI.DrawRect(rect,new Color(.06f,.08f,.09f));
                if(frames.Count>0 && !recording)GUI.DrawTexture(rect,DrawPose(rect),ScaleMode.ScaleToFit,false);
                else GUI.Label(rect,recording?"Recording in Play   •   Stop to review":"Select a live actor root and press Record",EditorStyles.centeredGreyMiniLabel);
            }
            using(new EditorGUI.DisabledScope(frames.Count==0))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("◀",GUILayout.Width(34)))Seek(Max(0,index-1));
                    int i=EditorGUILayout.IntSlider(index,0,Max(0,frames.Count-1));
                    if(i!=index)Seek(i);
                    if(GUILayout.Button("▶",GUILayout.Width(34)))Seek(Min(frames.Count-1,index+1));
                }
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button(playing?"Pause":"Loop",GUILayout.Width(60)))
                    {
                        if(playing)Stop();
                        else if(frames.Count>1)
                        {
                            Stop();playing=true;
                            clock=EditorApplication.timeSinceStartup-(frames[index].time-frames[0].time)/speed;
                        }
                    }
                    using(new EditorGUI.DisabledScope(playing))speed=EditorGUILayout.Popup(speed<.5f?0:speed<1?1:2,new[]{"¼×","½×","1×"},GUILayout.Width(53)) switch{0=>.25f,1=>.5f,_=>1f};
                    follow=GUILayout.Toggle(follow,"Follow",GUILayout.Width(60));
                    studio=GUILayout.Toggle(studio,"Studio",GUILayout.Width(59));
                    if(GUILayout.Button("Reset view")){focus=new Vector3(0,1.3f,0);yaw=25;pitch=12;distance=5.8f;}
                    if(GUILayout.Button("PNG")){try{Export();}catch(Exception e){notice=e.Message;}}
                    if(GUILayout.Button("Clear"))Clear();
                }
            }
            if(frames.Count>0)
            {
                var f=frames[index];
                EditorGUILayout.LabelField($"Frame {f.frame}   •   +{f.time-frames[0].time:F3} s   •   {frames.Count} samples   •   ~{bytes/1048576} MiB");
            }
            EditorGUILayout.LabelField("Drag to orbit   •   Shift + drag to pan   •   Wheel to zoom",EditorStyles.miniLabel);
            EditorGUILayout.HelpBox(notice,MessageType.None);
        }
    }
}
