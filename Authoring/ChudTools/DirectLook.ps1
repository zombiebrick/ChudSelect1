param([Parameter(Mandatory)][string]$Take,[switch]$Shot)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused'){throw 'Requires paused play'}
$d=New-Item -Type Directory -Force "Docs/Tools/Review/DirectLook/$Take"
function Save-LookPreview($source,$name){
 Add-Type -AssemblyName System.Drawing
 $im=[Drawing.Image]::FromFile((Resolve-Path -LiteralPath $source).Path)
 try{
  $small=$im.GetThumbnailImage(960,[int](960*$im.Height/$im.Width),$null,[IntPtr]::Zero)
  try{$small.Save([IO.Path]::GetFullPath("$d/$name.jpg"),[Drawing.Imaging.ImageFormat]::Jpeg)}
  finally{$small.Dispose()}
 }finally{$im.Dispose()}
}
$results=@()
function Measure-Look($name,$yaw,$pitch,$ticks,$key='look'){
 $r=& $c run $key -Yaw $yaw -Pitch $pitch -Ticks $ticks -Property camera
 $r.result | Set-Content "$d/$name.csv"
 $script:results+=($r|Select-Object hero,frame,cameraYaw,cameraPitch|ConvertTo-Json -Compress)
 if($name -eq 'Flick' -or $name -eq 'Reverse'){Save-LookPreview (& $c frame hud).result $name}
}
Measure-Look Settle 0 14 35
Measure-Look Flick 120 48 1
Measure-Look Still 120 48 9 idle
Measure-Look Reverse -45 -10 1
Measure-Look Return 0 7 1
Measure-Look Jump 0 7 65 jump
$results |Set-Content "$d/results.jsonl"
if($Shot){
 & $c target -X 1 -Z 10 |Out-Null
 & $c run look -Yaw 110 -Pitch 57 -Ticks 8|Out-Null
 $r=& $c run tap -Yaw 0 -Pitch 3 -Property flickShot -Ticks 1
 $r|Select-Object frame,hits,damage,cameraPitch,cameraYaw|ConvertTo-Json|Set-Content "$d/FlickShot.json"
 Save-LookPreview (& $c frame hud).result FlickShot
 if(!$r.hits){throw 'Missed same-frame shot'}
}
$trace=$results|ForEach-Object {$_|ConvertFrom-Json}
foreach($i in 1,2,3,4){
 $yaw=@(0,120,120,315,0)[$i]
 $pitch=@(0,48,48,350,7)[$i]
 if([Math]::Abs($trace[$i].cameraYaw-$yaw) -gt .01 -or [Math]::Abs($trace[$i].cameraPitch-$pitch) -gt .01){
  throw "Look mismatch in $Take at step $i"
 }
}