param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take,[switch]$FullHunt,[switch]$Ride)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.frame -ne 0 -or $s.z -ne -14){throw 'Start with a fresh paused Titan Hunt'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-HuntSequence([string]$action,[int]$ticks){
    $start=(& $c status).frame
    $forward=if($Ride -and $start -eq 828){1}else{0}
    $step=& $c run $action -Ticks $ticks -Property film -Z $forward
    $paths=$step.result -split "\n"
    if($paths.Count -ne $ticks/2){throw "Expected $($ticks/2) images, received $($paths.Count)"}
    for($i=0;$i -lt $paths.Count;$i++){
        $name='{0:D4}.png' -f ($start+2+2*$i)
        Copy-Item -LiteralPath $paths[$i] -Destination (Join-Path $folder.FullName $name)
    }
    "$($step.hero) $($step.frame) $action hp=$($step.hp) clash=$($step.clash) damage=$($step.damage)"|Tee-Object -FilePath (Join-Path $folder.FullName 'timeline.txt') -Append
}
if($Ride){
    & $c run idle -Ticks 210|Out-Null
    Save-HuntSequence idle 360
    & $c run idle -Ticks 108|Out-Null
    foreach($step in 'idle 50','block 60','idle 38','jump 2','idle 110','hold 32','idle 106','idle 106','idle 42'){
        $action,$count=$step.Split(' ')
        Save-HuntSequence $action $count
        $tick=(& $c status).frame
        if($tick -in 826,938,1182){
            Copy-Item (& $c frame hud).result (Join-Path $folder.FullName "View$tick.png")
        }
    }
    Copy-Item (& $c frame orbit -Yaw 74 -Pitch 16 -Distance 18).result (Join-Path $folder.FullName "Arm.png")
    return
}
& $c run idle -Ticks 156|Out-Null
Save-HuntSequence idle 266
& $c run idle -Ticks 76|Out-Null
Save-HuntSequence block 110
Save-HuntSequence idle 52
& $c run idle -Ticks 224|Out-Null
Save-HuntSequence block 100
Save-HuntSequence idle 56
if($FullHunt){
    foreach($step in 'hold 78','q 40','hold 40','idle 94','block 60','idle 60','hold 84','q 36','hold 66','idle 54','block 60','idle 44','hold 74','q 32','idle 124'){
        $action,$count=$step.Split(' ')
        Save-HuntSequence $action $count
    }
    Copy-Item (& $c frame hud).result (Join-Path $folder.FullName 'Result.png')
}

