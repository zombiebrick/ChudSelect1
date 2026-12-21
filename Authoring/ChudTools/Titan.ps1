# Run in a fresh isolated titan-rat worker. Stage both green breaks with health refills.
# Sweep and dive controls use the same input path as normal Play.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take,[switch]$Film,[switch]$Entrance)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.hero -ne 'rat' -or $s.frame -ne 0 -or $s.phase -ne 'paused' -or $s.z -ne -42){throw 'Expected fresh titan-rat'}
$dir=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$log=Join-Path $dir.FullName 'timeline.txt'
function Step-Hunt([int]$Ticks,[string]$Action='idle',[float]$Z=0,[switch]$Record){
    $property=if($Record){'film'}else{''}
    $script:s=& $c run $Action -Ticks $Ticks -Z $Z -Property $property
    "$($s.frame) $Action mutation=$($s.mutationAge) hp=$($s.hp) boss=$($s.bossHp) brood=$($s.broodAlive) z=$($s.z)"|Add-Content $log
    if($Record){
        $paths=$s.result -split "\n"
        if($paths.Count -ne $Ticks/2){throw 'Missing film frames'}
        foreach($path in $paths){
            Copy-Item -LiteralPath $path -Destination (Join-Path $dir.FullName ('f{0:000}.png' -f $script:index))
            $script:index++
        }
    }
}
function Save-Hunt([string]$Tag){
    Copy-Item -LiteralPath (& $c frame hud).result -Destination (Join-Path $dir.FullName "$Tag.png")
}
$index=0
Save-Hunt Passage
Step-Hunt 150 -Record:$Entrance
Save-Hunt Walk
Step-Hunt 150 -Record:$Entrance
Save-Hunt Arrival
foreach($tick in 420,540,660,780,900,1020){
    Step-Hunt 120 -Record:$Entrance
    Save-Hunt "Court$tick"
}
Step-Hunt 68 -Record:$Entrance
Save-Hunt Reveal
Step-Hunt 112 -Record:$Entrance
Save-Hunt Gate
Step-Hunt 160 -Record:$Entrance
if($s.broodAlive -lt 1){throw 'Scouts missing'}
Save-Hunt Scouts
Step-Hunt 298 -Record:$Entrance
Step-Hunt 1 finishclaw
Step-Hunt 1 q
if($s.reactionAge -ne 0){throw 'Chomp missed the first green claw'}
Step-Hunt 156 -Record:$Film
Save-Hunt FirstBreak
Step-Hunt 210 -Record:$Film
Step-Hunt 1 finishclaw
Step-Hunt 1 tap
if($s.mutationAge -ne 0){throw 'Second green claw missed'}
foreach($age in 62,140,164,204,252,282,330,360,426,434,450,526,588,598,612,696,732){
    if($age -eq 450 -or $age -eq 612){
        $hp=$s.hp
        Step-Hunt 2 roll -1 -Record:$Film
    }
    Step-Hunt ($age-$s.mutationAge) -Record:$Film
    if($s.mutationAge -ne $age){throw "Missed mutation sample $age"}
    if(($age -eq 450 -or $age -eq 612) -and $s.hp -lt $hp){throw "Failed dodge at $age"}
    if(!$Film -or $age -in 164,282,426,450,588,612,696,732){Save-Hunt "m$age"}
}
Get-Content $log
