param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
# Isolated Play only. Two actual attacks, a repeatable hold and two
# position-only flank fixtures precede the staged cinematic checkpoints.
$c='./Authoring/ChudTools/Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.hero -ne 'rat' -or $s.frame -ne 0){throw 'Expected fresh titan-rat'}
$ErrorActionPreference='Stop';$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -ItemType Directory "Library/$take"
function Record-Beat($tick){
while(($n=$tick-(& $c status).frame) -gt 0){& $c run idle -Ticks ([Math]::Min([int]$n,500))|Out-Null}
Copy-Item (& $c frame hud).result "$d/$tick.png"
}

foreach($tick in 856,906,947,980,1012,1050,1093,1658){Record-Beat $tick}
& $c run tap -Ticks 1|Out-Null
Record-Beat 1668
& $c run tap -Ticks 1|Out-Null
Record-Beat 1698

& $c status|Select-Object frame,hp,bossHp,shellRatio,age
$c='./Authoring/ChudTools/Chud.ps1'
& $c profile record|Out-Null
& $c run hold -Ticks 48|Select-Object frame,hp,shellRatio
(& $c profile stop).result
Copy-Item (& $c profile export).result "Library/$take/perf.csv"
Copy-Item (& $c frame hud).result "Library/$take/1746.png"
foreach($station in 14,26){
 & $c run flank -Id $station -Ticks 1|Out-Null
 & $c run tap -Ticks 10|Select-Object frame,hp,hitSection,hitCell,shellRatio|ConvertTo-Json -Compress
 Copy-Item (& $c frame hud).result "Library/$take/flank$station.png"
 & $c run idle -Ticks 24 |Out-Null
}
$s=& $c status
if(!$s.exposed){throw 'Expected exposed green'}
& $c run finishclaw -Ticks 1|Out-Null
$s=& $c run q -Ticks 1
if($s.reactionAge -lt 0){throw 'First claw missed'}
$break=$s.frame
foreach($age in 78,106,173,366){
 Record-Beat ($break+$age)
 Copy-Item "$d/$($break+$age).png" "$d/anger$age.png"
}
& $c run finishclaw -Ticks 1|Out-Null
$s=& $c run tap -Ticks 1
if($s.mutationAge -lt 0){throw 'Second green missed'}
$turn=$s.frame
foreach($age in 120,246,302,350,402,436,500,580){
 Record-Beat ($turn+$age)
 Copy-Item "$d/$($turn+$age).png" "$d/grow$age.png"
}
