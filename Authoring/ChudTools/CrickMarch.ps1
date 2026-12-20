# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='CrickMarch')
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
for($n=0;$n -lt 494;$n++){
    $key='idle';$step=0;$side=0
    $dash=$false;$yaw=106;$pitch=21;$distance=9.7
    if($n -lt 220){
        $yaw=138-.37*$n
        if($n -lt 192){$key='hold'}
        if($n -eq 185){$key='c'}
        if($n -eq 193){$key='q'}
        if($n -ge 191){$distance=12.6}
    }elseif($n -lt 379){
        $yaw=142-.21*($n-220)
        if($n -eq 262){$key='e'}
        if($n -gt 265 -and $n -lt 338){$key='hold'}
    }elseif($n -lt 404){$key='block';$yaw=146;$pitch=10;$distance=8}
    else{$step=1;$dash=$n -ge 449;$yaw=105;$distance=9}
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
