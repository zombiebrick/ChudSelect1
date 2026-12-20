# Only stage in the isolated review project.
$ErrorActionPreference='Stop'
if(!(Test-Path 'Library/BriarReview/ProjectSettings/ProjectVersion.txt')){throw 'Prepare the isolated review project first.'}
$dir='Library/BriarReview'
if(Test-Path "$dir/Temp/UnityLockfile"){throw 'review in use'}
robocopy Assets/ChudSelect "$dir/Assets/ChudSelect" GroveShield.asset GroveShield.asset.meta Grove*.png Grove*.png.meta *.cs *.shader *.bytes *.wav *.wav.meta *.cs.meta *.shader.meta *.bytes.meta BriarDials.png /S /R:0 /W:0 /NP /NDL |Select-Object -Last 7
$src=Get-Content Assets/ChudSelect/Editor/RosterCheck.cs -Raw
$src=$src.Replace('ArenaGrade.Attach(garden.gameObject,garden);','ArenaGrade.Attach(garden.gameObject,garden,"pickle");')
$src=$src.Replace('ArenaGrade.Attach(front.gameObject,front);','')
$src=$src.Replace('garden.targetTexture=new RenderTexture(960,540,24);','garden.targetTexture=new RenderTexture(960,540,24,RenderTextureFormat.DefaultHDR);')
$src=$src.Replace('RenderTexture.active=(angle?angle:garden).targetTexture;','var ldr=RenderTexture.GetTemporary(960,540,0,RenderTextureFormat.ARGB32); Graphics.Blit((angle?angle:garden).targetTexture,ldr); RenderTexture.active=ldr;').Replace('RenderTexture.active=old;','RenderTexture.active=old;RenderTexture.ReleaseTemporary(ldr);')
$src=$src.Replace('static int frame,last,errors;', 'static int frame,last,errors,gradeStep;')
$body=@'
                    front.enabled=false;
                    hero.State.Position=new System.Numerics.Vector2(0,-7);
                    hero.State.Receive(600);
                }
                var k=hero.State;
                // Hold pose and camera through each grade. Allow a full render before readback.
                if(frame==106 || frame==538 || frame==650)
                {
                    var grade=garden.GetComponent<ArenaGrade>();
                    if(gradeStep<18)
                    {
                        if(gradeStep==0)Photograph(frame);
                        Time.timeScale=0;
                        int style=gradeStep/3;
                        grade.SelectLook(style);
                        if(gradeStep%3==2)Photograph(frame*100+style);
                        gradeStep++;
                        return;
                    }
                    Time.timeScale=1;
                    grade.SelectLook(3);
                    gradeStep=0;
                }
                else if(frame>0 && frame%2==0)Photograph(frame);
                var cast=frame==24?Button.C:frame==240?Button.R:frame==595?Button.Q:frame==680?Button.C:Button.None;
                var movement=frame>=518 && frame<537?System.Numerics.Vector2.UnitY:System.Numerics.Vector2.Zero;
                hero.Step(new Command{Move=frame>=1711 && frame<1810?System.Numerics.Vector2.UnitY:movement,Cast=cast,Aim=System.Numerics.Vector2.UnitY,Attack=frame==538},empty);
                if(frame==60 && k.Receive(100)!=50)errors++;
                if(frame==112){
                    var particles=hero.GetComponentsInChildren<ParticleSystem>().First(x=>x.name.Contains("leaf current"));
                    File.AppendAllText("Library/Grove.result"," leaves "+particles.particleCount+" tip "+hero.BladeTip.y);
                    var shield=hero.GetComponentsInChildren<ParticleSystem>().First(x=>x.name.Contains("rising pollen"));
                    File.AppendAllText("Library/Grove.result"," pollen "+shield.particleCount);
                    if(!shield.isPlaying || shield.particleCount==0 || !k.Meditating || particles.particleCount<30 || hero.BladeTip.y<3.6f)errors++;
                }
                if(frame==205 && (k.Hp!=1179 || k.Meditating))errors++;
                if(frame==340 && !k.Protected)errors++;
                if(frame==538)
                {
                    var skins=hero.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled && !s.forceRenderingOff).ToArray();
                    File.AppendAllText("Library/Grove.result"," visible "+string.Join(",",skins.Select(s=>s.name)));
                    if(skins.Length!=1 || skins[0].bones.Length!=16 || skins[0].sharedMesh.subMeshCount!=1)errors++;
                }
                if(frame==568 && !k.Events.Any(x=>x.Damage==225))errors++;
                if(frame==643 && !k.Events.Any(x=>x.Damage==390 && x.Kind==ActionId.Quake))errors++;
                if(frame==725 && !k.Events.Any(x=>x.Damage==310))errors++;
                if(frame==1660 && k.Return==0)errors++;
                if(frame==1701 && k.Transformed)errors++;
                float grow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(316,502,frame))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1596,1680,frame)));
                float med=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(185,233,frame));
                float a=.48f*Mathf.Sin(frame*.018f)-.27f;
                var aim=hero.transform.position+Vector3.up*(1.46f+1.16f*grow+.38f*med);
                garden.transform.position=aim+new Vector3(Mathf.Sin(a),.12f,Mathf.Cos(a))*(6.1f+3.35f*med+6.2f*grow);
                garden.transform.LookAt(aim);
                if(k.Ritual>0)HeartwoodSolo.Apply(garden,hero.transform,k);
                if(frame==764){
                    for(int i=0;i<810;i++)hero.Step(default,empty);
                    frame+=810;
                }
                if(frame>=1710)
                {
                    if(frame==1710)k.Position=new System.Numerics.Vector2(2,-20);

                    var root=hero.transform.position;
                    garden.transform.position=root+new Vector3(3.5f,1.7f,-5);
                    garden.transform.LookAt(root+new Vector3(.5f,.63f,-1.9f));
                    if(frame==1890){
                        File.AppendAllText("Library/Grove.result"," retained "+trail.GrowingTufts);
                        if(trail.GrowingTufts<1)errors++;
                    }
                }
                if(++frame<1910)return;
                File.AppendAllText("Library/Grove.result"," errors "+errors);

'@
$src=$src.Substring(0,$src.IndexOf('                    contacts=walkingTicks'))+$body+"`n"+$src.Substring($src.IndexOf('                var extra=front.targetTexture;'))
$src=$src.Replace('RosterCheck','GroveReview').Replace('Roster.Batch','Grove.Isolated').Replace('Roster.result','Grove.result').Replace('Roster.test','Grove.test').Replace('Library/Root','Library/Grove').Replace('if(!Application.isBatchMode) return;','Application.runInBackground=true;').Replace('if(Application.isBatchMode)EditorApplication.Exit(code);','EditorApplication.Exit(code);')
$k=0
$z=foreach($line in $src.Split("`n")){$k++;$line.Replace('errors++;',"{errors++;Debug.Log(`"Grove failure at $k frame `"+frame);}")};Set-Content "$dir/Assets/ChudSelect/Editor/GroveReview.cs" $z
$hud=Get-Content Authoring/Champions/pickle/ReviewHud.cs.txt -Raw
$hud=$hud.Replace('hero.State.Tick<623','hero.State.Tick>1710').Replace('Library/Hud','Library/WardHud')
$hud=$hud.Substring(0,$hud.IndexOf('        if(k.Tick>=820'))+'        if(k.Tick!=104 && k.Tick!=312 && k.Tick!=470 && k.Tick!=625 && k.Tick!=700 && k.Tick!=538 && k.Tick!=1660)return;'+"`n"+$hud.Substring($hud.IndexOf('        ScreenCapture'))
$hud=$hud.Replace('void OnGUI(){','void LateUpdate(){if(hero && lens && hero.State.Ritual>0)HeartwoodSolo.RitualFrame=Time.frameCount;} void OnGUI(){')
Set-Content "$dir/Assets/ReviewHud.cs" $hud
Get-Content "$dir/Assets/ChudSelect/Editor/GroveReview.cs" |Select-Object -Last 16
$f="$dir/Assets/ChudSelect/Frontend/FrontDoor.cs"
$s=Get-Content $f -Raw
$s.Replace('"Roster.Batch"','"Grove.Isolated"')|Set-Content $f
$u='Assets/Epic Toon FX'
$paths=@('Prefabs/Combat/Magic/Shield/MagicShieldGreen.prefab','Textures/shield_magic.png','Textures/sparkle2.png','Materials/Misc/Magic/shield_magic_ADD.mat','Materials/Basics/sparkle2_ADD.mat')
foreach($item in $paths){
$src="$u/$item";$dst="Library/BriarReview/$src"
New-Item -ItemType Directory -Path (Split-Path $dst) -Force|Out-Null
Copy-Item -LiteralPath $src -Destination $dst
Copy-Item -LiteralPath "$src.meta" -Destination "$dst.meta"
}
