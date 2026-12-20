# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickAction',[switch]$DrinkOnly)
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 1029 -or $s.phase -ne 'paused'){throw 'Requires finished CrickDrop'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $PSScriptRoot '../../Library/AramReview/Bridge.log'
& $c target -Z 3.55 |Out-Null
& $c run idle -Ticks 12|Out-Null
$offset=(Get-Item $log).Length

$end=if($DrinkOnly){366}else{562}
for($n=262;$n -lt $end;$n++){
    $key='idle';$step=0;$side=0
    $dash=$false;$yaw=106;$pitch=21;$distance=9.7
    if($n -lt 379){
        $yaw=142-.21*($n-220)
        if($n -eq 262){$key='e'}
        if($n -gt 265 -and $n -lt 338){$key='hold'}
    }elseif($n -lt 404){$key='crouch';$yaw=146;$pitch=10;$distance=8}
    else{
        $key=if($n -lt 421){'crouch'}elseif($n -eq 464 -or $n -eq 493){'jump'}else{'idle'}
        $step=if($n -lt 522){1}else{0};$dash=$n -ge 437;$yaw=105;$distance=10
        if($n -eq 522){$key='q'}
        if($n -ge 522){$distance=13}
    }
    $s=& $c run $key -Ticks 2 -X $side -Z $step -Sprint:$dash
    if($n%10 -eq 0 -or $n -in 185,193,202,262,281,297,313,360,397,493){"$n hits=$($s.hits) damage=$($s.damage) mog=$($s.mog) divine=$($s.divine) guard=$($s.guard) frame=$($s.maceSwing)/$($s.maceFrame) z=$($s.z)"}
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


