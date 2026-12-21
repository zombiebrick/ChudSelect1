param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
$s=& $c status
if($s.hero -ne 'burger' -or $s.frame -ne 0){throw 'Paused burger frame zero required'}
function Snap-BenSpell($label,$key,$ticks,$x=0){
 $out=& $c run $key -Ticks $ticks -X $x
 $out | ConvertTo-Json -Compress | Add-Content "$d/input.jsonl"
 Copy-Item -LiteralPath (& $c frame hud).result "$d/$label.png"
 if($label -in 'Chud','Bang','Together','Back'){
  Copy-Item -LiteralPath (& $c frame orbit -Yaw 155 -Pitch 8 -Distance 4.1).result "$d/$label-world.png"
 }
}
& $c target -X 0 -Z 6 | Out-Null
Snap-BenSpell Toss q 14
Snap-BenSpell Chud e 22
Snap-BenSpell Peek c 20
Snap-BenSpell Bang idle 23
Snap-BenSpell Ring idle 38
Snap-BenSpell Together r 8
Snap-BenSpell Spray hold 55 .15
$report=(& $c visual).result
Copy-Item -LiteralPath ($report -split ' review=')[0] "$d/Checklist.txt"
Snap-BenSpell Skate hold 60 -.15
Snap-BenSpell Exit idle 306
Snap-BenSpell End idle 598
Snap-BenSpell Back idle 22
