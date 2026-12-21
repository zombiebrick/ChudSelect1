using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace ChudSelect.Editor
{
    // Offline authoring only. The editable prefab is the runtime source of truth.
    [InitializeOnLoad]
    static class ZombieBrickParticles
    {
        const string Root="Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/FX/";
        const string Marker="Library/BrickFX.bake", Report="Library/BrickFX.result";
        static Material street,ink;
        static GameObject rig;
        static Transform layer;
        enum Art { Paw, Seal, Splash, Star, Sweep, Heart, Vortex, Debris }
        static ZombieBrickParticles()
        {
            if(File.Exists("Library/ChudTools/isolated"))EditorApplication.update+=Poll;
        }
        static double next;
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            next=EditorApplication.timeSinceStartup+1;
            if(!File.Exists(Marker)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            File.Delete(Marker);
            try{Bake();}catch(Exception ex){File.WriteAllText(Report,ex.ToString());Debug.LogException(ex);}
        }

        static Material Ink(string name,float cutoff)
        {
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+name+".png");
            if(!tex)throw new InvalidDataException(name);
            var path=Root+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.SetTexture("_BaseMap",tex);
            mat.SetColor("_BaseColor",new Color(1.38f,1.38f,1.38f,1));
            mat.SetFloat("_Cutoff",cutoff);
            mat.SetFloat("_Surface",1);mat.SetFloat("_AlphaClip",1);
            mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha",1);
            mat.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType","Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue=3004;
            EditorUtility.SetDirty(mat);
            return mat;
        }
        static void Group(string name)
        {
            layer=new GameObject(name).transform;
            layer.SetParent(rig.transform,false);
        }
        static readonly Color Pink=new Color(1,.23f,.65f),Gold=new Color(1,.77f,.21f),Mint=new Color(.2f,1,.84f);
        static readonly AnimationCurve Pop=new AnimationCurve(new Keyframe(0,.22f),new Keyframe(.14f,1),new Keyframe(.65f,.82f),new Keyframe(1,.02f));
        static readonly AnimationCurve Expand=AnimationCurve.EaseInOut(0,.27f,1,1);
        static readonly AnimationCurve Contract=AnimationCurve.EaseInOut(0,1,1,0);
        static readonly AnimationCurve Stamp=new AnimationCurve(new Keyframe(0,.82f),new Keyframe(.18f,1),new Keyframe(.78f,1),new Keyframe(1,.98f));
        static readonly AnimationCurve Kick=new AnimationCurve(new Keyframe(0,.45f),new Keyframe(.15f,1),
            new Keyframe(.49f,.73f),new Keyframe(.66f,.79f),new Keyframe(1,.02f));
        static readonly Color Lime=new Color(.69f,1,.22f);
        static ParticleSystem Stroke(string name,Art art,float y,float size,float life,int amount=1,float scatter=0,float speed=0,
            float delay=0,float spin=0,float travel=0,bool flat=false,bool loop=false,float rise=0,float gravity=0,Color? tint=null,AnimationCurve scale=null,float angle=0)
        {
            var go=new GameObject(name);
            go.transform.SetParent(layer,false);
            go.transform.localPosition=Vector3.up*y;
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false; main.loop=loop; main.duration=life+.01f;
            main.startLifetime=life; main.startDelay=delay; main.startSpeed=speed;
            main.startSize=amount==1?new ParticleSystem.MinMaxCurve(size):new ParticleSystem.MinMaxCurve(size*.5f,size);
            main.startColor=tint??Color.white;
            main.startRotation=amount>1?new ParticleSystem.MinMaxCurve(-1.1f,1.1f):new ParticleSystem.MinMaxCurve(angle*Mathf.Deg2Rad);
            main.gravityModifier=gravity;
            main.maxParticles=loop?32:amount;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var em=ps.emission;em.enabled=true;
            em.rateOverTime=loop?amount:0;
            if(!loop)em.SetBursts(new[]{new ParticleSystem.Burst(0,(short)amount)});
            var shape=ps.shape;shape.enabled=scatter>0||speed>0;
            if(shape.enabled)
            {
                shape.shapeType=gravity>0?ParticleSystemShapeType.Hemisphere:ParticleSystemShapeType.Sphere;
                shape.rotation=new Vector3(-90,0,0);shape.radius=Mathf.Max(scatter,.01f);
                shape.radiusThickness=loop?.16f:.7f;
            }
            if(travel!=0 || rise!=0)
            {
                var v=ps.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.Local;
                v.x=0; v.y=rise;v.z=travel;
            }
            if(spin!=0){var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=spin;}
            var anim=ps.textureSheetAnimation;anim.enabled=true;anim.numTilesX=2;anim.numTilesY=2;
            anim.frameOverTime=(((int)art%4)+.12f)/4;
            var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1,scale??Pop);
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.84f,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(1,.66f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            var draw=ps.GetComponent<ParticleSystemRenderer>();
            draw.renderMode=flat?ParticleSystemRenderMode.HorizontalBillboard:ParticleSystemRenderMode.Billboard;
            draw.sharedMaterial=(int)art<4?street:ink;
            draw.shadowCastingMode=ShadowCastingMode.Off;draw.receiveShadows=false;
            draw.maxParticleSize=flat?2:art==Art.Paw?.41f:art==Art.Sweep?.62f:.84f;
            return ps;
        }
        // Ring-shaped bursts in the hero's local horizontal plane. Each stroke
        // retains its authored atlas frame, lift and spin over its whole flight.
        static void Orbit(ParticleSystem ps,float radius,float radialSpeed,float turn)
        {
            var shape=ps.shape;
            shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Circle;
            shape.rotation=new Vector3(-90,0,0);
            shape.radius=radius;
            shape.radiusThickness=.07f;
            shape.arcMode=ParticleSystemShapeMultiModeValue.BurstSpread;
            var velocity=ps.velocityOverLifetime;
            velocity.enabled=true;
            velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.radial=radialSpeed;
            velocity.orbitalY=turn;
        }
        static void Wave(string name,bool echo)
        {
            Group(name);
            // A leading paw clears the hood in chase view. Its brushstroke and
            // two wing tips cross the extended 10 m landing line in 0.38 s.
            Stroke("Swat",Art.Paw,1.88f,2.68f,.38f,travel:26.3f,rise:1.04f,angle:echo?-26:6,scale:Kick);
            Stroke("Cut",Art.Sweep,1.14f,5.2f,.40f,travel:25,angle:echo?-14:14);
            Stroke("Spray",Art.Star,.87f,.54f,.41f,17,.3f,4.7f,travel:23,tint:echo?Mint:Pink);
            Stroke("Hearts",Art.Heart,1,.64f,.5f,8,.25f,3.1f,travel:18,rise:1.08f);
            Stroke("Cast print",Art.Seal,.12f,3.17f,.28f,flat:true,scale:Expand,spin:echo?-3:3);
            Stroke("Final flick",Art.Splash,1.16f,2.35f,.26f,delay:.296f,rise:1.5f,scale:Kick,
                tint:echo?Mint:Gold).transform.localPosition+=Vector3.forward*10;
            foreach(int side in new[]{-1,1})
            {
                var flank=Stroke(side<0?"Left arc":"Right arc",Art.Sweep,.24f,4.36f,.39f,travel:27,
                    angle:side*31,flat:true,scale:Expand,tint:echo?Mint:Color.white);
                flank.transform.localRotation=Quaternion.Euler(0,side*31,0);
            }
        }
        static void SecondLife()
        {
            Group("Collapse");
            // The heart drops into a shrinking spiral. Keep the body visible
            // through the centre as the torso opens and the mask comes off.
            Stroke("Last heartbeat",Art.Heart,1.83f,1.35f,.47f,spin:-2,rise:-2.9f,scale:Kick);
            Stroke("Broken seal",Art.Vortex,.12f,3.9f,.64f,spin:-8,flat:true,scale:Contract,tint:Pink);
            Stroke("Mortar fracture",Art.Debris,1.24f,.45f,.62f,12,.28f,3.05f,spin:8,gravity:1.95f);
            Orbit(Stroke("Lost wishes",Art.Star,.23f,.45f,.57f,11,delay:.13f,rise:1.5f,spin:-4,tint:Pink),1.74f,-2.7f,-.58f);
            Group("Revive");
            Stroke("Brine halo",Art.Seal,.16f,4.9f,.87f,flat:true,spin:2,scale:Expand);
            Stroke("Life ring",Art.Vortex,.25f,6.1f,.56f,flat:true,spin:-6,tint:Lime,scale:Expand);
            Stroke("Cork",Art.Splash,1.25f,3.61f,.32f,rise:2.7f,tint:Lime,scale:Kick);
            Stroke("Nine lives",Art.Paw,2.18f,1.53f,.77f,delay:.12f,rise:1.55f,angle:-14,scale:Kick);
            Orbit(Stroke("Mint fountains",Art.Star,.19f,.59f,.92f,16,rise:3.4f,spin:5,tint:Lime),.59f,1.38f,.47f);
            Orbit(Stroke("Second chance",Art.Heart,.33f,.54f,1.07f,9,delay:.13f,rise:2.48f,spin:-2),1.21f,.45f,-.51f);
            Stroke("Sugar",Art.Star,1.76f,.37f,1.17f,19,.48f,3.5f,.16f,spin:6,gravity:1.09f,tint:Gold);
        }
        static void Drop()
        {
            var path=Root+"PawDrop.anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=new AnimationClip{legacy=true,frameRate=60};AssetDatabase.CreateAsset(clip,path);}
            clip.ClearCurves();
            void Curve(string property,params float[] points)
            {
                var curve=new AnimationCurve();
                for(int i=0;i<points.Length;i+=2)curve.AddKey(points[i],points[i+1]);
                clip.SetCurve("",typeof(Transform),property,curve);
            }
            Curve("localPosition.y",0,3.1f,.2f,4.24f,.4f,4.16f,.48f,4.42f,.62f,2.78f,.7f,.4f);
            foreach(string axis in new[]{"x","y","z"})
                Curve("localScale."+axis,0,.02f,.17f,5.53f,.28f,5.1f,.53f,5.3f,.7f,5.42f);
            Curve("localEulerAnglesRaw.x",0,4,.46f,15,.68f,90,.7f,90);
            Curve("localEulerAnglesRaw.y",0,180,.7f,180);
            Curve("localEulerAnglesRaw.z",0,-25,.21f,16,.43f,9,.7f,0);
            EditorUtility.SetDirty(clip);
        }
        [MenuItem("Chud Select/Tools/Bake Zombie Brick particle show")]
        static void Bake()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play first.");
            street=Ink("StreetMagic",.46f);ink=Ink("Arcana",.04f);
            Drop();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                rig=new GameObject("StreetShow");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rig,scene);
                Wave("Nya",false);Wave("Echo",true);
                Group("Brine");
                Stroke("Jar pop",Art.Splash,1.55f,2.55f,.37f,delay:.07f,tint:new Color(.66f,1,.38f));
                foreach(int side in new[]{-1,1})
                {
                    var spritz=Stroke(side<0?"Left fizz":"Right fizz",Art.Star,1.18f,.35f,.61f,
                        6,.22f,.87f,.06f,5,rise:1.95f,tint:new Color(.64f,1,.22f));
                    spritz.transform.localPosition+=Vector3.right*(side*.88f);
                }
                Stroke("Lime",Art.Star,1.42f,.45f,.68f,24,.38f,2.64f,.1f,3,rise:.7f,tint:Gold);
                Stroke("Fizz",Art.Vortex,.1f,3.5f,.57f,spin:-7,flat:true,scale:Expand);
                Orbit(Stroke("Sour ribbons",Art.Sweep,.56f,.63f,.65f,7,rise:2.9f,spin:3,tint:Mint),1.24f,-.43f,1.15f);
                Stroke("Candy crown",Art.Heart,2.21f,.98f,.62f,delay:.26f,rise:1.29f,angle:14,scale:Kick);
                Group("Buff");
                Stroke("Effervescence",Art.Star,1,.23f,.86f,12,.97f,.24f,loop:true,rise:1.1f,tint:new Color(.78f,1,.24f));
                Group("Recall");
                Stroke("Undertow",Art.Vortex,.09f,5.7f,.45f,spin:9,flat:true,scale:Contract);
                Stroke("Seal",Art.Vortex,1.08f,2.9f,.42f,spin:-8,scale:Contract);
                Stroke("Snap",Art.Star,1.22f,.31f,.4f,16,.65f,2,.36f,tint:Mint);
                Orbit(Stroke("Thread the mural",Art.Heart,.2f,.45f,.39f,10,rise:2.7f,spin:-4),3.1f,-7.65f,.42f);
                Stroke("Latch",Art.Seal,.12f,3.15f,.34f,delay:.39f,spin:2,flat:true,scale:Expand);
                Stroke("Last stitch",Art.Star,2.42f,.84f,.41f,delay:.4f,rise:1.26f,spin:4,tint:Gold);
                Group("Warning");
                Stroke("Pavement",Art.Seal,.08f,8.25f,.83f,flat:true,scale:Stamp);
                Stroke("Countdown",Art.Vortex,.12f,8.15f,.69f,spin:-5,flat:true,scale:Contract);
                Stroke("Rising sparks",Art.Heart,.38f,.51f,.69f,12,2.54f,.4f,rise:2);
                Group("Channel");
                Stroke("Draw",Art.Vortex,.13f,3.18f,.69f,spin:8,flat:true,scale:Contract,tint:Pink);
                Stroke("Overhead",Art.Paw,2.36f,.69f,.67f,angle:-12,rise:.63f);
                Stroke("Echo ring",Art.Vortex,.13f,3.19f,.29f,spin:-7,flat:true,scale:Expand,delay:.68f);
                Stroke("Kickback",Art.Heart,.28f,.32f,.42f,9,.72f,1.51f,.68f,spin:4,rise:1.9f);
                Group("Crash");
                // A vertical ink burst reads even edge-on to the ground decal.
                var punch=new AnimationCurve(new Keyframe(0,.62f),new Keyframe(.19f,1),
                    new Keyframe(.55f,.88f),new Keyframe(1,.01f));
                Stroke("Pressure ring",Art.Vortex,.33f,9,.59f,spin:4,flat:true,scale:Expand,tint:Pink);
                Stroke("Scorch",Art.Paw,.18f,5.2f,1.04f,flat:true,scale:Stamp);
                Stroke("Ink bloom",Art.Splash,1.58f,5.64f,.34f,rise:1.72f,scale:punch);
                Stroke("Rebound",Art.Paw,1.92f,2.52f,.42f,delay:.052f,rise:2.17f,angle:-13);
                Stroke("Clay chips",Art.Debris,.48f,.82f,.89f,21,1.49f,6.3f,spin:8,gravity:1.98f);
                Stroke("Flash",Art.Star,1.26f,.83f,.62f,25,1.8f,4.14f,tint:Gold,rise:1.3f);
                Stroke("Aftershock",Art.Heart,.89f,.84f,.82f,11,1.73f,3.8f,.09f,rise:2.1f);
                Orbit(Stroke("Toe prints",Art.Paw,.21f,.88f,.46f,6,delay:.14f,flat:true),2.36f,1.84f,.09f);
                Group("Throw");
                Stroke("Chips",Art.Debris,0,.29f,.34f,6,.14f,1.5f,spin:10,gravity:1.3f);
                Stroke("Gleam",Art.Star,0,1.07f,.18f,tint:Mint);
                Stroke("Rip",Art.Sweep,.05f,1.49f,.21f,travel:4.4f,angle:-21,spin:3);
                Stroke("Paint drops",Art.Heart,0,.31f,.39f,5,.09f,2.06f,rise:.81f);
                Group("Hit");
                Stroke("Crack",Art.Splash,0,1.94f,.24f,scale:Kick);
                Stroke("Fragments",Art.Debris,0,.41f,.48f,8,.25f,3.4f,spin:-8,gravity:1.7f);
                Stroke("Paw autograph",Art.Paw,.35f,.96f,.31f,delay:.055f,angle:18,rise:1.35f);
                Stroke("Paint stars",Art.Star,.15f,.32f,.36f,8,.15f,4.11f,spin:5,tint:Gold);
                Group("Heavy");
                Stroke("Fracture",Art.Vortex,0,2.35f,.34f,scale:Expand,spin:8);
                Orbit(Stroke("Daze",Art.Star,.78f,.62f,.47f,7,rise:.97f,tint:Gold),.57f,.39f,1.55f);
                Stroke("Triple stamp",Art.Seal,0,2.86f,.33f,scale:Expand,spin:-4);
                Group("Scratch");
                Stroke("Claw",Art.Sweep,1.18f,1.48f,.21f,travel:8.5f,angle:-28);
                Group("Mortar");
                Stroke("Suspended magic",Art.Star,1.12f,.16f,1,6,.74f,0,loop:true,rise:.36f,tint:Mint);
                Group("Trail");
                var trail=Stroke("Stardust",Art.Star,0,.43f,.21f,118,.05f,.6f,loop:true,tint:Mint);
                var main=trail.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
                var scraps=Stroke("Flying hearts",Art.Heart,0,.34f,.29f,41,.07f,.81f,spin:3,loop:true);
                var hearts=scraps.main;hearts.simulationSpace=ParticleSystemSimulationSpace.World;
                SecondLife();
                if(!PrefabUtility.SaveAsPrefabAsset(rig,Root+"StreetShow.prefab"))throw new IOException("Could not write StreetShow");
                AssetDatabase.SaveAssets();
                File.WriteAllText(Report,"PASS "+rig.transform.childCount+" groups, "+rig.GetComponentsInChildren<ParticleSystem>().Length+" particle systems");
            }
            finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
