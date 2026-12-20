# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickClick')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 0 -or $s.phase -ne 'paused'){throw 'Requires fresh paused Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $PSScriptRoot '../../Library/AramReview/Bridge.log'
& $c target -Z 3.55 |Out-Null
& $c run idle -Ticks 35|Out-Null

$offset=(Get-Item $log).Length

for($n=0;$n -lt 199;$n++){
    # Repeated separate clicks, then a late re-entry, all from a fixed aim.
    $key='idle'
    if($n -le 80 -and ($n%5 -eq 0 -or $n%7 -eq 2)){$key='tap'}
    if($n -eq 114){$key='tap'}
    if($n -eq 159){$key='q'}
    $yaw=117-.25*$n;$pitch=19
    $distance=if($n -lt 145){9.6}else{12.6}
    $s=& $c run $key -Ticks 2
    if($n%5 -eq 0 -or $n -eq 198){"$n hits=$($s.hits) damage=$($s.damage) mog=$($s.mog) frame=$($s.maceSwing)/$($s.maceFrame)"}
    $path=(& $c frame orbit -Yaw $yaw -Pitch $pitch -Distance $distance).result
    Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName ('{0:D3}.png' -f $n))
}
$stream=[IO.File]::Open($log,'Open','Read','ReadWrite')
try {
    $stream.Position=$offset
    $reader=[IO.StreamReader]::new($stream)
    ($reader.ReadToEnd() -split "\r?\n") | Where-Object {$_ -match '^\[CrickCue\] '} | Set-Content (Join-Path $folder.FullName cues.txt) -Encoding ascii
} finally {$stream.Dispose()}
if($s.hits -ne 5){throw "Expected four cuts and a Q, got $($s.hits)"}
$folder.FullName


