param([Parameter(Mandatory)][string]$Take,[switch]$Aim)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
if((& $c status).frame -ne 0){throw 'Use fresh paused Ben'}
function Save-BenTravel($name,$key,$ticks,$x=0,$sprint=$false){
 & $c run $key -X $x -Sprint:$sprint -Ticks $ticks -Pitch 10 | Out-Null
 Copy-Item -LiteralPath (& $c frame hud).result "$d/$name.png"
 Copy-Item -LiteralPath (& $c frame orbit -Yaw 155 -Pitch 8 -Distance 4.5).result "$d/$name-front.png"
}
Save-BenTravel Start look 32
Save-BenTravel Right idle 24 1
Save-BenTravel Left idle 18 -1 $true
Save-BenTravel Brake idle 7 1
Save-BenTravel Auto hold 6 -1
Save-BenTravel Chud e 24
Save-BenTravel Bell c 19
Save-BenTravel Slam hold 26
Save-BenTravel Buff idle 102
if($Aim){
 Save-BenTravel Aim ads 30 1
 Save-BenTravel Release idle 24
}
if((& $c status).frame -ne $(if($Aim){312}else{258})){throw 'Unexpected tick count'}
