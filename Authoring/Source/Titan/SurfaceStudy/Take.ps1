$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d='Library/SurfaceTake'
New-Item -ItemType Directory -Force $d|Out-Null
function Save-StudyRow($name,$yaw=0,$pitch=0,$distance=0){
  $action=if($distance){'orbit'}else{'idle'}
  foreach($id in 0..8){
    $s=& $c frame $action -Property surface -Id $id -Yaw $yaw -Pitch $pitch -Distance $distance
    Copy-Item $s.result "$d/$name$id.png"
  }
  "$name $($s.frame) $($s.huntTick) $yaw $pitch $distance"|Add-Content "$d/trace.txt"
}
(& $c coverage).result > "$d/edit.txt"
& $c play -Hero titan-rat -Timeout 300|Out-Null
(& $c visual).result > "$d/visual.txt"
(& $c coverage).result > "$d/play.txt"
& $c run idle -Ticks 600|Out-Null
& $c run idle -Ticks 600|Out-Null
Save-StudyRow entry
Save-StudyRow side 55 24 8
Save-StudyRow close -24 48 4.7
& $c run idle -Ticks 410|Out-Null
Save-StudyRow danger
Save-StudyRow high 18 58 16
& $c run idle -Ticks 56|Out-Null
Save-StudyRow impact
& $c stop|Out-Null
& $c play -Hero titan-pickle -Timeout 300|Out-Null
& $c run idle -Ticks 600|Out-Null
& $c run idle -Ticks 600|Out-Null
& $c run forward -Yaw 0 -Pitch 18 -Ticks 63|Out-Null
Save-StudyRow plaza 145 38 13
Save-StudyRow aisle
& $c run forward -Yaw 0 -Pitch 18 -Ticks 63|Out-Null
Save-StudyRow gate -22 14 7
(& $c visual).result > "$d/live.txt"
