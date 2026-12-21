param([string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
function Snap-Ben($name,$angle=0){
 $img=if($angle){& $c frame orbit -Yaw $angle -Pitch 4 -Distance 5.5}else{& $c frame hud}
 Copy-Item -LiteralPath $img.result "$d/$name.png"
}
& $c target -X 1 -Z 12|Out-Null
& $c run look -Pitch 2 -Ticks 50|Out-Null
& $c run bulk -Id 4000 -Value 1 -Ticks 46|Out-Null
Snap-Ben Max 150
Snap-Ben Side 88
Snap-Ben Full
& $c run crouch -Z 1 -Ticks 16|Out-Null
Snap-Ben Duck 90
& $c run idle -Ticks 25|Out-Null
& $c run ads -Ticks 30|Out-Null
Snap-Ben Scope
& $c run tap -Property scoped -Ticks 4|Out-Null
Snap-Ben Missile
Snap-Ben Rocket 84
& $c run idle -Ticks 148|Out-Null
& $c run e -Ticks 44|Out-Null
& $c run hold -Property crosshair -Ticks 28|Out-Null
Snap-Ben Bolt
Snap-Ben Blue 80
& $c run charge -Ticks 12|Out-Null
& $c run idle -Ticks 4|Out-Null
& $c run charge -Ticks 9|Out-Null
Snap-Ben Repeat