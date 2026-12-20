param([switch]$FlightOnly)
$dir='Library/BriarReview'
if(Test-Path "$dir/Temp/UnityLockfile"){throw 'review in use'}
robocopy Assets/ChudSelect "$dir/Assets/ChudSelect" Grove*.png Grove*.png.meta *.cs *.shader *.bytes *.wav *.wav.meta *.cs.meta *.shader.meta *.bytes.meta BriarDials.png /S /R:0 /W:0 /NP /NDL|Select-Object -Last 6
$r="$dir/Assets/ChudSelect/Editor/RosterCheck.cs"
$src=Get-Content Assets/ChudSelect/Editor/RosterCheck.cs -Raw
$src=$src.Replace('ArenaGrade.Attach(garden.gameObject,garden);','ArenaGrade.Attach(garden.gameObject,garden,"pickle");')
$src=$src.Replace('if(!Application.isBatchMode) return;','Application.runInBackground=true;').Replace('if(Application.isBatchMode)EditorApplication.Exit(code);','EditorApplication.Exit(code);')
$flight=@'
                if(frame>=1420)
                {
                    int age=frame-1420;
                    int part=age/104;
                    int local=age%104;
                    if((frame&1)==0)Photograph(frame);
                    var kit=hero.State;
                    var dir=System.Numerics.Vector2.UnitY;
                    if(local==0){
                        kit.PrepareCast(part==1?3:1,false);
                        kit.Position=new System.Numerics.Vector2(0,-14);
                    }
                    if(part<2)
                    {
                        hero.Step(new Command{Move=dir,Sprint=true,Aim=dir,Jump=local==30,Cast=local==31?Button.Q:Button.None},empty);
                        if(local==51 && (kit.Height<2.19 || kit.QFrame!=(part==0?34:118)))errors++;
                        if(local==72){
                            File.AppendAllText("Library/Roster.result"," running Q"+(part==0?1:3)+" contact "+kit.Height);
                            if(kit.Height<=0 || kit.Height>.21 || !kit.Events.Any(e=>e.Kind==(part==0?ActionId.Fault:ActionId.Slam)))errors++;
                        }
                        if(local==73 && (kit.Height!=0 || kit.Events.Count!=0))errors++;
                    }
                    else
                    {
                        var dummy=new Enemy(17,kit.Position+dir*1.7f);
                        hero.Step(new Command{Aim=dir,Attack=local<90},new[]{dummy});
                        if(dummy.Hp<1670)File.AppendAllText("Library/Roster.result"," auto "+kit.Combo+" dealt "+(1670-dummy.Hp));
                    }
                    garden.fieldOfView=43;
                    var pivot=hero.transform.position;
                    pivot.y=part==2?1.76f:2.03f+.52f*pivot.y;
                    garden.transform.position=pivot+(part==2?new Vector3(4,1.5f,6):new Vector3(11,1.1f,2));
                    garden.transform.LookAt(pivot);
                    if(++frame<1732)return;
                    File.AppendAllText("Library/Roster.result"," flight errors "+errors);
                }
                else {
'@
$src=$src.Replace('                if(frame==0)', $flight+"`n"+'                if(frame==0)').Replace('                var extra=front.targetTexture;', '                return; }'+"`n"+'                var extra=front.targetTexture;')
if($FlightOnly){
    $src=$src.Replace('                if(frame>0 && (frame%2==0', '                if(frame==0){front.enabled=false;frame=1420;return;} if(frame>0 && (frame%2==0')
}
$k=0
$z=foreach($line in $src.Split("`n")){$k++;$line.Replace('errors++;',"{errors++;Debug.Log(`"Check failure at $k frame `"+frame);}")};Set-Content $r $z
Copy-Item Assets/ChudSelect/Frontend/FrontDoor.cs "$dir/Assets/ChudSelect/Frontend/FrontDoor.cs"
Set-Content "$dir/Assets/ReviewHud.cs" '// Camera captures run without overlay.'