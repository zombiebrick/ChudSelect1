# Use on a fresh paused pickle worker owned by the caller.
param([string]$Take='BlockReview')
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$state=& $c status
if($state.hero -ne 'pickle' -or $state.frame -ne 0 -or $state.phase -ne 'paused'){throw 'Expected fresh paused Sloan training'}
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-GuardFrame([string]$name){
    $path=(& $c frame).result
    Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName "$name.png")
}
& $c target -Z 2.4 | Out-Null
& $c run idle -Ticks 90 | Out-Null
Save-GuardFrame 'Baseline'
$blocks=0
foreach($attack in 'Chomp','Swing','Slam'){
    & $c run drill -Ticks 78 | Out-Null
    Save-GuardFrame "$attack-Windup"
    & $c run idle -Ticks 4 | Out-Null
    $start=& $c run block -Ticks 15
    if($start.blocks -ne $blocks -or $start.clash -ne 68 -or $start.hp -ne 2160){throw "Guard failed for $attack"}
    Save-GuardFrame "$attack-Start"
    & $c run idle -Ticks 21 | Out-Null
    Save-GuardFrame "$attack-Gather"
    & $c run idle -Ticks 11 | Out-Null
    Save-GuardFrame "$attack-Drive"
    $contact=& $c run idle -Ticks 7
    $blocks++
    if($contact.blocks -ne $blocks -or $contact.clash -ne 29 -or $contact.hp -ne 2160){throw "Contact failed for $attack"}
    Save-GuardFrame "$attack-Contact"
    & $c run idle -Ticks 12 | Out-Null
    Save-GuardFrame "$attack-Bind"
    & $c run idle -Ticks 10 | Out-Null
    Save-GuardFrame "$attack-Recoil"
    $release=& $c run idle -Ticks 12
    if($release.blocks -ne $blocks -or $release.clash -ne 0 -or $release.lockout -ne 115){throw "Release failed for $attack"}
    Save-GuardFrame "$attack-Release"
}
$miss=& $c run idle -Ticks 220
if($miss.blocks -ne 3 -or ($miss.maxHp-$miss.hp) -ne 145){throw 'Expected an unguarded Q'}
Save-GuardFrame 'Slam-Missed'
& $c run drill | Out-Null
$held=& $c run block -Ticks 240
if($held.stamina -ne 0 -or !$held.guard){throw 'Guard did not last four seconds'}
$empty=& $c run block -Ticks 1
if($empty.guard -or $empty.lockout -ne 120){throw 'No exhaustion'}
$ready=& $c run idle -Ticks 120
if($ready.guard -or $ready.lockout -or $ready.stamina -ne 240){throw 'No recovery'}
$folder.FullName
