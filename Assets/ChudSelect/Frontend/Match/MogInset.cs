using UnityEngine;
using static UnityEngine.Mathf;
using K=ChudSelect.Champions.Crickykaiser;

namespace ChudSelect.Frontend
{
    // A second pose on portrait layer 30. Never move the match rig or the player camera.
    internal sealed class MogInset : System.IDisposable
    {
        readonly GameObject stage,screen;
        readonly Camera camera;
        readonly RenderTexture portrait;
        readonly K.IronMotion rig;
        readonly K.KaiserController kit=new K.KaiserController();
        readonly K.MogStyle style;
        readonly Transform chin;
        readonly Material metal,veil;
        readonly Mesh quad;
        readonly TextMesh caption;
        public MogInset(Camera lens)
        {
            stage=new GameObject("Crick • Mog close-up");
            stage.transform.position=new Vector3(512,-128,512);
            metal=new Material(Resources.Load<Shader>("Kaiser/Regalia"));
            metal.SetColor("_Tint",new Color(1,1,1,0));
            metal.SetFloat("_Portrait",1);
            metal.SetTexture("_Forge",Resources.Load<Texture2D>("Kaiser/RoyalPatina"));
            rig=new K.IronMotion(stage.transform,"Kaiser/RoyalWarden",metal);
            style=new K.MogStyle(rig.Root);
            foreach(var item in rig.Root.GetComponentsInChildren<Transform>(true))
            {
                item.gameObject.layer=30;
                if(item.name=="Helm")chin=item;
            }
            camera=new GameObject("Mog • insert lens").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform,false);
            portrait=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            portrait.Create();
            camera.targetTexture=portrait;
            camera.depth=lens.depth-5;
            camera.orthographic=true;camera.nearClipPlane=.03f;camera.farClipPlane=14;
            camera.useOcclusionCulling=false;camera.allowHDR=false;
            camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            caption=new GameObject("Mog • readout"){layer=30}.AddComponent<TextMesh>();
            caption.transform.SetParent(camera.transform,false);
            caption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.GetComponent<Renderer>().sharedMaterial=caption.font.material;
            caption.fontStyle=FontStyle.BoldAndItalic;caption.fontSize=56;
            caption.anchor=TextAnchor.MiddleCenter;
            caption.alignment=TextAlignment.Center;
            screen=new GameObject("Mog • transparent inset");
            screen.transform.SetParent(lens.transform,false);
            screen.transform.localPosition=Vector3.forward*2;
            veil=new Material(Resources.Load<Shader>("MogInset")){mainTexture=portrait};
            quad=new Mesh{name="Mog • vignette"};
            veil.SetTexture("_Parish",Resources.Load<Texture2D>("CombatArt/Parish"));
            veil.SetTexture("_Rails",Resources.Load<Texture2D>("MogReliquary"));
            CombatArt.Bind(veil);
            // Three separate clipped regions, no full-screen transparent overdraw.
            var vertices=new Vector3[12];
            var uv=new Vector2[12];
            int[] triangles=new int[18];
            for(int j=0;j<3;j++)
            {
                int n=j*4;
                for(int k=0;k<4;k++)
                {
                    uv[n+k]=new Vector2(k==1 || k==2?1:0,k>=2?1:0);
                    vertices[n+k]=new Vector3(uv[n+k].x,uv[n+k].y,j-1);
                }
                int t=j*6;
                triangles[t]=triangles[t+3]=n;
                triangles[t+1]=n+1;
                triangles[t+2]=triangles[t+4]=n+2;
                triangles[t+5]=n+3;
            }
            quad.vertices=vertices;quad.uv=uv;quad.triangles=triangles;
            quad.bounds=new Bounds(Vector3.zero,Vector3.one*6);
            screen.AddComponent<MeshFilter>().sharedMesh=quad;
            var renderer=screen.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=veil;
        }

        static float Ramp(float start,float end,float t)=>SmoothStep(0,1,InverseLerp(start,end,t));

        // Yaw, pitch, orthographic half height, and offset below the face.
        static readonly Vector4[] Shots={
            new Vector4(-39,7,1.22f,.31f),
            new Vector4(0,-4,.65f,.05f),
            new Vector4(81,4,.56f,.06f),
            new Vector4(-24,76,2.32f,1.39f),
            new Vector4(31,-9,.9f,.17f),
            new Vector4(-38,25,.65f,.035f),
            new Vector4(36,18,.92f,.26f),
            new Vector4(-14,2,.47f,.015f),
            new Vector4(0,-9,1.02f,.26f)
        };

        float drinkFrame=-1;
        bool followingSip;

        public void Sample(BattlePlayer p,float delta)
        {
            // A cut releases the world prop. Finish the original take on the portrait rig.
            if(p.Hp<=0 || p.FlexTicks>0)drinkFrame=-1;
            else if(p.Sipping)drinkFrame=p.SipFrame;
            else if(drinkFrame>=0)
            {
                bool cut=p.MaceFrame>=0 && (p.MaceSwing==1 || p.MaceSwing==2);
                if(followingSip && !cut)drinkFrame=-1;
                else drinkFrame+=delta*60f;
                if(drinkFrame>=SharedBattle.WardEnd)drinkFrame=-1;
            }
            followingSip=p.Sipping;
            bool drinking=drinkFrame>=0;
            bool show=p.Hp>0 && (drinking || p.FlexTicks>0) && p.ClashTicks==0;
            if(stage.activeSelf!=show){stage.SetActive(show);screen.SetActive(show);}
            if(!show)return;
            int beat=drinking?0:SharedBattle.DropBeat(p);
            float age=drinking?0:SharedBattle.BeatAge(p);
            float elapsed=drinking?0:SharedBattle.DropSeconds(p);
            float pulse=beat==0?0:Exp(-age*12);
            float fill=beat==0?0:(beat-1+Ramp(0,.12f,age))/8;
            metal.SetFloat("_Fire",.31f*pulse+.05f*fill);
            veil.SetVector("_Drop",new Vector4(drinking?0:1,fill,pulse,elapsed));
            float u=drinking?drinkFrame/SharedBattle.WardEnd:1-p.FlexTicks/(float)SharedBattle.FlexDuration;
            float jaw=drinking?SmoothStep(0,1,InverseLerp(.72f,.83f,u)):SmoothStep(0,1,InverseLerp(.08f,.45f,u));
            rig.Sip=drinking?u:-1;rig.Flex=drinking?-1:u;rig.Divine=p.Divine;
            rig.Pose(stage.transform.position,Vector3.forward,1,Time.time,Vector3.zero,kit,-1,K.Cue.Swing,1);
            style.Sample(rig.Sip,rig.Flex,p.Divine,rig.CanCenter,rig.CanRotation);
            metal.SetMatrix("_HeadSpace",rig.HeadSpace);
            Vector3 face=chin.position+Vector3.up*.10f;
            float angle=drinking?Lerp(4,37,u):Lerp(-57,26,u);
            var toward=Quaternion.Euler(0,angle,0)*Vector3.forward;
            Vector3 aim=face;
            if(drinking)aim+=Vector3.ClampMagnitude(rig.CanCenter-face,1.26f)*.34f;
            float size=drinking?Lerp(1.17f,.90f,jaw):Lerp(1.26f,.69f,jaw);
            float elevation=Lerp(.5f,-1,jaw);
            if(drinking)
            {
                // Follow the label normal while the palm is low. Release the camera
                // before the can tips, then follow the fist through compression.
                float display=Ramp(.052f,.13f,u)*(1-Ramp(.318f,.405f,u));
                float squeeze=Ramp(.683f,.754f,u)*(1-Ramp(.93f,.99f,u));
                float close=Max(display,squeeze);
                float pop=Ramp(.154f,.202f,u)*(1-Ramp(.222f,.261f,u));
                float dent=Ramp(.821f,.864f,u);
                float kick=Exp(-Max(0,u-.86f)*37)*Sin(Max(0,u-.86f)*118);
                Vector3 axis=rig.CanRotation*Vector3.forward;
                var upright=rig.CanRotation*Vector3.up;
                toward=Vector3.Slerp(toward,axis,close);
                elevation=Lerp(elevation,.52f+1.63f*pop+.53f*dent,close);
                aim=Vector3.Lerp(aim,rig.CanCenter+upright*(.025f+.044f*dent+.016f*kick),close);
                size=Lerp(size,.36f+.06f*pop-.052f*dent+.022f*kick,close);
            }
            float bank=0;
            if(!drinking)
            {
                var shot=Shots[beat];
                float dir=beat%2==0?1:-1;
                float sweep=beat==0?Ramp(0,2.20f,age):Ramp(0,beat==8?.95f:.44f,age);
                float pan=shot.x+(beat==0?38:dir*9)*sweep;
                float tilt=shot.y+3*sweep;
                toward=Quaternion.Euler(-tilt,pan,0)*Vector3.forward;
                aim-=Vector3.up*shot.w;
                size=shot.z*(1-.105f*pulse-(beat==0?.36f:beat==8?-.28f:.12f)*sweep);
                bank=dir*(beat==3?14-20*sweep:3*pulse);
                elevation=0;
            }
            camera.orthographicSize=size;
            var eye=aim+toward*6+Vector3.up*elevation;
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye)*Quaternion.AngleAxis(bank,Vector3.forward));
            caption.text=drinking?(u<.76f?"MONSTER SHIELD":"SHIELD  "+CeilToInt(p.Shield)):"DIVINE MOG";
            caption.color=drinking?new Color(.57f,.95f,1):new Color(1,.82f,.41f);
            caption.transform.localPosition=new Vector3(0,-size*(drinking?.76f:.64f),.6f);
            caption.transform.localScale=Vector3.one*(size*.0195f*(1+(drinking?.14f*Exp(-Abs(u-.78f)*23):.12f*pulse)));
            veil.SetFloat("_Fade",SmoothStep(0,1,Min(u*12,(1-u)*13)));
            veil.SetFloat("_Beat",jaw);
        }
        public void Dispose()
        {
            style.Dispose();rig.Release();
            if(camera)camera.targetTexture=null;
            if(portrait)portrait.Release();
            Object.Destroy(screen);Object.Destroy(stage);Object.Destroy(quad);
            Object.Destroy(metal);Object.Destroy(veil);Object.Destroy(portrait);
        }
    }
}
