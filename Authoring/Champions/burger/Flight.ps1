param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
function Capture-Round($name,$orbit=0){
 $img=if($orbit){& $c frame orbit -Yaw $orbit -Pitch 4 -Distance 6.6}else{& $c frame hud}
 Copy-Item -LiteralPath $img.result "$d/$name.png"
 & $c status|Select-Object frame,hits,hp,damage|ConvertTo-Json -Compress|Add-Content "$d/frames.jsonl"
}
& $c target -X 1 -Z 12|Out-Null
& $c run look -Pitch 2 -Ticks 50|Out-Null
& $c run bulk -Id 4000 -Value 1 -Ticks 46 |Out-Null
& $c run crouch -Z 1 -Ticks 16|Out-Null
& $c run idle -Ticks 25|Out-Null
& $c run ads -Ticks 30|Out-Null
& $c run tap -Property scoped -Ticks 4|Out-Null
Capture-Round Missile
Capture-Round Rocket 84
& $c run ads -Ticks 3|Out-Null
Capture-Round Contact
& $c run idle -Ticks 145|Out-Null
& $c target -X 1 -Z 7|Out-Null
& $c run look -Pitch 4 -Ticks 40|Out-Null
& $c run hold -Property boke -Ticks 21|Out-Null
Capture-Round Combined
Capture-Round Tommy 84
& $c run idle -Ticks 32|Out-Null
& $c target -X 1 -Z 13|Out-Null
& $c run ads -Ticks 30|Out-Null
& $c run hold -Property bokeScope -Ticks 3|Out-Null
Capture-Round BokeScope
Capture-Round TwoStreams 86
& $c target -X -3 -Z 13|Out-Null
& $c run idle -Ticks 21|Out-Null
Capture-Round Dodge