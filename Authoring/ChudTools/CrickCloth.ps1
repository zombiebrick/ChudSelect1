param([string]$Take='CrickCloth')
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a new take name'}
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.phase -ne 'paused'){throw 'Paused Crick required'}
$d=New-Item -Type Directory "$PSScriptRoot/../../Library/$Take"
function Save-MantleFrame($n,$yaw,$pitch,$distance) {
    $p=(& $c frame orbit -Yaw $yaw -Pitch $pitch -Distance $distance).result
    Copy-Item $p (Join-Path $d.FullName ('{0:D3}.png' -f $n))
}
# Return to the open part of the arena so sprint never runs into the boundary.
if($s.z -gt -5){
    & $c run idle -Z -1 -Ticks ([int](($s.z+6)*13.636)) |Out-Null
}
& $c target -X -9 -Z -6 |Out-Null
& $c run idle -Ticks 78 | Out-Null
# Two complete idle loops. The second is viewed from behind.
for($i=0;$i -lt 240;$i++){
    & $c run idle -Ticks 2 |Out-Null
    if($i -lt 120){Save-MantleFrame $i 166 4 7.8}
    else{Save-MantleFrame $i 5 9 7.8}
}
for($i=240;$i -lt 360;$i++){
    $face=if($i -lt 298){0}else{[Math]::Min(180,($i-298)*15)}
    $walk=if($i -lt 278){1}elseif($i -gt 310 -and $i -lt 340){-1}else{0}
    $s=& $c run idle -Yaw $face -Z $walk -Ticks 2 -Sprint:($i -ge 260 -and $i -lt 278)
    if($i -eq 278 -and $s.z -lt 1){throw 'Expected clear sprint lane'}
    Save-MantleFrame $i 32 10 9.7
}
$d.FullName