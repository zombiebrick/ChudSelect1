# From an isolated paused titan-<hero> at tick zero. The first impact breaks the
# tower, the second catches a sweep, the third catches an overhead slam.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.frame -ne 0 -or $s.phase -ne 'paused' -or $s.z -ne -14){throw 'Expected fresh Titan Hunt'}
$dir=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Docs/Previews/Titan/$Take"
$log=Join-Path $dir.FullName 'timeline.txt'
foreach($tick in 0,343,374,515,546,570,596,615,861,921,955,963,984,1004,1020){
    $guard=($tick -ge 546 -and $tick -le 596) -or ($tick -ge 921 -and $tick -le 984)
    $action=if($guard){'block'}else{'idle'}
    if($tick -gt 0){$s=& $c run $action -Ticks ($tick-$s.frame)}
    "$($s.hero) $tick $action hp=$($s.hp) clash=$($s.clash) guard=$($s.guard)"|Add-Content $log
    if($tick -in 570,955 -and $s.clash -le 0){throw "Missed catch at $tick"}
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $dir.FullName "$tick.png")
}
Get-Content $log
