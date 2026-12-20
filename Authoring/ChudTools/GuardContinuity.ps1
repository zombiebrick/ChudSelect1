# Start with a ready solo Sloan and the ordinary dummy.
param([string]$Take='GuardContinuity')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-ContinuityFrame($label){
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $folder.FullName "$label.png")
}
function Confirm-Anchor($sample){
    if([Math]::Abs($sample.x-$anchor.x)+[Math]::Abs($sample.z-$anchor.z) -gt .002){throw "Unexpected displacement at $($sample.frame)"}
}
& $c run idle -Ticks 30 -X 1 | Out-Null
$anchor=& $c run idle -Ticks 30 -Yaw 55
Save-ContinuityFrame 'Ready'
Confirm-Anchor (& $c run block -Ticks 5 -Yaw 55)
Save-ContinuityFrame 'Raising'
Confirm-Anchor (& $c run block -Ticks 12 -Yaw 55)
Save-ContinuityFrame 'Raised'
Confirm-Anchor (& $c run idle -Ticks 6 -Yaw 55)
Save-ContinuityFrame 'Lowering'
Confirm-Anchor (& $c run idle -Ticks 18 -Yaw 55)
Save-ContinuityFrame 'Lowered'
Confirm-Anchor (& $c run drill -Ticks 30 -Yaw 55)
& $c run idle -Ticks 6 -X 1 -Yaw 55 | Out-Null
$anchor=& $c run idle -Ticks 30 -Yaw 55
$hit=& $c run block -Ticks 62 -Yaw 55
Confirm-Anchor $hit
if(!$hit.clash){throw 'Expected angled block'}
Save-ContinuityFrame 'Angled'
Confirm-Anchor (& $c run idle -Ticks 79 -Yaw 55)
Save-ContinuityFrame 'Back'
Confirm-Anchor (& $c run idle -Ticks 96 -Yaw 55)
Save-ContinuityFrame 'Round2'
Confirm-Anchor (& $c run drill -Yaw 55)
"PASS angled guard, release, recurring round and switch at $($anchor.x), $($anchor.z)"
