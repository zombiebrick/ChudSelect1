# Fresh paused kaiser worker. Measure host contacts separately from the camera.
param([string]$Take='RoyalReview')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$start=& $c status
if($start.hero -ne 'kaiser' -or $start.phase -ne 'paused' -or $start.frame){throw 'Expected fresh paused Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-CrickFrame([string]$label,[float]$angle=0){
    if($angle){$file=(& $c frame orbit -Yaw $angle -Distance 8 -Pitch 20).result}
    else{$file=(& $c frame).result}
    Copy-Item -LiteralPath $file -Destination (Join-Path $folder.FullName "$label.png")
}
& $c target -Z 4 | Out-Null
& $c run idle -Ticks 60 | Out-Null
Save-CrickFrame Ready
& $c run q | Out-Null
& $c run idle -Ticks 30 | Out-Null
Save-CrickFrame Lift 72
& $c run idle -Ticks 12 | Out-Null
Save-CrickFrame Hang
$before=& $c run idle -Ticks 23
if($before.hits -or $before.maceFrame -ne 65){throw "Early hit or unexpected clock $($before.maceFrame)"}
Save-CrickFrame Down 72
$hit=& $c run idle
if($hit.z -ne $start.z -or $hit.hits -ne 1 -or $hit.maceFrame -ne 66){throw 'Missing contact at 66'}
Save-CrickFrame Contact 72
& $c run idle -Ticks 7 | Out-Null
Save-CrickFrame Break
& $c run idle -Ticks 18 | Out-Null
Save-CrickFrame Rubble 72
$pin=& $c run idle -Ticks 35 -Yaw 85
if($pin.z -ne $start.z -or $pin.maceFrame -ne 126 -or $pin.facing -ne 0){throw 'Q hold lost'}
Save-CrickFrame Pin 72
& $c run idle -Ticks 45 | Out-Null
Save-CrickFrame Scar 72
& $c run idle -Ticks 600 | Out-Null
& $c run idle -Ticks 540 | Out-Null
Save-CrickFrame Held 72
& $c run idle -Ticks 300 | Out-Null
Save-CrickFrame Healing 72
& $c run idle -Ticks 300 | Out-Null
Save-CrickFrame Restored 72
'PASS Q held until 66'
& $c target -Z 3 | Out-Null
& $c run idle -Ticks 25 | Out-Null
$chain=@()
for($i=0;$i -lt 256;$i++){
    $p=& $c run hold
    if($p.maceFrame -eq 32){
        $chain+=$p.maceSwing
        Save-CrickFrame "Auto$($chain.Count)" 62
    }
}
if(($chain -join ',') -ne '1,2,1,2'){throw "Unexpected combo $chain"}
& $c run idle -Ticks 35 | Out-Null
$guard=& $c run block -Yaw 84 -X -1 -Ticks 14
if(!$guard.guard -or [Math]::Abs($guard.facing-84) -gt .01){throw 'Guard lost heading'}
Save-CrickFrame Strafe
& $c run idle -Ticks 30 -Z 1 | Out-Null
Save-CrickFrame Walk 70
& $c run idle -Ticks 20 -Z 1 -Sprint | Out-Null
Save-CrickFrame Sprint 70
& $c run jump -Ticks 15 -Z 1 | Out-Null
Save-CrickFrame Jump 70
& $c run idle -Ticks 36 | Out-Null
Save-CrickFrame Land 70
'PASS combo, crosshair strafe and movement samples'
