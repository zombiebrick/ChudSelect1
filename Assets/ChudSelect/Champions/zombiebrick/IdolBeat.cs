using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChudSelect.Frontend
{
    // Time offsets relative to 01:14 of the supplied recording.
    internal sealed class IdolBeat : ScriptableRenderPass
    {
        static readonly float[] cues={.47f,.91f,1.24f,1.46f,1.98f,2.26f,2.61f,2.97f,
            3.75f,4.12f,4.46f,4.87f,5.37f,5.74f,6.14f,6.54f,7.18f,7.52f,7.89f,
            8.14f,8.56f,8.98f,9.31f,9.65f};
        public static float Pulse(float time)
        {
            if(time<0 || time>=10)return 0;
            float peak=0;
            foreach(float beat in cues)
            {
                float t=time-beat;
                if(t<-.055f)break;
                peak=Mathf.Max(peak,Mathf.Clamp01(t<0?1+t/.055f:1-t/.23f));
            }
            return peak*peak*(3-2*peak);
        }

        readonly Camera view;
        readonly BattlePlayer player;
        readonly Material material;
        RTHandle buffer;
        public IdolBeat(Camera camera,BattlePlayer hero)
        {
            view=camera;player=hero;
            material=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("ZombieBrick/FX/SugarRush"));
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Color);
            RenderPipelineManager.beginCameraRendering+=Queue;
        }
        void Queue(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=view || !material || player.Hp<=0 || (!player.Overdrive && player.PawTicks<=0))return;
            if(camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                data.scriptableRenderer.EnqueuePass(this);
        }
        public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data)
        {
            var desc=data.cameraData.cameraTargetDescriptor;
            desc.msaaSamples=1;desc.depthBufferBits=0;
            RenderingUtils.ReAllocateIfNeeded(ref buffer,desc,FilterMode.Bilinear,TextureWrapMode.Clamp,name:"Brick Chan chroma");
        }
        public override void Execute(ScriptableRenderContext context,ref RenderingData data)
        {
            float age=player.Overdrive?player.MusicAge:(BattlePlayer.PawDuration-player.PawTicks)/60f;
            float amount=player.Overdrive?Mathf.Clamp01((10-age)*2):.37f*Mathf.Clamp01(player.PawTicks/14f);
            float pulse=player.Overdrive?Pulse(age):.5f+.5f*Mathf.Cos(player.PawTicks*Mathf.PI/13);
            material.SetVector("_Cue",new Vector4(age,amount,pulse,FrontPrefs.Shake?1:0));
            var src=data.cameraData.renderer.cameraColorTargetHandle;
            var cmd=CommandBufferPool.Get("Brick Chan");
            Blitter.BlitCameraTexture(cmd,src,buffer,material,0);
            Blitter.BlitCameraTexture(cmd,buffer,src);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=Queue;
            buffer?.Release();CoreUtils.Destroy(material);
        }
    }
}
