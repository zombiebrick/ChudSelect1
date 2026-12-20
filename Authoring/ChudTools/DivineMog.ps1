# One review frame per two simulation ticks. Leave the worker muted.
param([string]$Take='DivineMog')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 0 -or $s.phase -ne 'paused'){throw 'Requires fresh paused Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $PSScriptRoot '../../Library/AramReview/Bridge.log'
& $c target -Z 3.55 |Out-Null
& $c run idle -Ticks 35|Out-Null
& $c run hold -Ticks 90|Out-Null
$s=& $c run idle -Ticks 80
if($s.hits -ne 2 -or $s.mog -ne 192){throw "Initial meter $($s.mog) hits $($s.hits)"}
$offset=(Get-Item $log).Length
$chain=@()
for($n=0;$n -lt 480;$n++){
    $key='idle';$step=0;$side=0
    if($n -lt 80){
        $yaw=-53-.23*$n;$pitch=28;$distance=10.8
        if($n -lt 45){$key='hold'}
        if($n -lt 32){$side=if($n -lt 16){.65}else{-.65}}
    }elseif($n -lt 188){
        $yaw=64+.15*($n-80);$pitch=14;$distance=13.6
        if($n -lt 120){$key='charge';$step=.7}
    }elseif($n -lt 290){
        $yaw=133-.23*($n-188);$pitch=12;$distance=10.7
        if($n -eq 188){$key='e'}
        if($n -gt 205 -and $n -lt 264){$side=.75}
    }elseif($n -lt 341){
        $yaw=-149-.36*($n-290);$pitch=6;$distance=8.5
        if($n -eq 290){$key='c'}
    }elseif($n -lt 414){
        if($n -eq 341){& $c target -Z 3.55|Out-Null}
        if($n -lt 384){$key='hold'}
        if($n -ge 376 -and $n -lt 406){$side=if($n -lt 391){-.7}else{.7}}
        $yaw=-61-.17*($n-341);$pitch=28;$distance=11
    }else{
        if($n -eq 414){$key='q'}
        $yaw=63+.28*($n-414);$pitch=16;$distance=13.8
    }
    $s=& $c run $key -Ticks 2 -X $side -Z $step
    if($n -eq 119 -and ($s.maceFrame -ne 39 -or $s.hits -ne 4)){throw "Held Q failed $($s.maceFrame)"}
    if($n -eq 187 -and $s.hits -ne 5){throw 'No contact on released Q'}
    if($n -eq 288 -and ($s.mog -ne 1200 -or $s.divine)){throw "Drink failed $($s.mog)"}
    if($n -eq 295 -and !$s.divine){throw 'C failed'}
    if($n -in 119,138,240,285,295,340,415,479){"$n hits=$($s.hits) damage=$($s.damage) mog=$($s.mog) divine=$($s.divine) pos=$($s.x),$($s.z) frame=$($s.maceFrame)"}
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

