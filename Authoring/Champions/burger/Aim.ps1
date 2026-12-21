param([string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
function Shot($name,$orbit=0){
 $img=if($orbit){& $c frame orbit -Yaw $orbit -Pitch 5 -Distance 4.8}else{& $c frame hud}
 Copy-Item -LiteralPath $img.result "$d/$name.png"
}
& $c target -X 1 -Z 8 | Select-Object result
foreach($angle in 36,-18,82,4){
 & $c run look -Pitch $angle -Ticks 55 | Select-Object cameraPitch
 & $c run tap -Property crosshair -Ticks 3 | Out-Null
 Shot "Pitch$angle"
}
& $c run look -Pitch 10 -Ticks 34 | Out-Null
& $c run c -Ticks 45 | Out-Null
Shot Bell
& $c run idle -Z 1 -Sprint -Ticks 16 | Out-Null
Shot Lean 92
& $c run crouch -Z 1 -Ticks 16 | Out-Null
Shot Low 92
& $c run charge -Ticks 26 | Out-Null
Shot Spew
Shot Side 83
& $c run idle -Ticks 8 | Out-Null
Shot Release