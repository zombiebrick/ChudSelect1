param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
# Run from project root in the offline titan-rat worker. Stage the last
# supports and each relay, refill HP and use combat input and movement.
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.hero -ne 'rat' -or $s.z -ne -42 -or $s.frame -ne 0){throw 'Expected fresh titan-rat'}
$d=New-Item -ItemType Directory "Library/$take"
function Record-Beat($tick){
while(($n=$tick-(& $c status).frame) -gt 0){& $c run idle -Ticks ([Math]::Min([int]$n,500))|Out-Null}
Copy-Item (& $c frame hud).result "$d/$tick.png"
}
Record-Beat 1658
& $c run finishclaw -Ticks 1|Out-Null
$s=& $c run q -Ticks 1
if($s.reactionAge -ne 0){throw 'First green missed'}
foreach($age in 112,157,366){Record-Beat (1660+$age)}
& $c run finishclaw -Ticks 1|Out-Null
Copy-Item (& $c frame hud).result "$d/second.png"
$s=& $c run tap -Ticks 1
if($s.mutationAge -lt 0){throw 'Second green missed'}
$turn=$s.frame-$s.mutationAge
foreach($age in 120,246,302,350,402,436,500,580,610,735){
 Record-Beat ($turn+$age)
 Copy-Item "$d/$($turn+$age).png" "$d/molt$age.png"
}
foreach($hand in 0,1){
 $s=& $c status
 for($i=0;$i -lt 32 -and (!$s.exposed -or $s.activeCell -ne $hand);$i++){
  $s=& $c run idle -Ticks 22
 }
 if(!$s.exposed -or $s.activeCell -ne $hand){throw "No red claw $hand at $($s.frame)"}
 Copy-Item (& $c frame hud).result "$d/red$hand.png"
 & $c run finishclaw -Ticks 1|Out-Null
 Copy-Item (& $c frame hud).result "$d/cell$hand.png"
 $s=& $c run tap -Ticks 1
 $s|Select-Object frame,hp,bossHp,finale,activeCell,age,winner|ConvertTo-Json -Compress
 if($hand -eq 0 -and ($s.finale -ge 0 -or $s.bossHp -gt 801)){throw 'First red cell failed'}
}
if($s.finale -lt 0){throw 'Cell missed'}
$start=$s.frame-$s.finale
foreach($age in 65,126,162,216,292,356,406,445,494,530){
 Record-Beat ($start+$age)
 Copy-Item "$d/$($start+$age).png" "$d/end$age.png"
}
$s=& $c status
for($i=0;$i -lt 55 -and $s.winner -lt 0;$i++){
 $r=[Math]::Max(1.0,[Math]::Sqrt($s.x*$s.x+$s.z*$s.z))
 $s=& $c run idle -X (-$s.x/$r) -Z (-$s.z/$r) -Ticks 8
}
$s|Select-Object frame,hp,bossHp,finale,age,winner,x,z|ConvertTo-Json -Compress
if($s.winner -ne 0){throw 'Walk to amulet failed'}
