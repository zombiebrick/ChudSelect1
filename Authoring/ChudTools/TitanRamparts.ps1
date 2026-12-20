# Run with the isolated review worker paused at frame zero of a fresh solo Titan Hunt.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.frame -ne 0 -or $s.hero -ne 'rat' -or $s.z -ne -14){throw 'Start with a fresh paused Daniel Titan Hunt'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-RampartFrame([string]$tag,[switch]$wide){
 if($wide){$frame=& $c frame orbit -Yaw 37 -Pitch 22 -Distance 15}else{$frame=& $c frame hud}
 Copy-Item $frame.result (Join-Path $folder.FullName "$tag.png")
}

& $c run idle -Ticks 78 -Z -1 | Out-Null
& $c run idle -Ticks 467 | Out-Null
& $c run idle -Ticks 56 |Out-Null
Save-RampartFrame Approach
& $c run idle -Ticks 28 -X 1 -Z .77 |Out-Null
& $c run idle -Ticks 95 -X 1 -Z .77|Out-Null
Save-RampartFrame Mantle2
$s=& $c run idle -Ticks 46 -X 1 -Z .77
"climb f=$($s.frame) x=$($s.x) z=$($s.z) hp=$($s.hp)"
Save-RampartFrame Battlement
& $c run idle -Ticks 190|Out-Null
Save-RampartFrame HighCourt -wide
$s=& $c run idle -Ticks 21
"high ground f=$($s.frame) hp=$($s.hp)"
$before=$s.hp
Save-RampartFrame CatchNow
$s=& $c run idle -Ticks 36
"collapse f=$($s.frame) hp=$($s.hp)"
if([math]::Abs($before-$s.hp-605) -gt .01){throw "Missed rooftop slam at frame $($s.frame)"}
Save-RampartFrame Collapse -wide
Save-RampartFrame Underfoot
& $c run idle -Ticks 51|Out-Null
Save-RampartFrame Fallen


