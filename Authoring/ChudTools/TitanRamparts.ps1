# Run with the isolated review worker paused at frame zero of a fresh solo Titan Hunt.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.frame -ne 0 -or $s.hero -ne 'rat' -or $s.z -ne -42){throw 'Start with a fresh paused Daniel Titan Hunt'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-RampartFrame([string]$tag,[switch]$wide){
 if($wide){$frame=& $c frame orbit -Yaw 37 -Pitch 22 -Distance 15}else{$frame=& $c frame hud}
 Copy-Item $frame.result (Join-Path $folder.FullName "$tag.png")
}

& $c run idle -Ticks 520|Out-Null
& $c run idle -Ticks 132|Out-Null
& $c run idle -Ticks 174 -X 1 -Z .11 -Yaw 90|Out-Null
Save-RampartFrame Approach
& $c run jump -Ticks 9 -X 1 -Yaw 90|Out-Null
Save-RampartFrame Takeoff
& $c run idle -Ticks 36 -X 1 -Yaw 90|Out-Null
Save-RampartFrame Mantle
$s=& $c run idle -Ticks 40 -X 1 -Yaw 90
"climb f=$($s.frame) deck=$($s.deck) x=$($s.x) z=$($s.z)"
if($s.deck -lt 5.99){throw 'Gallery mantle failed'}
Save-RampartFrame Battlement
$s=& $c run idle -Ticks 80 -Z 1 -Yaw 90
if($s.deck -le 6){throw 'Ascending nave stair failed'}
if($s.eastStairs -lt 4 -or $s.westStairs -lt 4){throw 'Missing intact stair sections'}
Save-RampartFrame HighCourt
$s=& $c run idle -Ticks 104 -Yaw 90
Save-RampartFrame CatchNow
$before=$s.hp
$s=& $c run idle -Ticks 18 -Yaw 90
"impact f=$($s.frame) hp=$($s.hp) deck=$($s.deck) ruin=$($s.ruined[9])"
if($before -le $s.hp -or $s.ruined[9] -le 0){throw 'Unopposed nave strike failed'}
Save-RampartFrame Collapse -wide
Save-RampartFrame Underfoot
$s=& $c run idle -Ticks 72 -Yaw 90
if($s.deck -gt .1){throw 'Lost stair retained a walk surface'}
Save-RampartFrame Fallen
Save-RampartFrame Wreckage -wide
if($s.eastStairs -ne 0 -or $s.westStairs -lt 4){throw "Mirror mismatch. East $($s.eastStairs) west $($s.westStairs)"}
