param([string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d="Docs/Champions/burger/Previews/$Take"
function Grab-Ben($name,$angle=0){
 $img=if($angle){& $c frame orbit -Yaw $angle -Pitch 4 -Distance 4.8}else{& $c frame hud}
 Copy-Item -LiteralPath $img.result "$d/$name.png"
}
& $c run idle -Ticks 220 | Out-Null
& $c run bulk -Id 390 -Value 1 -Ticks 32 |Out-Null
& $c run idle -Z -1 -Sprint -Yaw 180 -Ticks 25 |Out-Null
Grab-Ben Run 100
foreach($frame in 1,5,12,20,28){
 & $c run crouch -Z -1 -Yaw 180 -Ticks $(if($frame -eq 1){1}elseif($frame -eq 5){4}elseif($frame -eq 12){7}else{8}) |Out-Null
 Grab-Ben "Fat$frame" 100
}
& $c run look -Pitch 5 -Ticks 35 |Out-Null
& $c target -X 1 -Z 7|Out-Null
& $c run ads -Ticks 22|Out-Null
Grab-Ben Zoom
& $c run charge -Ticks 38|Out-Null
Grab-Ben Bulk
Grab-Ben Spray 73
& $c run idle -Ticks 20|Out-Null
Grab-Ben Stop
& $c run idle -Ticks 200|Out-Null
& $c run charge -Ticks 360|Out-Null
Grab-Ben Floor
& $c target -X 2.6 -Z 8 | Out-Null
& $c run look -Pitch 4 -Ticks 40 |Out-Null
& $c run tap -Property crosshair -Ticks 4|Out-Null
Grab-Ben Beside
& $c run look -Pitch 36 -Ticks 40 |Out-Null
& $c run ads -Ticks 20 |Out-Null
Grab-Ben ZoomDown
& $c run tap -Property crosshair -Ticks 2|Out-Null
Grab-Ben AimSide 90