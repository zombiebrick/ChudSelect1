param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$status=& $c status
if($status.hero -ne 'burger' -or $status.phase -ne 'paused' -or $status.frame -ne 0){throw 'Start fresh paused burger'}
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a new take name'}
$d=New-Item -Type Directory "Library/$Take"
& $c target -X 0 -Z 8 | Out-Null
$script:n=0
function Add-BenFrames($action,$frames,$x=0,$z=0){
 for($i=0;$i -lt $frames;$i++){
  $key=if($i -eq 0 -or $action -eq 'hold'){$action}else{'idle'}
  $s=& $c run $key -Ticks 5 -X $x -Z $z
  $s.frame | Add-Content "$d/frames.txt"
  Copy-Item -LiteralPath (& $c frame hud).result -Destination (Join-Path $d.FullName ('{0:D4}.png' -f $script:n))
  $script:n++
 }
}
Add-BenFrames q 15
Add-BenFrames e 25
Add-BenFrames c 15
Add-BenFrames r 9
Add-BenFrames hold 23
Add-BenFrames hold 12 .35
Add-BenFrames hold 12 -.35
Add-BenFrames q 9
if($script:n -ne 120){throw "Unexpected frame count $script:n"}
