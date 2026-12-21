param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d="Docs/Champions/burger/Previews/$Take"
if((& $c status).frame -gt 0){throw 'Start with paused burger tick zero'}
New-Item -Type Directory $d | Out-Null
function Save-BenFrame($label,$yaw=151,$action='orbit'){
 $path=(& $c frame $action -Hero burger -Yaw $yaw -Pitch 8 -Distance 4.7).result
 Copy-Item -LiteralPath $path -Destination "$d/$label.png"
}
function Step-BenPose($label,$action,$ticks,$x=0,$z=0,$yaw=151,[bool]$sprint=$false){
 & $c run $action -Ticks $ticks -X $x -Z $z -Sprint:$sprint | ConvertTo-Json -Compress | Add-Content "$d/input.jsonl"
 if($action -eq "roll"){Save-BenFrame $label 0 idle}else{Save-BenFrame $label $yaw}
}
Save-BenFrame Gallery 0 gallery
Save-BenFrame Portrait 0 portrait
Step-BenPose Idle idle 6
Step-BenPose Walk idle 12 0 1
Step-BenPose Sprint idle 14 0 1 105 $true
Step-BenPose Rise jump 9 0 1 110 $true
Step-BenPose Apex q 14 0 1
Step-BenPose Fall idle 17 0 1 110
Step-BenPose Land idle 12 0 1 110
Step-BenPose Duck crouch 12
Step-BenPose Fire hold 2 1 0 123
Step-BenPose Strafe hold 18 1 0 172
Step-BenPose Roll roll 14 1 0 90
Step-BenPose Recover idle 25
Step-BenPose Recharge block 20
Step-BenPose Release idle 26
Step-BenPose Stomp e 10
Step-BenPose Bell c 13
Step-BenPose Launch r 9
Step-BenPose Glide hold 23 -1 0 144
Save-BenFrame Play 0 hud
Step-BenPose Return idle 395
$report=(& $c visual).result
Copy-Item -LiteralPath ($report -split ' review=')[0] -Destination "$d/Checklist.txt"
