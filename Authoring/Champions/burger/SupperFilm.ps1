param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$status=& $c status
if($status.hero -ne 'burger' -or $status.phase -ne 'paused' -or $status.frame -ne 0){throw 'Start fresh paused burger'}
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a new take name'}
$d=New-Item -Type Directory "Library/$Take"
$script:n=0
function Add-Shot($key,$ticks,$az,$distance,$height=0,$x=0,$z=0,[bool]$fast=$false){
 $r=& $c run $key -Ticks $ticks -X $x -Z $z -Sprint:$fast -Property orbitFilm -Id $az -Distance $distance -Value $height -Pitch 5
 foreach($file in ($r.result -split "\r?\n")){
  if(!$file){continue}
  Copy-Item -LiteralPath $file -Destination (Join-Path $d.FullName ('{0:D4}.png' -f $script:n))
  $script:n++
 }
}
& $c target -X -4 -Z 8 | Out-Null
Add-Shot idle 40 137 3.85 0 .8 .6
Add-Shot idle 6 137 3.85
Add-Shot idle 88 168 1.7 .78
Add-Shot idle 52 100 4 0 0 1
Add-Shot idle 60 126 4.15 0 0 1 $true
Add-Shot idle 30 126 4.15
Add-Shot idle 36 155 4 0 -1
Add-Shot idle 30 155 4
& $c target -X 0 -Z 19 | Out-Null
Add-Shot hold 60 64 4.55
Add-Shot idle 18 64 4.55
if($script:n -ne 210){throw "Unexpected frame count $script:n"}