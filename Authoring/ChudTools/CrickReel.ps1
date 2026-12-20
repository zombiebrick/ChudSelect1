param([string]$Take='CrickReel')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.frame -ne 0){throw 'Requires fresh Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-CrickPose($n,$yaw,$distance){
    $pitch=if($n -ge 132 -and $n -lt 270){32}else{16}
    $file=(& $c frame orbit -Yaw $yaw -Pitch $pitch -Distance $distance).result
    Copy-Item -LiteralPath $file -Destination (Join-Path $folder.FullName ('{0:D3}.png' -f $n))
}
& $c target -Z 3.7 -X 1.65 | Out-Null
& $c run idle -Ticks 35 | Out-Null
for($n=0;$n -lt 132;$n++){
    $key=if($n -eq 15){'q'}else{'idle'}
    $s=& $c run $key -Ticks 1
    if($n -eq 68 -and $s.maceFrame -ne 53){throw 'Unexpected Q lead'}
    Save-CrickPose $n (61+(.49/3)*$n) 13.3
}
& $c target -Z 3.65 | Out-Null
& $c run idle -Ticks 24 | Out-Null
for($n=132;$n -lt 270;$n++){
    $key=if($n -lt 220){'hold'}else{'idle'}
    $s=& $c run $key -Ticks 1
    if($s.maceFrame -eq 18){Add-Content -LiteralPath (Join-Path $folder.FullName hits.txt) -Value $n -Encoding Ascii;"Hit $($s.maceSwing) at $n"}
    Save-CrickPose $n (-48-(.49/3)*($n-132)) 11.2
}
if($s.maceFrame -ne -1){throw 'Combo did not settle before movement'}
& $c target -X -6 -Z -8 | Out-Null
& $c run idle -Ticks 15 | Out-Null
for($n=270;$n -lt 417;$n++){
    $key=if($n -eq 339){'jump'}else{'idle'}
    $step=if($n -lt 393){1}else{0}
    $s=& $c run $key -Ticks 1 -Sprint:($n -ge 306 -and $n -lt 357) -Z $step
    Save-CrickPose $n (119-(.58/3)*($n-270)) 11.3
}
for($n=417;$n -lt 567;$n++){
    $key=if($n -eq 424){'e'}elseif($n -eq 494){'c'}else{'idle'}
    $s=& $c run $key -Ticks 1
    Save-CrickPose $n (-148+.22*($n-417)) 13.3
}
$folder.FullName
