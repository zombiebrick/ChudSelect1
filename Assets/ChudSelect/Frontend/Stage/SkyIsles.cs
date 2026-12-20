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
    public sealed class SkyIsles : IDisposable
    {
        const int Architecture=27;
        readonly List<Object> owned=new List<Object>();
        readonly Transform root;
        readonly Camera eye;
        float clock;

        T Keep<T>(T o) where T:Object { owned.Add(o); return o; }

        public SkyIsles()
        {
            root=new GameObject("Saint Aurelia").transform;
            root.position=new Vector3(470,0,110);
            root.gameObject.layer=Architecture;
            eye=CameraNode();
            var stone=Keep(new Material(Resources.Load<Shader>("IslesLight")));
            foreach(var map in new[]{"Autumn","Fir","Patina","Relief"})
                stone.SetTexture("_"+map,Resources.Load<Texture2D>("DanielHarbour/"+map));
            var packed=Resources.Load<TextAsset>("SkyIsles").bytes;
            using(var r=new BinaryReader(new GZipStream(new MemoryStream(packed),CompressionMode.Decompress)))
            {
                int count=r.ReadInt32();
                for(int i=0;i<count;i++)
                {
                    int faces=r.ReadInt32();
                    r.ReadInt32(); // Object group flag
                    var pos=new List<Vector3>(faces*4);
                    var uv=new List<Vector3>(faces*4);
                    var ix=new List<int>(faces*6);
                    for(int j=0;j<faces;j++)
                    {
                        int n=r.ReadByte(),kind=r.ReadByte(),start=pos.Count;
                        for(int k=0;k<n;k++)
                        {
                            pos.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                            uv.Add(new Vector3(kind,k==1||k==2?1:0,k>=2?1:0));
                            if(k<2) continue;
                            ix.Add(start); ix.Add(start+k-1); ix.Add(start+k);
                        }
                    }
                    Surface(Architecture,stone,pos,uv,ix);
                }
            }
            Surface(Architecture,stone,new List<Vector3>{
                new Vector3(-270,-155,100),new Vector3(270,-155,100),
                new Vector3(270,155,100),new Vector3(-270,155,100)},
                new List<Vector3>{ Vector3.right*19,Vector3.right*19,Vector3.right*19,Vector3.right*19 },
                new List<int>{0,1,2,0,2,3});
            Spray();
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
            bloom.intensity.Override(.48f);
            bloom.scatter.Override(.79f);
            var vignette=Keep(profile.Add<Vignette>());
            vignette.intensity.Override(.32f);
            vignette.smoothness.Override(.48f);
            Keep(profile.Add<Tonemapping>()).mode.Override(TonemappingMode.Neutral);
            Tick(0);
        }

        Camera CameraNode()
        {
            var cam=new GameObject("Bells of the valley").AddComponent<Camera>();
            cam.transform.SetParent(root,false);
            cam.cullingMask=1<<Architecture;
            cam.depth=1;
            cam.nearClipPlane=.12f;
            cam.farClipPlane=199;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.038f,.08f,.135f);
            cam.fieldOfView=49;
            cam.allowHDR=true;
            cam.allowMSAA=false;
            var data=cam.GetUniversalAdditionalCameraData();
            data.renderShadows=false;
            data.volumeLayerMask=1<<Architecture;
            data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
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

        void Spray()
        {
            var p=new List<Vector3>();
            var uv=new List<Vector3>();
            var indices=new List<int>();
            var rng=new System.Random(773);
            float Rand()=>(float)rng.NextDouble();
            void Sprite(Vector3 center,float size,float kind)
            {
                int i=p.Count;
                p.Add(center+new Vector3(-size,-size));
                p.Add(center+new Vector3(size,-size));
                p.Add(center+new Vector3(size,size));
                p.Add(center+new Vector3(-size,size));
                uv.Add(new Vector3(-1,-1,kind)); uv.Add(new Vector3(1,-1,kind));
                uv.Add(new Vector3(1,1,kind)); uv.Add(new Vector3(-1,1,kind));
                indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Cascade(float x,float y,float z)
            {
                for(int i=0;i<88;i++)
                {
                    Sprite(new Vector3(x+Rand()*2.6f-1.3f,y,z-.61f*Rand()),.014f+.03f*Rand(),Rand());
                }
                for(int i=0;i<24;i++)
                {
                    Sprite(new Vector3(x+Rand()*4-2,y-7-Rand()*2,z-1.8f-Rand()),.61f+Rand()*2,1+Rand());
                }
            }
            Cascade(9.19f,.86f,12.66f);
            Cascade(-11.64f,-.68f,17.88f);
            Cascade(-17.7f,-.68f,17.71f);
            for(int i=0;i<156;i++)
                Sprite(new Vector3(Rand()*24-12,Rand()*12-4,Rand()*9),Rand()*.018f+.009f,2+Rand());
            var mistPaint=Keep(new Material(Resources.Load<Shader>("IslesMist")));
            CombatArt.Bind(mistPaint);
            Surface(Architecture,mistPaint,p,uv,indices);
        }

        public void Tick(float dt)
        {
            clock+=Clamp(dt,0,.099f);
            float settle=1-SmoothStep(0,1,clock/2.39f);
            float x=.69f*Sin(clock*.173f)-2.85f*settle;
            eye.transform.localPosition=new Vector3(x,3+.17f*Sin(clock*.33f)+1.51f*settle,-14.7f+.39f*Cos(clock*.21f)-4*settle);
            eye.transform.localRotation=Quaternion.Euler(7.1f+.22f*Sin(clock*.24f)+4.29f*settle,
                7.68f*settle-x*1.84f,-1.77f*settle);
            eye.fieldOfView=52.5f+5*settle;
        }

        public void Dispose()
        {
            if(!root) return;
            root.gameObject.SetActive(false);
            foreach(var o in owned) if(o) Object.Destroy(o);
            Object.Destroy(root.gameObject);
        }
    }
}
