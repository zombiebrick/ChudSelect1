param([Parameter(Mandatory)][string]$Take,[switch]$Spells)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$s=& $c status
if($s.frame -ne 0 -or $s.phase -ne 'paused'){throw 'Start fresh paused training'}
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
function Measure-Strafe($name,$action,$steps,$x=0,$yaw=0){
 $out=& $c run $action -X $x -Yaw $yaw -Pitch 10 -Ticks $steps -Property camera
 $out.result | Set-Content "$d/$name.csv"
 $out | Select-Object frame,x,z,boom,cameraYaw,cameraPitch | ConvertTo-Json -Compress | Add-Content "$d/actor.jsonl"
 if($name -in 'Right','Left','Aim','Chud','Alarm','Free'){
 Copy-Item -LiteralPath (& $c frame hud).result "$d/$name.png"
 }
}
Measure-Strafe Start look 32
Measure-Strafe Right idle 24 1
Measure-Strafe Left idle 48 -1
Measure-Strafe Home idle 24 1
Measure-Strafe Brake idle 22
Measure-Strafe Pan look 42 0 55
Measure-Strafe Free look 44
if($Spells){
 Measure-Strafe Aim ads 26
 Measure-Strafe Release idle 30
 Measure-Strafe Chud e 24
 Measure-Strafe Alarm c 50
}
