# From paused fresh titan-rat in the isolated worker, see Docs/Tools/README.md.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot Chud.ps1
$s=& $c status
if($s.frame -ne 0 -or $s.huntTick -ne -1088 -or $s.hero -ne 'rat'){throw 'Expected fresh titan-rat'}
$d=New-Item -ItemType Directory (Join-Path $PSScriptRoot "../../Library/$Take")
foreach($n in 600,600,410){& $c run idle -Ticks $n|Out-Null}
function Get-FlightView($name,$id,$prop='inspection',$action='hud'){
$s=& $c frame $action -Property $prop -Id $id
Copy-Item $s.result "$d/$name.png"
"$name $($s.frame) $($s.huntTick) $($s.hp) $($s.eyeY) $($s.cameraYaw)"|Add-Content "$d/trace.txt"
}
Get-FlightView base 0 inspection idle
Get-FlightView pause 1
Get-FlightView panel 1 panel
Get-FlightView inPanel 3
Get-FlightView aloft 5
Get-FlightView moving 8
Get-FlightView back 1
Get-FlightView returned 1 inspection idle
Get-FlightView protected 2
& $c run idle -Ticks 56|Out-Null
Get-FlightView impact 2
Get-FlightView unprotected 0
& $c run idle -Ticks 360|Out-Null
Get-FlightView after 0
$rows=@{}
foreach($line in Get-Content "$d/trace.txt"){
    $cells=$line.Split(' ')
    $rows[$cells[0]]=$cells
}
foreach($name in 'pause','panel','inPanel','aloft','moving','back','returned'){
    if($rows[$name][2] -ne $rows.base[2] -or $rows[$name][3] -ne $rows.base[3]){throw "Fight advanced during $name"}
}
if([double]$rows.moving[4]-[double]$rows.base[4] -lt 7.99){throw 'Camera did not rise'}
if($rows.back[4] -ne $rows.base[4] -or $rows.back[5] -ne $rows.base[5]){throw 'Camera did not return'}
if([double]$rows.impact[3] -lt [double]$rows.protected[3]){throw 'Damage while protected'}
if([double]$rows.after[3] -ge [double]$rows.unprotected[3]){throw 'Damage did not resume'}
$d.FullName
