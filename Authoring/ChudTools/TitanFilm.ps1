param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take,[switch]$FullHunt,[switch]$Slam)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$s=& $c status
if($s.phase -ne 'paused' -or $s.frame -ne 0 -or $s.z -ne -42){throw 'Start with a fresh paused Titan Hunt'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
function Save-HuntSequence([string]$action,[int]$ticks){
    $start=(& $c status).frame
    $forward=0
    $step=& $c run $action -Ticks $ticks -Property film -Z $forward
    $paths=$step.result -split "\n"
    if($paths.Count -ne $ticks/2){throw "Expected $($ticks/2) images, received $($paths.Count)"}
    for($i=0;$i -lt $paths.Count;$i++){
        $name='{0:D4}.png' -f ($start+2+2*$i)
        Copy-Item -LiteralPath $paths[$i] -Destination (Join-Path $folder.FullName $name)
    }
    "$($step.hero) $($step.frame) $action hp=$($step.hp) clash=$($step.clash) damage=$($step.damage)"|Tee-Object -FilePath (Join-Path $folder.FullName 'timeline.txt') -Append
}
# Continuous Unity footage, two simulation ticks per output frame.
$sequence='idle 180','idle 180','idle 180','idle 180','idle 180','idle 188'
if($Slam){
    $sequence+='idle 36','hold 10','idle 94','idle 110','idle 130','idle 90'
}else{
    $sequence+='block 60','idle 38','jump 12','idle 52','hold 48'
}
foreach($line in $sequence){
    $action,$ticks=$line.Split(' ')
    Save-HuntSequence $action $ticks
}
if($FullHunt){
    for($i=0;$i -lt 12 -and (& $c status).hp -gt 0;$i++){
        Save-HuntSequence hold 90
    }
}
