using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Temporary per-camera look. No renderer asset, scene or quality settings are edited.
    sealed class HarbourLook
    {
        internal const int LookLayer=28;
        static readonly int CoatWind=Shader.PropertyToID("_CoatWind");
        static readonly int Ember=Shader.PropertyToID("_EmberLight");
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly SkinnedMeshRenderer skin;
        readonly Material stone;
        readonly UniversalAdditionalCameraData cameraData;
        readonly LayerMask oldMask;
        readonly AntialiasingMode oldAA;
        readonly bool oldPost, detailed;
        readonly Volume volume;
        readonly VolumeProfile profile;
        readonly Bloom bloom;
        readonly Vignette vignette;
        readonly FilmGrain grain;
        readonly WhiteBalance balance;
        readonly ColorAdjustments grade;
        readonly ChromaticAberration fringe;
        readonly DepthOfField focus;
        readonly MotionBlur blur;
        readonly LensDistortion lens;
        readonly Light sun;
        readonly Color oldColor;
        readonly Quaternion oldRotation;
        readonly float oldIntensity;
        float draw, surge;

        public HarbourLook(TrainingPlayer actor,Material deck,float east)
        {
            stone=deck;
            skin=actor.model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            cameraData=actor.view.GetUniversalAdditionalCameraData();
            oldMask=cameraData.volumeLayerMask;
            oldAA=cameraData.antialiasing;
            oldPost=cameraData.renderPostProcessing;
            detailed=UniversalRenderPipeline.asset && UniversalRenderPipeline.asset.supportsHDR;
            cameraData.volumeLayerMask=oldMask.value | 1<<LookLayer;
            cameraData.renderPostProcessing=true;
            cameraData.antialiasing=detailed ? AntialiasingMode.SubpixelMorphologicalAntiAliasing :
                AntialiasingMode.FastApproximateAntialiasing;
            var go=new GameObject("Quay • main camera grade"){layer=LookLayer};
            go.transform.SetParent(actor.view.transform,false);
            volume=go.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=42;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name="Cold salt / firelight";
            volume.sharedProfile=profile;

            profile.Add<Tonemapping>().mode.Override(detailed?TonemappingMode.ACES:TonemappingMode.Neutral);
            grade=profile.Add<ColorAdjustments>();
            grade.contrast.Override(8);
            grade.saturation.Override(-7);
            grade.postExposure.Override(.18f);
            balance=profile.Add<WhiteBalance>();
            balance.temperature.Override(-6);
            balance.tint.Override(2);
            var split=profile.Add<SplitToning>();
            split.shadows.Override(new Color(.455f,.50f,.535f));
            split.highlights.Override(new Color(.565f,.514f,.454f));
            split.balance.Override(-12);
            var tones=profile.Add<ShadowsMidtonesHighlights>();
            tones.shadows.Override(new Vector4(.974f,1,1.024f,.012f));
            tones.midtones.Override(new Vector4(1,1,.99f,.015f));
            tones.highlights.Override(new Vector4(1.03f,1,.971f,0));
            var mixer=profile.Add<ChannelMixer>();
            mixer.greenOutGreenIn.Override(97);
            mixer.greenOutBlueIn.Override(3);
            var lift=profile.Add<LiftGammaGain>();
            lift.gamma.Override(new Vector4(1,1,1,.026f));
            var curves=profile.Add<ColorCurves>();
            curves.master.overrideState=true;
            curves.master.value.AddKey(.27f,.257f);
            curves.master.value.AddKey(.68f,.696f);
            bloom=profile.Add<Bloom>();
            bloom.threshold.Override(detailed?1.03f:.84f);
            bloom.intensity.Override(.21f);
            bloom.scatter.Override(.58f);
            bloom.highQualityFiltering.Override(detailed);
            bloom.maxIterations.Override(detailed?5:3);
            vignette=profile.Add<Vignette>();
            vignette.intensity.Override(.16f);
            vignette.smoothness.Override(.44f);
            vignette.color.Override(new Color(.028f,.019f,.021f));
            grain=profile.Add<FilmGrain>();
            grain.intensity.Override(.105f);
            grain.response.Override(.78f);
            fringe=profile.Add<ChromaticAberration>();
            fringe.intensity.Override(0);
            lens=profile.Add<LensDistortion>();
            lens.intensity.Override(0);
            focus=profile.Add<DepthOfField>();
            focus.mode.Override(DepthOfFieldMode.Off);
            focus.gaussianStart.Override(18);
            focus.gaussianEnd.Override(43);
            focus.gaussianMaxRadius.Override(.68f);
            blur=profile.Add<MotionBlur>();
            blur.intensity.Override(0);
            blur.clamp.Override(.014f);
            sun=RenderSettings.sun;
            if(sun)
            {
                oldColor=sun.color;
                oldRotation=sun.transform.rotation;
                oldIntensity=sun.intensity;
                sun.transform.rotation=Quaternion.Euler(26,180+22*east,0);
                sun.color=new Color(1,.745f,.475f);
                sun.intensity=2.55f;
            }
        }

        public void Sample(RatCombat kit)
        {
            // The Quay stays loaded while the practice avatar is disabled.
            // Its last drag must not leave the shared camera blurred indefinitely.
            float flare=0;
            bool active=skin && skin.gameObject.activeInHierarchy;
            if(active)
            {
                var n=kit.N;
                float inhale=n.Drag>0?SmoothStep(0,1,(RatNicotine.LightDuration-n.Drag)/1.25f):0;
                flare=SmoothStep(0,1,n.Exhale)*(n.Perfect?1:.74f);
                float channel=n.Channel>0?SmoothStep(0,1,(2-n.Channel)/1.8f):0;
                float blend=1-Exp(-11*Time.deltaTime);
                draw=Lerp(draw,Max(inhale,Max(flare,channel)),blend);
                surge=Lerp(surge,Max(channel,Clamp01(n.Rush*.67f)),blend);
            }
            else draw=surge=0;
            vignette.intensity.value=.19f+.207f*draw+.045f*surge;
            vignette.smoothness.value=.45f+.16f*draw;
            balance.temperature.value=-6+17*draw+6*surge;
            grade.postExposure.value=(detailed?.05f:-.09f)+.14f*flare;
            grade.saturation.value=-1+8*draw+5*surge;
            bloom.intensity.value=(.31f+.32f*draw+.26f*flare+.10f*surge)*(detailed?1:.64f);
            grain.intensity.value=detailed?.105f+.085f*draw:0;
            fringe.intensity.value=detailed?.042f*flare+.024f*surge:0;
            lens.intensity.value=-.047f*draw;
            focus.mode.value=detailed && draw>.06f?DepthOfFieldMode.Gaussian:DepthOfFieldMode.Off;
            focus.gaussianEnd.value=Lerp(86,39,draw);
            blur.intensity.value=detailed && surge>.05f?.085f*surge:0;

            // Gait writes displacement first. Preserve its clock and the cigarette's light.
            if(!active)
            {
                stone.SetVector("_Fire",Vector4.zero);
                return;
            }
            skin.GetPropertyBlock(block);
            var flow=block.GetVector(CoatWind);
            float phase=Time.time*2.51f;
            float gust=.77f+.34f*Sin(phase)+.21f*Sin(3*phase+.7f);
            var breeze=new Vector3(gust,.42f*Sin(2*phase-.3f),.13f*Sin(2*phase));
            var wind=Vector3.ClampMagnitude((Vector3)flow+breeze,1.63f);
            block.SetVector(CoatWind,new Vector4(wind.x,wind.y,wind.z,flow.w));
            skin.SetPropertyBlock(block);
            stone.SetVector("_Fire",block.GetVector(Ember));
        }

        public void Dispose()
        {
            if(cameraData)
            {
                cameraData.volumeLayerMask=oldMask;
                cameraData.renderPostProcessing=oldPost;
                cameraData.antialiasing=oldAA;
            }
            if(sun)
            {
                sun.transform.rotation=oldRotation;
                sun.color=oldColor;
                sun.intensity=oldIntensity;
            }
            if(volume) Object.Destroy(volume.gameObject);
            foreach(var component in profile.components) Object.Destroy(component);
            profile.components.Clear();
            Object.Destroy(profile);
        }
    }
}
