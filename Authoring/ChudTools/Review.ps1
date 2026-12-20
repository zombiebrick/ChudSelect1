# Run from a freshly started, paused Sloan worker. Leave the result paused for inspection.
$ErrorActionPreference='Stop'
$tool=Join-Path $PSScriptRoot Chud.ps1
$state=& $tool status
if($state.hero -ne 'pickle' -or $state.phase -ne 'paused' -or $state.frame -ne 0){
 throw 'Start fresh with Chud.ps1 start -Hero pickle or stop then play -Hero pickle'
}
$checks=(& $tool verify).result
$smoke=(& $tool smoke).result
$visual=(& $tool visual).result
$null=& $tool target -Z 2
$null=& $tool run idle -Ticks 4
$initial=(& $tool frame).result
$null=& $tool profile record
$null=& $tool anim record
$null=& $tool replay record
try {
 $charged=& $tool run hold -Ticks 105
 $side=(& $tool frame orbit -Yaw 125).result
 if($charged.bladeState -ne 1 -or $charged.hits -ne 0){throw 'Hold did not retain the charged attack'}
 $slam=& $tool run idle -Ticks 32
 $contact=(& $tool frame).result
 if($slam.bladeState -ne 2 -or $slam.hits -lt 1){throw 'Expected embedded hit after release'}
 $q=& $tool run q -Ticks 30
 $eruption=(& $tool frame).result
 if($q.hits -le $slam.hits -or $q.damage -le $slam.damage -or $q.cooldown[1] -le 0){throw 'Upheaval follow-up failed'}
}finally{
 $profile=(& $tool profile stop).result
 $motion=(& $tool anim stop).result
 $replay=(& $tool replay stop).result
}
$null=& $tool replay orbit -Yaw 85 -Distance 8 -Pitch 10
$pose=(& $tool replay export -Frame 2).result
$csv=(& $tool anim export).result
$perf=(& $tool profile export).result
foreach($path in $pose,$csv,$perf,$initial,$side,$contact,$eruption){
 if(!(Test-Path $path) -or (Get-Item $path).Length -lt 80){throw "Missing capture $path"}
}
$flagged=@(Import-Csv $csv|Where-Object review -eq 'True'|ForEach-Object {[int]$_.index})
$report=[ordered]@{motionReviewIndices=$flagged;roster=$checks;tools=$smoke;visual=$visual;frames=@($initial,$side,$contact,$eruption,$pose);animation=$motion;replay=$replay;metrics=$profile;motionCsv=$csv;performanceCsv=$perf;hold=$charged;release=$slam;q=$q}
$reportPath=[IO.Path]::ChangeExtension($csv,'json')
$report|ConvertTo-Json -Depth 5|Set-Content -Path $reportPath -Encoding UTF8
$reportPath
