using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Media;

namespace ChudSelect.Editor
{
    [InitializeOnLoad]
    static class TrainingCheck
    {
        const string Request = "Library/ChudSelect.test";
        const string Key = "ChudSelect.TestRunning";
        static TrainingPlayer player;
        static float start, peak;
        static bool jump, moved;
        static Quaternion first;
        static Transform bone;
        static Transform[] body;
        static Quaternion[] rest;
        static bool animated, turned;
        static int stage;
        static string report;
        static float since;
        static bool sweepCaptured,burrowShot,diveShot;
        static int lastSwing,previousDirection;
        static Transform tip;
        static Vector3 restingTip;
        static float drift;
        static int lightShot,airShot;
        static float maxBend,tipMin,tipMax,lowTip,highTip,earTravel;
        static Transform ear;
        static Quaternion restingEar;
        static bool openShot,flyShot,returnShot,idleShot;
        static bool hudCaptured;
        static bool packCaptured, rushCaptured, channelCaptured;
        static Transform paw, hips;
        static float minPaw,maxPaw,walkHeight;
        static Transform spineBase,spineEnd;
        static float minSpine,maxSpine,standingHeight,tipAngle;
        static Quaternion firstTip;
        static bool heard;
        static AudioSource[] sources;
        static int sprintShot;
        static MediaEncoder encoder;
        static int movieFrame,lastFrame,hudFrames;
        static bool capturingHud,withdrawalShot;

        static System.Collections.IEnumerator CaptureHud()
        {
            var end=new WaitForEndOfFrame();
            while(capturingHud)
            {
                yield return end;
                if(!capturingHud) yield break;
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    if(encoder==null)
                    {
                        encoder=new MediaEncoder("Library/DanielKit.mp4",new VideoTrackAttributes {
                            width=(uint)frame.width,height=(uint)frame.height,frameRate=new MediaRational(60),
                            includeAlpha=false,bitRateMode=VideoBitrateMode.High
                        });
                    }
                    encoder.AddFrame(frame);
                    hudFrames++;
                }
                finally { Object.Destroy(frame); }
            }
        }
        static float previousDelta;
        static readonly float[] mix=new float[512];
        static float mixPeak;
        static bool spoke;

        static TrainingCheck()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    File.Delete(Request);
                    if (!File.Exists(TrainingScene.Path)) TrainingScene.Build();
                    Run();
                }
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key,false)) return;
                if (state==PlayModeStateChange.EnteredPlayMode)
                {
                    player=Object.FindObjectOfType<TrainingPlayer>();
                    player.testMode=true;
                    bone=player.model.GetComponentsInChildren<Transform>().First(t=>t.name=="RatTail0");
                    first=bone.localRotation;
                    body=player.model.GetComponentInChildren<SkinnedMeshRenderer>().bones.Where(b=>!b.name.StartsWith("RatTail")).ToArray();
                    rest=body.Select(b=>b.localRotation).ToArray();
                    animated=turned=false;
                    jump=moved=false;
                    airShot=0;
                    withdrawalShot=capturingHud=false;
                    hudFrames=0;
                    maxBend=earTravel=0;
                    tipMin=lowTip=10;
                    tipMax=highTip=-10;
                    idleShot=openShot=flyShot=returnShot=false;
                    ear=body.First(b=>b.name=="EarL");
                    peak=0;
                    start=Time.time;
                    stage=0;
                    sweepCaptured=burrowShot=diveShot=false;
                    lastSwing=0;
                    previousDirection=-1;
                    hudCaptured=false;
                    packCaptured=rushCaptured=channelCaptured=false;
                    minPaw=10; maxPaw=0;
                    paw=body.First(b=>b.name=="RearLPaw");
                    hips=body.First(b=>b.name=="Body");
                    spineBase=body.First(b=>b.name=="Spine0");
                    spineEnd=body.First(b=>b.name=="Spine2");
                    minSpine=10; maxSpine=tipAngle=0;
                    heard=false;
                    spoke=false;
                    mixPeak=0;
                    sources=player.GetComponentsInChildren<AudioSource>();
                    sprintShot=0;
                    Debug.Log("Body path "+AnimationUtility.CalculateTransformPath(hips,player.model.transform)+" sample motion paths "+
                        string.Join(", ",AnimationUtility.GetCurveBindings(player.clips.First(c=>c.name.EndsWith("Scurry"))).Select(c=>c.path).Distinct().Take(5)));
                    drift=0;
                    tip=player.model.GetComponentsInChildren<Transform>().First(t=>t.name=="RatTail17");
                    firstTip=tip.localRotation;
                    EditorApplication.update+=Tick;
                }
                if (state==PlayModeStateChange.ExitingPlayMode)
                {
                    StopMovie();
                    EditorApplication.update-=Tick;
                    SessionState.EraseBool(Key);
                }
            };
        }

        [MenuItem("Chud Select/Test open training scene")]
        static void Run()
        {
            var scene=SceneManager.GetActiveScene();
            if (scene.path!=TrainingScene.Path || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!player || !Application.isPlaying) return;
            try { Exercise(); }
            catch(System.Exception e)
            {
                Debug.LogException(e);
                Finish("Training FAIL stage "+stage+" "+e);
            }
        }

        static void Finish(string result)
        {
            StopMovie();
            Debug.Log(result);
            File.WriteAllText("Library/ChudSelect.result",result);
            EditorApplication.update-=Tick;
            EditorApplication.ExitPlaymode();
        }
        static void StopMovie()
        {
            if(encoder==null && !capturingHud) return;
            capturingHud=false;
            Time.captureDeltaTime=previousDelta;
            if(encoder==null) return;
            encoder.Dispose();
            encoder=null;
        }

        static void Next()
        {
            stage++;
            since=Time.time;
        }
        static void Portrait(string name)
        {
            var cam=player.view;
            var tr=cam.transform;
            var p=tr.position;
            var r=tr.rotation;
            tr.position=player.transform.position+new Vector3(4,2.3f,3);
            tr.LookAt(player.transform.position+new Vector3(0,.75f,-.6f));
            Capture(cam,name);
            tr.SetPositionAndRotation(p,r);
        }
        static void Exercise()
        {
            heard|=sources.Any(s=>s && s.isPlaying);
            spoke|=sources.Any(s=>s && s.isPlaying && s.clip && s.clip.name.StartsWith("call_"));
            AudioListener.GetOutputData(mix,0);
            foreach(float sample in mix) mixPeak=Mathf.Max(mixPeak,Mathf.Abs(sample));
            tipAngle=Mathf.Max(tipAngle,Quaternion.Angle(firstTip,tip.localRotation));
            if(stage>0)
            {
                float elapsed=Time.time-since;
                var k=player.Kit;
                if(elapsed>6) throw new System.TimeoutException($"hp={k.Targets[0].Hp} marks={k.Cheese[0].Count} lit={k.N.Nicotine} Q={k.Q} E={k.E} C={k.N.C} R={k.N.R} position={k.Position}");
                switch(stage)
                {
                    case 1:
                        if(elapsed<.8f) { restingTip=tip.position; return; }
                        drift=Mathf.Max(drift,Vector3.Distance(tip.position,restingTip));
                        if(elapsed>4.25f && !capturingHud && File.Exists("Library/ChudSelect.hud"))
                        {
                            File.Delete("Library/ChudSelect.hud");
                            previousDelta=Time.captureDeltaTime;
                            Time.captureFramerate=60;
                            capturingHud=true;
                            player.StartCoroutine(CaptureHud());
                        }
                        if(elapsed>4.48f && !idleShot)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatHud.png");
                            idleShot=true;
                        }
                        if(elapsed<4.8f) return;
                        report+=" idleTipDrift="+drift.ToString("F3");
                        Portrait("Idle");
                        standingHeight=hips.position.y;
                        restingEar=ear.localRotation;
                        Side("Profile");
                        Neck("NeckIdle");
                        player.testAttack=true;
                        Next(); break;
                    case 2:
                        if(k.SwingIndex>lastSwing && player.SwingDirection>=0)
                        {
                            if(previousDirection==player.SwingDirection) throw new System.Exception("Repeated swing");
                            previousDirection=player.SwingDirection;
                            lastSwing=k.SwingIndex;
                        }
                        if(!sweepCaptured && k.Whip>.05f && k.Whip<.14f)
                        { Portrait("Auto"); ScreenCapture.CaptureScreenshot("Library/RatSlash.png"); sweepCaptured=true; }
                        if(k.Cheese[0].Count!=3 || k.Whip>.115f) return;
                        player.testAttack=false;
                        player.testMove=Vector2.up;
                        Next(); break;
                    case 3:
                        if(k.Position.y<1.3f || !k.CanChomp(0)) return;
                        player.testMove=Vector2.zero;
                        player.testCast=RatCombat.Skill.Chomp;
                        Next(); break;
                    case 4:
                        if(!openShot && k.Attack>0)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatTeeth.png");
                            openShot=true;
                        }
                        if(k.Detonated!=3 || k.LastDamage!=278 || k.Q<=0 || k.Attack>.155f) return;
                        ScreenCapture.CaptureScreenshot("Library/RatChomp.png");
                        Next(); break;
                    case 5:
                        if(k.Attack>0) return;
                        player.testCast=RatCombat.Skill.Light;
                        lightShot=0;
                        Next(); break;
                    case 6:
                        if(!flyShot && k.N.Drag>0 && k.N.Drag<1.72f)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatFlight.png");
                            flyShot=true;
                        }
                        if(k.N.Drag>0 && lightShot<5 && 1.8f-k.N.Drag>.16f+.17f*lightShot)
                            ScreenCapture.CaptureScreenshot("Library/RatLight"+lightShot+++".png");
                        if(k.N.Drag>1.10f) player.testMove=Vector2.right*.25f;
                        else player.testMove=Vector2.zero;
                        if(!packCaptured && k.N.Drag>0 && k.N.Drag<1.5f)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatPack.png");
                            packCaptured=true;
                        }
                        if(!hudCaptured && k.N.Drag>0 && k.N.Drag<.72f)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatTiming.png");
                            hudCaptured=true;
                        }
                        if(k.N.Drag<=0 || k.N.Drag>.49f) return;
                        player.testConfirm=true;
                        Next(); break;
                    case 7:
                        if(k.N.Nicotine==0 || !k.N.Perfect || k.N.Exhale>.22f) return;
                        if(!returnShot)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatReturn.png");
                            returnShot=true;
                        }
                        if(k.N.Exhale>.01f) return;
                        Portrait("Smoke");
                        player.testCast=RatCombat.Skill.Dive;
                        Next(); break;
                    case 8:
                        if(!diveShot && k.Plunge>0 && k.Plunge<.16f)
                        {
                            diveShot=true;
                            Side("Dive");
                        }
                        if(k.Targets[0].Bury<=0 || k.Targets[0].Bury>.91f) return;
                        Capture(player.view,"Erupt");
                        player.ResetTraining();
                        player.testCast=RatCombat.Skill.Rush;
                        Next(); break;
                    case 9:
                        if(!channelCaptured && k.N.Channel>0 && k.N.Channel<.94f)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatChannel.png");
                            channelCaptured=true;
                        }
                        if(k.N.Rush<=0) return;
                        if(k.N.Rush>9.74f) return;
                        if(!rushCaptured) { ScreenCapture.CaptureScreenshot("Library/RatRush.png"); rushCaptured=true; }
                        player.testCast=RatCombat.Skill.Dive;
                        Next(); break;
                    case 10:
                        if(k.LastDamage!=222 || k.Targets[0].Air==0) return;
                        report+=" AutoX3 QChomp=278 perfectLight=True bury=True rushContact=True";
                        player.ResetTraining();
                        player.testYaw=90;
                        player.testMove=Vector2.up;
                        Next(); break;
                    case 11:
                        if(elapsed<.25f) return;
                        minPaw=Mathf.Min(minPaw,paw.position.y);
                        maxPaw=Mathf.Max(maxPaw,paw.position.y);
                        if(elapsed<.84f) return;
                        walkHeight=hips.position.y;
                        Portrait("Walk");
                        player.testSprint=true;
                        Next(); break;
                    case 12:
                        if(elapsed<.16f) return;
                        var relative=player.transform.InverseTransformDirection(tip.position-bone.position);
                        tipMin=Mathf.Min(tipMin,relative.x);
                        tipMax=Mathf.Max(tipMax,relative.x);
                        lowTip=Mathf.Min(lowTip,relative.y);
                        highTip=Mathf.Max(highTip,relative.y);
                        earTravel=Mathf.Max(earTravel,Quaternion.Angle(ear.localRotation,restingEar));
                        float span=Vector3.Distance(spineBase.position,spineEnd.position);
                        minSpine=Mathf.Min(minSpine,span);
                        maxSpine=Mathf.Max(maxSpine,span);
                        if(sprintShot<5 && elapsed>.2f+sprintShot*.055f)
                            Side("Bound"+sprintShot++);
                        if(elapsed<.65f) return;
                        Portrait("Sprint");
                        if(!float.IsFinite(walkHeight+maxPaw+minPaw+drift+hips.position.y) ||
                            maxPaw-minPaw<.1f || standingHeight-hips.position.y<.24f || walkHeight>1.7f || walkHeight<standingHeight-.22f ||
                            maxSpine-minSpine<.12f || tipAngle<1 || !heard ||
                            hips.position.y<.35f || minPaw<-.05f || maxPaw>.72f || drift>.025f)
                            throw new System.Exception($"Gait range {minPaw} {maxPaw} body {walkHeight} {hips.position.y} drift {drift} tip {tipAngle} spine {minSpine}..{maxSpine} audio {heard}");
                        report+=$" rearY={minPaw:F2}..{maxPaw:F2} walkY={walkHeight:F2} sprintY={hips.position.y:F2} tipAngle={tipAngle:F1} spine={minSpine:F2}..{maxSpine:F2} audio={heard} voice={spoke} peakSample={mixPeak:F3}";
                        player.ResetTraining();
                        player.testMove=Vector2.right;
                        player.testSprint=true;
                        Next(); break;
                    case 13:
                        if(elapsed>.5f) player.testMove=Vector2.left;
                        if(elapsed>.25f && elapsed<.92f)
                        {
                            float bend=0;
                            for(var p=tip;p.parent!=bone;p=p.parent)
                                bend=Mathf.Max(bend,Vector3.Angle(p.position-p.parent.position,p.parent.position-p.parent.parent.position));
                            maxBend=Mathf.Max(maxBend,bend);
                            if(bend>17 || !float.IsFinite(bend)) throw new System.Exception("Tail kink "+bend);
                        }
                        if(elapsed<1) return;
                        ScreenCapture.CaptureScreenshot("Library/RatStrafe.png");
                        report+=$" lateralReversal=True bend={maxBend:F2} tipX={tipMax-tipMin:F2} tipY={highTip-lowTip:F2} ear={earTravel:F1}";
                        player.testMove=Vector2.zero;
                        player.testSprint=false;
                        Next(); break;
                    case 14:
                        if(elapsed<.12f) return;
                        if(k.N.Pack!=3) { k.N.Pack=3; k.N.Composure=.04f; }
                        if(elapsed<.65f || !k.N.Withdrawal) return;
                        if(!withdrawalShot)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatWithdrawal.png");
                            withdrawalShot=true;
                        }
                        if(elapsed<1.1f) return;
                        player.ResetTraining();
                        player.testYaw=90;
                        player.testCast=RatCombat.Skill.Dive;
                        Next(); break;
                    case 15:
                        if(k.Dig<=0) return;
                        player.testMove=Vector2.up;
                        if(k.Dig>1.48f) return;
                        if(!burrowShot)
                        {
                            ScreenCapture.CaptureScreenshot("Library/RatBurrow.png");
                            burrowShot=true;
                        }
                        if(k.Dig>1.21f) return;
                        player.testJump=true;
                        Next(); break;
                    case 16:
                        player.testJump=false;
                        player.testMove=Vector2.zero;
                        if(elapsed<.5f) return;
                        report+=" dodgeEntry=True tunnel=True";
                        Next(); break;
                    case 17:
                        player.ResetTraining();
                        player.testYaw=0;
                        player.Kit.Targets[0].Position=player.Kit.Position+Vector2.up*(RatCombat.BiteRange+.2f);
                        Next(); break;
                    case 18:
                        if(elapsed<.28f) return;
                        player.testCast=RatCombat.Skill.Chomp;
                        Next(); break;
                    case 19:
                        if(k.Q==0) return;
                        k.Targets[0].Position=k.BiteOrigin+Vector2.up*(RatCombat.BiteRange+.2f+Mathf.Min(2,elapsed*10));
                        if(elapsed<.25f) return;
                        if(k.Hits!=0 || k.ChompTarget>=0 || k.Miss<=0) throw new System.Exception("Live dodge failed");
                        ScreenCapture.CaptureScreenshot("Library/RatDodge.png");
                        report+=" liveDodge=True";
                        Next(); break;
                    case 20:
                        if(elapsed<.45f) return;
                        if(capturingHud)
                        {
                            StopMovie();
                            report+=" hudFrames="+hudFrames;
                        }
                        if(tipMax-tipMin+highTip-lowTip<.16f || earTravel<8) throw new System.Exception("Static sprint "+report);
                        if(!File.Exists("Library/ChudSelect.movie")) { Finish(report); break; }
                        File.Delete("Library/ChudSelect.movie");
                        previousDelta=Time.captureDeltaTime;
                        encoder=new MediaEncoder("Library/DanielRun.mp4",new VideoTrackAttributes {
                            width=960,height=540,frameRate=new MediaRational(60),includeAlpha=false,bitRateMode=VideoBitrateMode.High
                        });
                        Time.captureFramerate=60;
                        player.testSprint=false;
                        player.testMove=Vector2.zero;
                        player.ResetTraining();
                        k=player.Kit;
                        k.Position=new Vector2(-14,0);
                        movieFrame=0;
                        Next();
                        break;
                    case 21:
                        if(Time.frameCount==lastFrame) break;
                        lastFrame=Time.frameCount;
                        movieFrame++;
                        if(movieFrame<20) break;
                        player.testMove=movieFrame>=47 && movieFrame<157 ? Vector2.up:Vector2.zero;
                        player.testSprint=movieFrame>=87 && movieFrame<157;
                        player.testJump=movieFrame==105;
                        Side(null);
                        if(movieFrame==169) Neck("NeckRecovery");
                        if(movieFrame>=211) Finish(report+" movieFrames=192");
                        break;
                }
                return;
            }
            float t=Time.time-start;
            var pos=player.transform.position;
            if (pos.z<1.6f) player.testMove=Vector2.up;
            else
            {
                player.testMove=Vector2.zero;
                player.testAttack=jump && player.Kit.Jump==0;
                player.testJump=!jump;
                jump |= pos.y>.2f;
            }
            if(player.Kit.Jump>0 && airShot<3 && player.Kit.Jump<.61f-airShot*.23f)
                Side("Jump"+airShot++);
            peak=Mathf.Max(peak,pos.y);
            player.testYaw = t>1.15f && t<1.45f ? 55 : 0;
            turned |= player.view.transform.forward.x>.6f;
            moved |= Quaternion.Angle(first,bone.localRotation)>.05f;
            for(int i=0;i<body.Length;i++) animated |= Quaternion.Angle(rest[i],body[i].localRotation)>1;
            if (t<1.8f) return;
            var skin=player.model.GetComponentInChildren<SkinnedMeshRenderer>();
            bool pass=animated && turned && moved && pos.z>1 && peak>1 && pos.y<.1f && player.Hits>0 && player.clips.Length==9 &&
                player.clips.Any(c=>c.isLooping && c.name.EndsWith("Scurry")) && skin.bones.Length==60;
            bool chainReady=skin.bones.Count(b=>b.name.StartsWith("RatTail"))==18;
            var extra=Resources.LoadAll<AnimationClip>("Motion").Where(c=>c.name.Contains("RAT_") && !c.name.StartsWith("__")).ToArray();
            pass &= chainReady && extra.Length==3;
            report=$"Training {(pass?"PASS":"FAIL")} position={pos} peak={peak} hits={player.Hits} tailMotion={moved} bounds={skin.bounds} clips={player.clips.Length} chain={chainReady} extra={string.Join(",",extra.Select(c=>c.name))}";
            report+=" bodyMotion="+animated+" cameraTurn="+turned;
            Capture(player.view,"Rear");
            Portrait("Front");
            NicotineChecks.Check();
            RatCombatChecks.Check();
            player.testJump=player.testAttack=false;
            player.ResetTraining();
            Next();
        }

        static void Neck(string name)
        {
            var cam=player.view;
            var tr=cam.transform;
            var p=tr.position;
            var r=tr.rotation;
            var root=player.transform;
            var pivot=player.model.GetComponentsInChildren<Transform>().First(b=>b.name=="Head").position;
            try
            {
                tr.position=pivot+root.right*1.6f-root.forward*.55f+Vector3.up*.32f;
                tr.LookAt(pivot);
                Capture(cam,name);
            }
            finally { tr.SetPositionAndRotation(p,r); }
        }
        static void Side(string name)
        {
            var cam=player.view;
            var p=cam.transform.position;
            var r=cam.transform.rotation;
            var centre=player.transform.position+Vector3.up*1.26f-player.transform.forward*.8f;
            if(name=="Dive") centre=hips.position+Vector3.up*.15f;
            if(name==null) centre-=Vector3.up*(player.Kit.Height*.35f);
            cam.transform.position=centre+player.transform.right*4.4f+Vector3.up*.35f;
            cam.transform.LookAt(centre);
            Capture(cam,name);
            cam.transform.SetPositionAndRotation(p,r);
        }
        static void Capture(Camera camera,string angle)
        {
            var active=RenderTexture.active;
            var buffer=RenderTexture.GetTemporary(960,540,24);
            var image=new Texture2D(960,540,TextureFormat.RGBA32,false);
            try
            {
                camera.targetTexture=buffer;
                camera.Render();
                RenderTexture.active=buffer;
                image.ReadPixels(new Rect(0,0,960,540),0,0);
                if(angle==null) encoder.AddFrame(image);
                else File.WriteAllBytes("Library/Rat"+angle+".png",image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=null;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(buffer);
                Object.Destroy(image);
            }
        }
    }
}
