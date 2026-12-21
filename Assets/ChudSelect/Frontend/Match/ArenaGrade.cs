using UnityEngine;
using Ritual=ChudSelect.Champions.Broccosloan.HeartwoodSolo;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChudSelect.Frontend
{
    // Each playable mode uses the same training camera. Keep the Quay's sky,
    // sun, mist pass and base colour curves underneath one temporary match grade.
    [DefaultExecutionOrder(1100)]
    [DisallowMultipleComponent]
    public sealed partial class ArenaGrade : MonoBehaviour
    {
        const int MatchLayer=25, HarbourLayer=HarbourLook.LookLayer;
        public const int FirstClear=6, ClearCount=4;
        LiftGammaGain lift;
        public int LookIndex=>look;
        public Color RimColour=>look switch {
            FirstClear+1=>new Color(.39f,.95f,1,.56f),
            FirstClear+2=>new Color(1,.81f,.46f,.55f),
            FirstClear+3=>new Color(.92f,.97f,1,.76f),
            _=>new Color(.63f,1,.88f,.46f)
        };
        UniversalAdditionalCameraData data;
        LayerMask priorLayers;
        bool priorPost;
        AntialiasingMode priorAA;
        Volume volume;
        VolumeProfile profile;
        Vignette edge;
        ColorAdjustments grade;
        Bloom glow;
        Camera lens;
        bool high;
        FilmGrain grain;
        ChromaticAberration fringe;
        WhiteBalance white;
        SplitToning split;
        float baseField,notice;
        bool cinematic;
        public string LookName=>Names[look];
        public void CycleLook()
        {
            ChangeRow(6,1);
            message="F7    /    "+LookName;
            notice=Time.unscaledTime+1.7f;
        }
        int look;
        // Contrast, saturation, temperature, tint, EV, bloom, vignette, scatter.
        // Trial bypasses the overlay to expose the original training profile.
        static readonly string[] Names={"Hearth","Sunbreak","Moonstone","Wildwood","Silver print","Ashfall","Daybreak","Verdigris","Ember","Ink","Trial"};
        static readonly float[,] Grades={
            {12,-5,-4,1,.13f,.39f,.21f,.61f},
            {18,12,23,6,.30f,.76f,.29f,.82f},
            {21,-27,-33,9,.01f,.69f,.34f,.77f},
            {9,23,-9,-24,.22f,.49f,.26f,.69f},
            {35,-100,0,0,.22f,.50f,.37f,.67f},
            {29,-42,17,16,-.08f,.84f,.38f,.53f},
            {4,-12,2,0,.20f,.14f,.10f,.46f},
            {11,-24,-26,-3,.13f,.22f,.16f,.57f},
            {8,4,18,5,.12f,.25f,.14f,.60f},
            {17,-55,-6,2,.25f,.08f,.12f,.38f}
        };
        static readonly Color[] Shadows={
            new Color(.43f,.494f,.56f),new Color(.45f,.41f,.51f),new Color(.31f,.445f,.66f),
            new Color(.33f,.55f,.51f),Color.gray,new Color(.38f,.31f,.36f),
            new Color(.47f,.50f,.54f),new Color(.32f,.52f,.59f),
            new Color(.43f,.44f,.55f),new Color(.44f,.47f,.52f)};
        static readonly Color[] Highlights={
            new Color(.57f,.52f,.45f),new Color(.72f,.54f,.38f),new Color(.49f,.56f,.64f),
            new Color(.61f,.61f,.38f),Color.gray,new Color(.79f,.42f,.25f),
            new Color(.54f,.52f,.48f),new Color(.55f,.56f,.51f),
            new Color(.67f,.52f,.39f),new Color(.56f,.53f,.50f)};
        public void SelectLook(int index)
        {

            if(glow)glow.threshold.value=.99f;
            look=Mathf.Clamp(index,0,Names.Length-1);
            volume.weight=look==Names.Length-1?0:1;
            if(volume.weight==0)return;
            lift.gamma.value=new Vector4(1,1,1,look<FirstClear?.025f:look==FirstClear+3?.14f:.105f);
            if(glow && look>=FirstClear)glow.threshold.value=1.3f;
            ApplyGrade(0,0,0,0);
            white.temperature.value=Grades[look,2];
            white.tint.value=Grades[look,3];
            split.shadows.value=Shadows[look];
            split.highlights.value=Highlights[look];
            if(glow)glow.scatter.value=Grades[look,7];
        }
        void OnGUI()
        {
            if(!FrontPrefs.MenuOpen && (PanelOpen || comparing || Inspecting || notice>Time.unscaledTime))DrawAppearance();
        }

        public static void Attach(GameObject owner, Camera lens, string champion=null,bool trial=false)
        {
            if(!owner || !lens || !UniversalRenderPipeline.asset || owner.GetComponent<ArenaGrade>())return;
            var cameraData=lens.GetUniversalAdditionalCameraData();
            if(cameraData.renderType!=CameraRenderType.Base)return;
            var grade=owner.AddComponent<ArenaGrade>();
            grade.lens=lens;
            grade.Setup(cameraData,lens.allowHDR && UniversalRenderPipeline.asset.supportsHDR);
            grade.BeginAppearance();
#if UNITY_EDITOR
            // Avoid a cyan placeholder frame while the editor compiles the first
            // ground and sky variants. Restore the editor preference after rendering.
            if(UnityEditor.ShaderUtil.allowAsyncCompilation)
            {
                grade.restoreAsync=true;
                UnityEditor.ShaderUtil.allowAsyncCompilation=false;
                grade.StartCoroutine(grade.FirstFrame());
            }
#endif
        }

        void Setup(UniversalAdditionalCameraData cameraData,bool hdr)
        {
            data=cameraData;
            priorLayers=data.volumeLayerMask;
            priorPost=data.renderPostProcessing;
            priorAA=data.antialiasing;
            // DanielHarbour.Start can run on either side of match creation.
            data.volumeLayerMask=priorLayers.value | (1<<HarbourLayer) | (1<<MatchLayer);
            data.renderPostProcessing=true;
            if(priorAA==AntialiasingMode.None && !priorPost)
                data.antialiasing=hdr ? AntialiasingMode.SubpixelMorphologicalAntiAliasing :
                    AntialiasingMode.FastApproximateAntialiasing;

            var anchor=new GameObject("Court • match look"){layer=MatchLayer};
            anchor.transform.SetParent(transform,false);
            volume=anchor.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=43;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name=anchor.name;
            volume.sharedProfile=profile;

            // Keep a little blue in shaded armour and warm the grasses and
            // lanterns without tinting the reticle or obscuring hostile outlines.
            high=hdr;
            grade=profile.Add<ColorAdjustments>();
            grade.contrast.Override(hdr?11:6);
            grade.saturation.Override(-6);
            grade.postExposure.Override(hdr?.11f:-.03f);
            white=profile.Add<WhiteBalance>();
            white.temperature.Override(0);white.tint.Override(0);
            split=profile.Add<SplitToning>();
            split.shadows.Override(new Color(.453f,.495f,.538f));
            split.highlights.Override(new Color(.552f,.512f,.458f));
            split.balance.Override(-9);
            lift=profile.Add<LiftGammaGain>();
            lift.gamma.Override(new Vector4(1,1,1,.025f));
            var tones=profile.Add<ShadowsMidtonesHighlights>();
            tones.shadows.Override(new Vector4(.953f,1,1.044f,0));
            tones.highlights.Override(new Vector4(1.04f,1,.942f,0));
            edge=profile.Add<Vignette>();
            edge.color.Override(new Color(.015f,.022f,.03f));
            edge.intensity.Override(.215f);
            edge.smoothness.Override(.48f);
            if(!hdr)return;
            fringe=profile.Add<ChromaticAberration>();
            fringe.intensity.Override(0);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            grain=profile.Add<FilmGrain>();
            grain.intensity.Override(.087f);
            grain.response.Override(.82f);
            glow=profile.Add<Bloom>();
            glow.threshold.Override(.99f);
            glow.intensity.Override(.33f);
            glow.scatter.Override(.61f);
            glow.highQualityFiltering.Override(high && !FrontPrefs.Lite);
            glow.maxIterations.Override(4);
        }

        // Only the local presentation camera publishes a ritual frame.
        LensDistortion compression;
        float tension,shock,attackField;
        bool changingField;
        int lastStrike=-1,impactStroke;

        // Sample the local presentation clock so a paused windup cannot fire the pulse.
        internal void SwordFeedback(Champions.Broccosloan.PickleCombat kit,BattlePlayer player)
        {
            bool active=kit!=null && player.Hp>0 && kit.Action==Champions.Broccosloan.ActionId.Blade;
            float dt=Time.unscaledDeltaTime;
            bool loading=active && kit.Combo==4 && kit.Wind>0;
            tension=Mathf.MoveTowards(tension,loading?1:0,dt*(loading?2.7f:9));
            shock=Mathf.Max(0,shock-dt*(impactStroke==4 || impactStroke==6?4.9f:6.6f));
            if(active && kit.Wind<=0 && lastStrike!=player.Cast)
            {
                lastStrike=player.Cast;
                impactStroke=kit.Combo;
                shock=1;
            }
            if(!FrontPrefs.Shake || player.Hp<=0)tension=shock=0;
            float pulse=shock*shock;
            bool large=impactStroke==4 || impactStroke==6;
            if((tension>0 || large && pulse>0) && !cinematic)
            {
                if(!changingField)attackField=lens.fieldOfView;
                changingField=true;
                lens.fieldOfView=attackField-4*tension+2*pulse;
            }
            else if(changingField){lens.fieldOfView=attackField;changingField=false;}
            if(large && pulse>0 && !FrontPrefs.Lite && profile)
            {
                compression??=profile.Add<LensDistortion>();
                var point=lens.WorldToViewportPoint(new Vector3(player.X,player.Y+.15f,player.Z)+
                    Quaternion.Euler(0,player.Yaw,0)*Vector3.forward*3);
                compression.center.Override(new Vector2(Mathf.Clamp01(point.x),Mathf.Clamp01(point.y)));
                compression.intensity.Override(-.13f*pulse);
            }
            else if(compression)compression.intensity.value=0;
            if(pulse<=0)return;
            float sign=impactStroke==2 || impactStroke>=5?-1:1;
            float roll=impactStroke==1?1:impactStroke==2?-.8f:.14f;
            float kick=pulse*(large?1:.36f)*Mathf.Cos((1-shock)*8);
            lens.transform.Rotate(sign*kick*1.12f,roll*kick*.53f,roll*kick*1.24f,Space.Self);
        }

        void LateUpdate()
        {
            if(!edge || !lens)return;
            float t=Ritual.RitualAge;
            float envelope=Ritual.RitualLens==lens && Ritual.RitualFrame==Time.frameCount?
                Mathf.SmoothStep(0,1,t/28)*(1-Mathf.SmoothStep(0,1,(t-193)/23)):0;
            float strike=envelope*(Mathf.Exp(-Mathf.Abs(t-55)*.33f)+.65f*Mathf.Exp(-Mathf.Abs(t-175)*.31f));
            float bloom=envelope*Mathf.Exp(-Mathf.Abs(t-197)*.084f);
            float hit=Ritual.ContactLens==lens && Ritual.ContactFrame==Time.frameCount?Ritual.ImpactStrength:0;
            hit=Mathf.Max(hit,shock*shock*(impactStroke==4 || impactStroke==6?1:.28f));
            if(hit>0 && FrontPrefs.Shake && shock<=0)
            {
                float impulse=hit*Mathf.Sin(hit*4.71f);
                lens.transform.Translate(.032f*Ritual.Side*impulse,.023f*impulse,.084f*hit,Space.Self);
                lens.transform.Rotate(-.38f*impulse,.2f*impulse*Ritual.Side,.38f*Ritual.Side*impulse,Space.Self);
            }
            if(envelope>0)
            {
                if(!cinematic)baseField=lens.fieldOfView;
                cinematic=true;
                lens.fieldOfView=Mathf.Lerp(baseField,43f-8.5f*Mathf.SmoothStep(0,1,(t-57)/14)*(1-Mathf.SmoothStep(0,1,(t-104)/21))-2.3f*strike+1.6f*bloom,envelope);
            }
            else if(cinematic){lens.fieldOfView=baseField;cinematic=false;}
            if(volume.weight==0)return;
            ApplyGrade(envelope,hit,bloom,strike);
        }

        void ApplyGrade(float envelope,float hit,float bloom,float strike)
        {
            bool clean=look>=FirstClear;
            edge.intensity.value=Mathf.Lerp(Grades[look,6],.419f,envelope)+.055f*hit;
            edge.smoothness.value=.48f+.23f*envelope;
            // Brief contrast cut on heavy contacts. Fall back to the exact chosen look.
            float snap=FrontPrefs.Lite?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.96f,shock));
            snap*=impactStroke==4 || impactStroke==6?1:.36f;
            grade.contrast.value=Grades[look,0]+(clean?8:31)*snap;
            grade.saturation.value=Mathf.Max(-100,Grades[look,1]-20*envelope+13*bloom+6*hit-46*snap);
            grade.postExposure.value=Grades[look,4]+.13f*hit-(high?0:.14f)-.26f*envelope+.6f*strike+.32f*bloom;
            if(high)
            {
                fringe.intensity.value=clean || FrontPrefs.Lite?0:.067f*strike+.029f*hit;
                glow.intensity.value=Grades[look,5]+.29f*hit+.23f*envelope+.49f*strike+.28f*bloom;
                grain.intensity.value=clean || FrontPrefs.Lite?0:(look==4?.29f:.087f)+.09f*envelope;
            }
        }

#if UNITY_EDITOR
        bool restoreAsync;
        System.Collections.IEnumerator FirstFrame()
        {
            yield return new WaitForEndOfFrame();
            RestoreCompilation();
        }
        void RestoreCompilation()
        {
            if(restoreAsync)UnityEditor.ShaderUtil.allowAsyncCompilation=true;
            restoreAsync=false;
        }
#endif
        void OnDisable()
        {
            EndAppearance();
#if UNITY_EDITOR
            RestoreCompilation();
#endif
            if(changingField && lens)lens.fieldOfView=attackField;
            if(cinematic && lens)lens.fieldOfView=baseField;
            if(data)
            {
                data.volumeLayerMask=priorLayers;
                data.renderPostProcessing=priorPost;
                data.antialiasing=priorAA;
            }
            if(volume)Destroy(volume.gameObject);
            if(!profile)return;
            foreach(var effect in profile.components)Destroy(effect);
            profile.components.Clear();
            Destroy(profile);
        }
    }
}
