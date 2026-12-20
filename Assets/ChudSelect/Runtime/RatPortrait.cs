using UnityEngine;
using System.Linq;

namespace ChudSelect
{
    // Separate portrait camera, active only for the C cue and its immediate result.
    sealed class RatPortrait
    {
        readonly Transform head, root;
        readonly float side;
        readonly Camera cam;
        readonly RenderTexture image;
        readonly Renderer[] subjects;
        readonly int[] previousLayers;
        readonly RenderTexture cutout;
        readonly Material feather;
        const int PortraitLayer=30;
        float next;
        public RatPortrait(Animator model)
        {
            root=model.transform.parent;
            // Called after prop setup, before spawning world-space effects.
            subjects=root.GetComponentsInChildren<Renderer>(true);
            previousLayers=subjects.Select(r=>r.gameObject.layer).ToArray();
            foreach(var subject in subjects) subject.gameObject.layer=PortraitLayer;
            var bones=model.GetComponentsInChildren<Transform>();
            head=bones.First(b=>b.name=="Head");
            side=Mathf.Sign(Vector3.Dot(root.right,bones.First(b=>b.name=="SocketPalmR").position-bones.First(b=>b.name=="SocketPalmL").position));
            cam=new GameObject("Light • portrait camera").AddComponent<Camera>();
            cam.enabled=false;
            cam.transform.SetParent(root,false);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.cullingMask=1<<PortraitLayer;
            cam.backgroundColor=Color.clear;
            cam.allowHDR=false;
            cam.nearClipPlane=.05f;
            cam.farClipPlane=4.25f;
            cam.fieldOfView=42;
            image=new RenderTexture(1080,720,24,RenderTextureFormat.ARGB32);
            cutout=new RenderTexture(1080,720,0,RenderTextureFormat.ARGB32);
            feather=new Material(Resources.Load<Shader>("RatCutout"));
            cam.targetTexture=image;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Resolve;
        }
        public RenderTexture Image => cutout;
        void Resolve(UnityEngine.Rendering.ScriptableRenderContext context,Camera rendered)
        {
            if(rendered==cam) Graphics.Blit(image,cutout,feather);
        }

        public void Sample(RatNicotine n,RatSmoke smoke)
        {
            cam.enabled=false;
            if(n.Drag+n.Exhale+n.Misfire<=0 || Time.time<next) return;
            next=Time.time+1/60f-.001f;
            float t=1.8f-n.Drag;
            float follow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.75f,t));
            float outwards=n.Drag>0?0:Mathf.SmoothStep(0,1,1-Mathf.Max(n.Exhale,n.Misfire));
            Vector3 box=smoke.PackFocus+Vector3.up*(.035f+.15f*Mathf.InverseLerp(.25f,.46f,t));
            Vector3 face=Vector3.Lerp(smoke.Lip,smoke.Tip,.29f)+Vector3.up*.05f;
            Vector3 target=Vector3.Lerp(Vector3.Lerp(box,face,follow),head.position+root.forward*.38f,outwards);
            float yaw=Mathf.Lerp(6,54,follow)-17*outwards;
            Vector3 axis=Quaternion.AngleAxis(side*yaw,Vector3.up)*root.forward;
            float d=Mathf.Lerp(.97f,1.96f,follow)+outwards*.79f;
            cam.transform.position=target+axis*d+Vector3.up*(.28f+.11f*(1-follow));
            cam.transform.LookAt(target);
            cam.enabled=true;
        }
        public void Dispose()
        {
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=Resolve;
            for(int i=0;i<subjects.Length;i++) if(subjects[i]) subjects[i].gameObject.layer=previousLayers[i];
            Object.Destroy(feather);
            cutout.Release();
            Object.Destroy(cutout);
            cam.targetTexture=null;
            Object.Destroy(cam.gameObject);
            image.Release();
            Object.Destroy(image);
        }
    }
}


