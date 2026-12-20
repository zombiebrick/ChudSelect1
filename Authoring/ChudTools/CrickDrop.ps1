# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickDrop')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 0 -or $s.phase -ne 'paused'){throw 'Requires fresh paused Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $PSScriptRoot '../../Library/AramReview/Bridge.log'
& $c target -Z 3.55 |Out-Null
& $c run idle -Ticks 35|Out-Null
& $c run hold -Ticks 310|Out-Null
$offset=(Get-Item $log).Length
$chain=@()
for($n=0;$n -lt 342;$n++){
    $key='idle';$step=0;$side=0
    $yaw=134-.20*$n;$pitch=17;$distance=9.9
    if($n -lt 30){$key='hold'}
    if($n -eq 30){$key='c'}
    if($n -eq 38){$key='q'}
    if($n -ge 38 -and $n -lt 125){$distance=12.8}
    if($n -gt 125){$yaw=108+22*[math]::Sin(($n-125)*.027);$distance=8.6}
    if($n -ge 218 -and $n -lt 302){$key='hold'}
    $s=& $c run $key -Ticks 2
    if($n%10 -eq 0 -or $n -in 30,38,96,183,218,234,270,306,341){"$n hits=$($s.hits) damage=$($s.damage) mog=$($s.mog) divine=$($s.divine) flex=$($s.flex) frame=$($s.maceSwing)/$($s.maceFrame)"}
    $path=(& $c frame orbit -Yaw $yaw -Pitch $pitch -Distance $distance).result
    Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName ('{0:D3}.png' -f $n))
}
$stream=[IO.File]::Open($log,'Open','Read','ReadWrite')
try {
    $stream.Position=$offset
    $reader=[IO.StreamReader]::new($stream)
    ($reader.ReadToEnd() -split "\r?\n") | Where-Object {$_ -match '^\[CrickCue\] '} | Set-Content (Join-Path $folder.FullName cues.txt) -Encoding ascii
} finally {$stream.Dispose()}
$folder.FullName

