# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickTank')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 0 -or $s.phase -ne 'paused'){throw 'Requires fresh paused Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $PSScriptRoot '../../Library/AramReview/Bridge.log'
$offset=(Get-Item $log).Length
& $c target -Z 4.75 -X 0.65 |Out-Null
& $c run idle -Ticks 35 |Out-Null
$chain=@()
for($n=0;$n -lt 480;$n++){
    $key='idle';$step=0;$sprint=$false
    if($n -lt 96){
        $yaw=58+.18*$n;$pitch=16;$distance=13.8
        if($n -eq 6){$key='q'}
    }elseif($n -lt 247){
        if($n -eq 96){& $c target -Z 3.65 |Out-Null}
        if($n -lt 211){$key='hold'}
        $yaw=-56-.14*($n-96);$pitch=34;$distance=10.8
    }elseif($n -lt 340){
        if($n -eq 247){$key='e'}
        if($n -eq 305){$key='c'}
        $yaw=139-.22*($n-247);$pitch=22;$distance=14.4
    }else{
        if($n -eq 340){& $c target -X -7 -Z -8 |Out-Null}
        $yaw=133-.46*($n-340);$pitch=10;$distance=10.8
        if($n -ge 366 -and $n -lt 459){$step=1}
        $sprint=$n -ge 411 -and $n -lt 445
        if($n -eq 424){$key='jump'}
    }
    $s=& $c run $key -Ticks 2 -Sprint:$sprint -Z $step
    if($n -eq 39 -and ($s.hits -ne 1 -or $s.maceFrame -ne 67)){throw "Q clock $($s.maceFrame) hits $($s.hits)"}
    if($n -eq 271 -and ($s.maceSwing -ne 3 -or $s.maceFrame -ne 49)){throw 'E clock failed'}
    if($s.maceFrame -in 32,33 -and $s.maceSwing -in 1,2){$chain+=$s.maceSwing;"Swing $($s.maceSwing) at $n"}
    $path=(& $c frame orbit -Yaw $yaw -Pitch $pitch -Distance $distance).result
    Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName ('{0:D3}.png' -f $n))
}
$stream=[IO.File]::Open($log,'Open','Read','ReadWrite')
try {
    $stream.Position=$offset
    $reader=[IO.StreamReader]::new($stream)
    ($reader.ReadToEnd() -split "\r?\n") | Where-Object {$_ -match '^\[CrickCue\] '} | Set-Content (Join-Path $folder.FullName cues.txt) -Encoding ascii
} finally {$stream.Dispose()}
if(($chain -join ',') -ne '1,2,1,2'){throw "Invalid chain $chain"}
$folder.FullName
