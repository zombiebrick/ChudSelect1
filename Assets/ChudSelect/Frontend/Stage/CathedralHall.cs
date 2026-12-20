using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Isolated cameras, meshes and volume. No scene lighting or render asset edits.
    public sealed class CathedralHall : IDisposable
    {
        const int Architecture=27, Floor=26;
        readonly List<Object> owned=new List<Object>();
        readonly Transform root;
        readonly Camera eye,mirror;
        readonly RenderTexture reflection;
        float clock, focus=.58f, requested=.58f;

        T Keep<T>(T o) where T:Object { owned.Add(o); return o; }

        public CathedralHall()
        {
            root=new GameObject("Hall of Five").transform;
            root.position=new Vector3(260,0,240);
            root.gameObject.layer=Architecture;
            eye=CameraNode("Choir",true);
            mirror=CameraNode("Marble reflection",false);
            reflection=new RenderTexture(512,288,24,RenderTextureFormat.ARGB32) {name="Sanctuary reflection"};
            reflection.Create();
            mirror.targetTexture=reflection;
            var stone=Keep(new Material(Resources.Load<Shader>("HallStone")));
            var floor=Keep(new Material(stone));
            floor.SetTexture("_Mirror",reflection);
            var packed=Resources.Load<TextAsset>("Hall").bytes;
            var wicks=new Dictionary<Vector3,float>();
            using(var r=new BinaryReader(new GZipStream(new MemoryStream(packed),CompressionMode.Decompress)))
            {
                int count=r.ReadInt32();
                for(int i=0;i<count;i++)
                {
                    int faces=r.ReadInt32();
                    bool ground=r.ReadInt32()!=0;
                    var pos=new List<Vector3>(faces*4);
                    var uv=new List<Vector3>(faces*4);
                    var ix=new List<int>(faces*6);
                    for(int j=0;j<faces;j++)
                    {
                        int n=r.ReadByte(),kind=r.ReadByte(),start=pos.Count;
                        // The authored Fire triangles all share the tip of each wick.
                        // Preserve their position and height, replacing only the fire.
                        if(kind==7 && n==3)
                        {
                            Vector3 tip=default;
                            float bottom=float.MaxValue;
                            for(int k=0;k<3;k++)
                            {
                                var vertex=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                                if(k==0 || vertex.y>tip.y)tip=vertex;
                                bottom=Min(vertex.y,bottom);
                            }
                            wicks[tip]=tip.y-bottom;
                            continue;
                        }
                        for(int k=0;k<n;k++)
                        {
                            pos.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                            uv.Add(new Vector3(kind,0,0));
                            if(k<2) continue;
                            ix.Add(start); ix.Add(start+k-1); ix.Add(start+k);
                        }
                    }
                    Surface(ground?Floor:Architecture,ground?floor:stone,pos,uv,ix);
                }
            }
            Shafts(wicks);
            var volume=root.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=60;
            var profile=Keep(ScriptableObject.CreateInstance<VolumeProfile>());
            volume.sharedProfile=profile;
            var grade=Keep(profile.Add<ColorAdjustments>());
            grade.contrast.Override(8);
            grade.saturation.Override(-5);
            var split=Keep(profile.Add<SplitToning>());
            split.shadows.Override(new Color(.464f,.49f,.537f));
            split.highlights.Override(new Color(.548f,.516f,.46f));
            var bloom=Keep(profile.Add<Bloom>());
            bloom.threshold.Override(.82f);
            bloom.intensity.Override(.54f);
            bloom.scatter.Override(.79f);
            var vignette=Keep(profile.Add<Vignette>());
            vignette.intensity.Override(.32f);
            vignette.smoothness.Override(.48f);
            Keep(profile.Add<Tonemapping>()).mode.Override(TonemappingMode.Neutral);
            Tick(0);
        }

        Camera CameraNode(string label,bool primary)
        {
            var cam=new GameObject(label).AddComponent<Camera>();
            cam.transform.SetParent(root,false);
            cam.cullingMask=1<<Architecture;
            if(primary) cam.cullingMask|=1<<Floor;
            cam.depth=primary?1:-20;
            cam.nearClipPlane=.12f;
            cam.farClipPlane=54;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.038f,.08f,.135f);
            cam.fieldOfView=49;
            cam.allowHDR=primary;
            cam.allowMSAA=false;
            var data=cam.GetUniversalAdditionalCameraData();
            data.renderShadows=false;
            data.volumeLayerMask=1<<Architecture;
            data.renderPostProcessing=primary;
            if(primary) data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            return cam;
        }

        void Surface(int layer,Material mat,List<Vector3> p,List<Vector3> uv,List<int> indices)
        {
            var go=new GameObject(mat.name) {layer=layer};
            go.transform.SetParent(root,false);
            var mesh=Keep(new Mesh {indexFormat=IndexFormat.UInt32});
            mesh.SetVertices(p); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var rend=go.AddComponent<MeshRenderer>();
            rend.sharedMaterial=mat;
            rend.shadowCastingMode=ShadowCastingMode.Off;
        }

        void Shafts(Dictionary<Vector3,float> wicks)
        {
            var p=new List<Vector3>();
            var uv=new List<Vector3>();
            var indices=new List<int>();
            void Beam(float x,float z,float spread,float y,float width)
            {
                int k=p.Count;
                p.Add(new Vector3(x+spread-width,-.4f,z-1));
                p.Add(new Vector3(x+spread+width,-.4f,z-1));
                p.Add(new Vector3(x+width*.39f,y,z));
                p.Add(new Vector3(x-width*.39f,y,z));
                uv.Add(new Vector3(0,0,z)); uv.Add(new Vector3(1,0,z));
                uv.Add(new Vector3(1,1,z)); uv.Add(new Vector3(0,1,z));
                indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            Beam(1.1f,17,-5,11,3.2f);
            Beam(3.3f,15,-6,10.5f,2.4f);
            Beam(6.9f,12,-8.5f,10,3.72f);
            Beam(7,7,-8,9,2.66f);
            Beam(-6,9,4,10,2.3f);
            Beam(5.7f,2.65f,-6.6f,7.5f,1.6f);
            foreach(var wick in wicks)
            {
                float height=wick.Value;
                var basePoint=wick.Key-Vector3.up*height;
                var right=Vector3.right*height*.72f;
                var top=basePoint+Vector3.up*height*1.38f;
                int k=p.Count;
                p.Add(basePoint-right);p.Add(basePoint+right);p.Add(top+right);p.Add(top-right);
                float seed=-1-Repeat(basePoint.x*21.61f+basePoint.z*9.81f,19);
                uv.Add(new Vector3(0,0,seed));uv.Add(new Vector3(1,0,seed));
                uv.Add(new Vector3(1,1,seed));uv.Add(new Vector3(0,1,seed));
                indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            var lightPaint=Keep(new Material(Resources.Load<Shader>("HallLight")));
            CombatArt.Bind(lightPaint);
            lightPaint.SetTexture("_Conditions",Resources.Load<Texture2D>("CombatArt/Conditions"));
            Surface(Architecture,lightPaint,p,uv,indices);
        }

        public void Frame(float fraction) => requested=Clamp(fraction,.25f,.75f);

        public void Tick(float dt)
        {
            clock+=Clamp(dt,0,.1f);
            var pos=new Vector3(.31f*Sin(clock*.165f),2.13f+.052f*Sin(clock*.27f),-7+.29f*Cos(clock*.19f));
            focus=Lerp(focus,requested,1-Exp(-dt*4.7f));
            float x=2*(focus-.5f)*eye.aspect*Tan(.5f*eye.fieldOfView*Deg2Rad);
            float yaw=-Atan(x)*Rad2Deg-pos.x*2.22f;
            float pitch=6.36f+.13f*Sin(clock*.2f);
            eye.transform.localPosition=pos;
            eye.transform.localRotation=Quaternion.Euler(-pitch,yaw,0);
            pos.y*=-1;
            mirror.transform.localPosition=pos;
            mirror.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
            mirror.aspect=eye.aspect;
        }

        public void Dispose()
        {
            if(!root)return;
            root.gameObject.SetActive(false);
            mirror.targetTexture=null;
            reflection.Release();
            Object.Destroy(reflection);
            foreach(var obj in owned) if(obj) Object.Destroy(obj);
            Object.Destroy(root.gameObject);
        }
    }
}
