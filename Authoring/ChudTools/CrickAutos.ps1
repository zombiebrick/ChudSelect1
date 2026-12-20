param([string]$Take='CrickAutos')
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a fresh review name'}
$s=& $c status
if($s.hero -ne 'kaiser' -or $s.phase -ne 'paused' -or $s.frame){throw 'Expected fresh Crick'}
$d=New-Item -Type Directory "$PSScriptRoot/../../Library/$Take"
& $c target -Z 3.65|Out-Null
& $c run idle -Ticks 70 |Out-Null
for($i=0;$i -lt 290;$i++){
    $key=if($i -lt 225){'hold'}else{'idle'}
    $s=& $c run $key
    if($s.maceFrame -eq 32){"Contact $($s.maceSwing) at $i"}
    $p=(& $c frame).result
    Copy-Item $p (Join-Path $d.FullName ('{0:D3}.png' -f $i))
}
if($s.maceFrame -ne -1 -or $s.hits -ne 4){throw 'Expected four settled hits'}
$d.FullName