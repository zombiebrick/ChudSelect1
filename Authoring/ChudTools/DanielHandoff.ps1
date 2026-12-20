param([string]$Take='DanielHandoff',[switch]$Miss)
$ErrorActionPreference='Stop'
$c="$PSScriptRoot/Chud.ps1"
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$dest=Join-Path "$root/Library" $Take
if($Take -notmatch '^[A-Za-z0-9_-]+$' -or (Test-Path $dest)){throw 'Use a fresh take name'}
$s=& $c status
if($s.hero -ne 'rat' -or $s.phase -ne 'paused' -or $s.frame -ne 0){throw 'Start a fresh isolated rat worker'}
New-Item -ItemType Directory -Path $dest | Out-Null
function Save-HandoffFrame($label,$action,$ticks) {
    $state=& $c run $action -Ticks $ticks
    $shot=& $c frame hud
    if($state.frame -ne $shot.frame){throw 'HUD capture advanced the simulation'}
    Copy-Item -LiteralPath $shot.result -Destination "$dest/$label.png"
    $state | ConvertTo-Json -Compress | Add-Content "$dest/steps.jsonl"
    "$label tick $($state.frame) pack $($state.pack)"
}
Save-HandoffFrame Home idle 6
Save-HandoffFrame Lift c 6
Save-HandoffFrame Grab idle 10
Save-HandoffFrame Draw idle 15
Save-HandoffFrame Lighter idle 24
Save-HandoffFrame Light idle 24
if($Miss){
    Save-HandoffFrame Miss idle 35
    Save-HandoffFrame Return idle 17
}else{
    Save-HandoffFrame Ignite tap 8
    Save-HandoffFrame Exhale idle 20
    Save-HandoffFrame Return idle 23
}
Save-HandoffFrame Settled idle 20
$end=& $c status
if($end.pack -ne $(if($Miss){20}else{19})){throw 'Pack count mismatch'}
