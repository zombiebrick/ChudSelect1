param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$s=& $c status
if($s.hero -ne 'burger' -or $s.frame -ne 0){throw 'Paused burger frame zero required'}
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
function Save-BenSize($label,$yaw=151){
 Copy-Item -LiteralPath (& $c frame orbit -Hero burger -Yaw $yaw -Pitch 8 -Distance 4.7).result "$d/$label.png"
}
& $c run idle -Ticks 8 | Out-Null
Save-BenSize Normal
Copy-Item -LiteralPath (& $c frame hud).result "$d/Spawn.png"
& $c run idle -X .8 -Z .6 -Ticks 37 | Out-Null
Copy-Item -LiteralPath (& $c frame hud).result "$d/Eat.png"
& $c run bulk -Ticks 40 -Id 390 -Value 1 | Out-Null
Save-BenSize Feast
Save-BenSize Profile 90
& $c run hold -Ticks 8 | Out-Null
Save-BenSize Aim 105
& $c run bulk -Ticks 40 -Id 0 -Value .05 | Out-Null
Save-BenSize Hungry
& $c run r -Ticks 40 | Out-Null
Save-BenSize LeanCoat
& $c run bulk -Ticks 40 -Id 390 -Value 1 | Out-Null
Save-BenSize FullCoat
Copy-Item -LiteralPath ((& $c visual).result -split ' review=')[0] "$d/Checklist.txt"
