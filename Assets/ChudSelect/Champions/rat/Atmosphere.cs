using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace ChudSelect
{
    // Instance lifetime belongs to the local training view. Nothing is added to the renderer asset.
    internal sealed class Atmosphere
    {
        readonly Camera view;
        readonly VeilPass pass;

        internal Atmosphere(Camera view)
        {
            this.view = view;
            var shader = Resources.Load<Shader>("DanielHarbour/Veil");
            if (!view || !shader || !shader.isSupported || SystemInfo.graphicsShaderLevel < 35 ||
                !SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, FormatUsage.Render)) return;
            pass = new VeilPass(CoreUtils.CreateEngineMaterial(shader));
            RenderPipelineManager.beginCameraRendering += Schedule;
        }

        void Schedule(ScriptableRenderContext context, Camera camera)
        {
            if (!view || camera != view || camera.cameraType != CameraType.Game || camera.orthographic ||
                camera.stereoEnabled || !camera.allowHDR || !UniversalRenderPipeline.asset ||
                !UniversalRenderPipeline.asset.supportsHDR || !UniversalRenderPipeline.asset.supportsMainLightShadows ||
                !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data) ||
                !data.renderPostProcessing || data.renderType != CameraRenderType.Base) return;
            if (data.scriptableRenderer is UniversalRenderer renderer) renderer.EnqueuePass(pass);
        }

        internal void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Schedule;
            pass?.Release();
        }

        sealed class VeilPass : ScriptableRenderPass
        {
            readonly Material material;
            RTHandle veil;
            static readonly int Scatter = Shader.PropertyToID("_CourtyardScatter");
            static readonly int Grid = Shader.PropertyToID("_CourtyardGrid");
            static readonly ProfilingSampler Marker = new ProfilingSampler("Fallow Court sunlight");

            internal VeilPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing - 1;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
            {
                var desc = data.cameraData.cameraTargetDescriptor;
                float scale = Mathf.Min(.25f, 960f / Mathf.Max(desc.width, desc.height));
                desc.width = Mathf.Max(1, Mathf.RoundToInt(desc.width * scale));
                desc.height = Mathf.Max(1, Mathf.RoundToInt(desc.height * scale));
                desc.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
                desc.bindMS = desc.useMipMap = desc.autoGenerateMips = desc.useDynamicScale = false;
                desc.memoryless = RenderTextureMemoryless.None;
                RenderingUtils.ReAllocateIfNeeded(ref veil, desc, FilterMode.Point, TextureWrapMode.Clamp,
                    name: "Fallow Court sunlight");
                material.SetVector(Grid, new Vector4(desc.width, desc.height, 1f / desc.width, 1f / desc.height));
                material.SetTexture(Scatter, veil.rt);
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData data)
            {
                if (!material || data.lightData.mainLightIndex < 0 || !data.shadowData.supportsMainLightShadows) return;
                var cmd = CommandBufferPool.Get();
                try
                {
                    using (new ProfilingScope(cmd, Marker))
                    {
                        CoreUtils.SetRenderTarget(cmd, veil, ClearFlag.None);
                        cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);
                        // Blend directly into the existing HDR target. Only the low-res field is sampled.
                        CoreUtils.SetRenderTarget(cmd, data.cameraData.renderer.cameraColorTargetHandle, ClearFlag.None);
                        cmd.DrawProcedural(Matrix4x4.identity, material, 1, MeshTopology.Triangles, 3);
                    }
                    context.ExecuteCommandBuffer(cmd);
                }
                finally { CommandBufferPool.Release(cmd); }
            }

            internal void Release()
            {
                veil?.Release();
                CoreUtils.Destroy(material);
            }
        }
    }
}
