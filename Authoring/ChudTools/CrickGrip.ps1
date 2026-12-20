# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickGrip')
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
$chain=@()
for($n=0;$n -lt 354;$n++){
    $key='idle';$step=0;$side=0
    if($n -lt 150){
        $yaw=-47-.30*$n;$pitch=28;$distance=10.7
        if($n -lt 114){$key='hold'}
    }elseif($n -lt 240){
        if($n -eq 150){
            & $c target -Z 7.2 | Out-Null
            $key='q'
        }
        $yaw=53+.15*($n-150);$pitch=18;$distance=15.8
    }else{
        $yaw=142-.15*($n-240);$pitch=11;$distance=9.7
        if($n -eq 240){$key='e'}
        if($n -gt 259 -and $n -lt 320){$side=.75}
    }
    $s=& $c run $key -Ticks 2 -X $side -Z $step
    if($n -eq 149 -and $s.hits -ne 4){throw "Auto hits $($s.hits)"}
    if($n -eq 185 -and $s.hits -ne 5){throw "Q missed 7.20 m target"}
    if($n -in 149,185,252,314,331,352){"$n hits=$($s.hits) damage=$($s.damage) mog=$($s.mog) pos=$($s.x),$($s.z) frame=$($s.maceFrame)"}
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


