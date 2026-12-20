param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take=(Get-Date -Format yyyyMMdd-HHmmss))
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$state=& $c status
if($state.hero -ne 'pickle' -or $state.frame -ne 0 -or $state.phase -ne 'paused'){throw 'Start fresh on pickle before this take'}
$dir=New-Item -ItemType Directory "Library/VfxReview/$Take"
function Save-Pose([string]$key,[int]$count,[string]$ctrl='idle'){
 $s=& $c run $ctrl -Ticks $count
 Copy-Item -LiteralPath (& $c frame).result -Destination "$dir/$key.png"
 "$key $($s.frame) $($s.hits) $($s.damage)"
}
(& $c visual).result
$null=& $c target -Z 2
$null=& $c profile record
try {
Save-Pose c1 12 c
(& $c vfx list -Property LeafburstWard).result
Save-Pose c2 88
Save-Pose c3 75
Save-Pose c4 10
Save-Pose c5 10
Save-Pose c6 25
$null=& $c run idle -Ticks 20
Save-Pose a1 41 tap
Save-Pose a2 3
Save-Pose a3 4
Save-Pose a4 8
$null=& $c run idle -Ticks 76
$null=& $c run hold -Ticks 105
Save-Pose b1 25
Save-Pose b2 3
Save-Pose b3 5
Save-Pose b4 7
Save-Pose q1 9 q
Save-Pose q2 9
Save-Pose q3 8
Save-Pose q4 8
Save-Pose q5 10
$null=& $c run idle -Ticks 460
Save-Pose n1 32 q
}finally{(& $c profile stop).result}
Copy-Item -LiteralPath (& $c profile export).result -Destination "$dir/stats.csv"

