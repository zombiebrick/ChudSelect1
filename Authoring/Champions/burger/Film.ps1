param([Parameter(Mandatory)][string]$Take,[switch]$Handling)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$status=& $c status
if($status.hero -ne 'burger' -or $status.phase -ne 'paused' -or $status.frame -ne 0){throw 'Start fresh paused burger'}
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a new take name'}
$d=New-Item -Type Directory "Library/$Take"
$script:n=0
function Add-BenShot($action,$count,$x=0,$z=0,[bool]$sprint=$false){
 $result=& $c run $action -Ticks $count -X $x -Z $z -Sprint:$sprint -Property film
 foreach($file in ($result.result -split "\r?\n")){
  if(!$file){continue}
  Copy-Item -LiteralPath $file -Destination (Join-Path $d.FullName ('{0:D4}.png' -f $script:n))
  $script:n++
 }
}
if($Handling){
 & $c target -X 0 -Z 6 | Out-Null
 & $c run look -Yaw 0 -Pitch 8 -Ticks 38 | Out-Null
 Add-BenShot idle 32 1
 Add-BenShot idle 44 -1 0 $true
 Add-BenShot idle 34 1
 Add-BenShot ads 32
 Add-BenShot hold 80
 Add-BenShot c 60
 Add-BenShot idle 30
 if($script:n -ne 156){throw "Unexpected frame count $script:n"}
 return
}
& $c target -X 0 -Z 15 | Out-Null
& $c run look -Yaw 147 -Pitch 9 -Ticks 1 | Out-Null
Add-BenShot idle 24
Add-BenShot idle 42 0 1
Add-BenShot idle 30 0 1 $true
Add-BenShot jump 22 0 1
Add-BenShot q 40 0 1
Add-BenShot crouch 32
Add-BenShot hold 100
Add-BenShot roll 34 1
Add-BenShot e 42
Add-BenShot c 42
Add-BenShot r 40
Add-BenShot hold 62 -1
& $c run look -Yaw 0 -Pitch 10 -Ticks 1 | Out-Null
& $c target -X 0 -Z 7 | Out-Null
Add-BenShot hold 70
Add-BenShot idle 30
if($script:n -ne 305){throw "Unexpected frame count $script:n"}
