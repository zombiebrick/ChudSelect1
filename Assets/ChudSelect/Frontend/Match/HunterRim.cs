using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace ChudSelect.Frontend
{
    // Reuse the live rig. The nearest visible skin wins over any hidden skin
    // in the same pixel, so arms and clothing don't outline each other.
    sealed class HunterRim : ScriptableRenderPass
    {
        readonly Camera lens;
        readonly Material material;
        readonly List<SkinnedMeshRenderer> skins=new List<SkinnedMeshRenderer>();
        RTHandle mask;
        Transform body;
        bool active;
        static readonly int Shape=Shader.PropertyToID("_HunterMask");

        readonly ArenaGrade grade;
        public HunterRim(Camera lens,ArenaGrade grade)
        {
            this.lens=lens;
            this.grade=grade;
            var shader=Resources.Load<Shader>("Titan/HunterRim");
            if(!shader || !shader.isSupported ||
                !SystemInfo.IsFormatSupported(GraphicsFormat.R8G8_UNorm,FormatUsage.Blend))return;
            material=CoreUtils.CreateEngineMaterial(shader);
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Depth);
            RenderPipelineManager.beginCameraRendering+=Schedule;
        }

        public void Follow(Transform hero,SharedBattle game)
        {
            body=hero;
            active=game.Me.Hp>0 && game.Winner<0 && !game.Catching && !game.EnteringCourt &&
                (!game.Titan || game.HuntTick>=112 && !game.MutationCinematic);
        }

        void Schedule(ScriptableRenderContext context,Camera camera)
        {
            if(!active || camera!=lens || !body || camera.stereoEnabled ||
               !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))return;
            if(grade)material.SetColor("_RimTint",grade.RimColour);
            body.GetComponentsInChildren(false,skins);
            if(skins.Count>0 && data.scriptableRenderer is UniversalRenderer renderer)renderer.EnqueuePass(this);
        }

        public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data)
        {
            var desc=data.cameraData.cameraTargetDescriptor;
            float scale=Mathf.Min(1f,2560f/desc.width);
            desc.width=Mathf.Max(1,Mathf.RoundToInt(desc.width*scale));
            desc.height=Mathf.Max(1,Mathf.RoundToInt(desc.height*scale));
            desc.graphicsFormat=GraphicsFormat.R8G8_UNorm;
            desc.depthBufferBits=0;
            desc.msaaSamples=1;
            desc.bindMS=desc.useMipMap=desc.autoGenerateMips=desc.useDynamicScale=false;
            RenderingUtils.ReAllocateIfNeeded(ref mask,desc,FilterMode.Bilinear,TextureWrapMode.Clamp,name:"Hunter visibility");
            material.SetTexture(Shape,mask.rt);
        }

        public override void Execute(ScriptableRenderContext context,ref RenderingData data)
        {
            var cmd=CommandBufferPool.Get("Hunter through broken ground");
            try
            {
                CoreUtils.SetRenderTarget(cmd,mask,ClearFlag.Color,Color.clear);
                foreach(var skin in skins)
                {
                    if(!skin || !skin.enabled || !skin.sharedMesh || skin.forceRenderingOff ||
                       (lens.cullingMask & (1<<skin.gameObject.layer))==0)continue;
                    for(int i=0;i<skin.sharedMesh.subMeshCount;i++)cmd.DrawRenderer(skin,material,i,0);
                }
                CoreUtils.SetRenderTarget(cmd,data.cameraData.renderer.cameraColorTargetHandle,ClearFlag.None);
                cmd.DrawProcedural(Matrix4x4.identity,material,1,MeshTopology.Triangles,3);
                context.ExecuteCommandBuffer(cmd);
            }
            finally { CommandBufferPool.Release(cmd); }
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=Schedule;
            mask?.Release();
            CoreUtils.Destroy(material);
        }
    }
}
