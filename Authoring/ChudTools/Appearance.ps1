# Use a fresh isolated titan-rat at frame 0. The action IDs match the F1 row order.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot Chud.ps1
$d=New-Item -ItemType Directory (Join-Path $PSScriptRoot "../../Library/$Take")
$start=& $c status
if($start.frame -ne 0 -or $start.huntTick -ne -1088 -or $start.hero -ne 'rat'){throw 'Expected fresh titan-rat'}
function Save-Display($name){
    $before=& $c status
    foreach($id in 0..6){Copy-Item (& $c frame -Property preset -Id $id).result "$d/$name$id.png"}
    Copy-Item (& $c frame -Property compare -Id 1).result "$d/$name-original.png"
    Copy-Item (& $c frame -Property compare -Id 0).result "$d/$name-return.png"
    Copy-Item (& $c frame hud -Property panel -Id 1).result "$d/$name-panel.png"
    Copy-Item (& $c frame hud -Property panel -Id 0).result "$d/$name-closed.png"
    $after=& $c status
    if($before.frame -ne $after.frame -or $before.hp -ne $after.hp){throw "Preview stepped combat at $name"}
    if((Get-FileHash "$d/${name}0.png").Hash -eq (Get-FileHash "$d/${name}5.png").Hash){throw "Unchanged render at $name"}
}
& $c run idle -Ticks 600|Out-Null
& $c run idle -Ticks 600|Out-Null
Save-Display 'Court'
& $c frame -Property preset -Id 0|Out-Null
foreach($id in 1..6){Copy-Item (& $c frame -Property adjust -Id $id).result "$d/step$id.png"}
& $c run idle -Ticks 410|Out-Null
Save-Display 'Strike'
foreach($h in 'rat','aram-rat'){
    & $c stop|Out-Null
    & $c play -Hero $h -Timeout 300|Out-Null
    & $c run forward -Yaw 0 -Pitch 14 -Ticks 48|Out-Null
    Save-Display $h
}
& $c frame -Property preset -Id 0|Out-Null
$d.FullName
