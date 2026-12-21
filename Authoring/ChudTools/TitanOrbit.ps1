# Isolated, paused titan-rat. The bridge samples the rendered orbit after each tick.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Take)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$d=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
$s=& $c status
if($s.frame -ne 0 -or $s.huntTick -ne -1088 -or $s.hero -ne 'rat'){throw 'Expected fresh titan-rat'}
function Measure-Orbit($Name,$Action,$Ticks,$Yaw=0,$Pitch=14,$X=0,$Z=0){
    $result=& $c run $Action -Ticks $Ticks -Yaw $Yaw -Pitch $Pitch -X $X -Z $Z -Property camera
    $rows=@($result.result|ConvertFrom-Csv)
    if($rows.Count -ne $Ticks){throw "$Name missing camera data ($($rows.Count)/$Ticks)"}
    $result.result|Set-Content "$($d.FullName)/$Name.csv"
    # Only theft, reaction and ridge cut. Both claws share a continuous take.
    $continuous=$rows|Where-Object {[int]$_.tick -notin -770,-520,-402}
    $peak=($continuous|Measure-Object -Property degrees -Maximum).Maximum
    "$Name peak=$peak yaw=$($rows[-1].yaw) pitch=$($rows[-1].pitch) boom=$($result.boom)"|Tee-Object -FilePath "$($d.FullName)/summary.txt" -Append
    Copy-Item (& $c frame).result "$($d.FullName)/$Name.png"
    if($peak -gt 7){throw "$Name angular step $peak degrees"}
    if($Name -in 'Quarter','Low','High','Running','Return','Hammer'){
        $expectedYaw=($Yaw+360)%360
        $expectedPitch=if($Name -in 'Return','Hammer'){10}else{$Pitch}
        $errorYaw=[Math]::Abs([double]$rows[-1].yaw-$expectedYaw)
        if([Math]::Min($errorYaw,360-$errorYaw) -gt 1 -or [Math]::Abs([double]$rows[-1].pitch-$expectedPitch) -gt 1){
            throw "$Name did not settle on the requested heading"
        }
    }
    if($Name -eq 'Return' -and ($rows|Measure-Object -Property metres -Maximum).Maximum -gt .1){
        throw 'Camera jumped returning from the transformation'
    }
}
Measure-Orbit Walk idle 300
Measure-Orbit Court idle 450
Measure-Orbit Gate idle 450
Measure-Orbit Wall masonry 1
Measure-Orbit Facing look 10 0 14
Measure-Orbit Quarter look 60 90 32
Measure-Orbit Low look 60 -30 -35
Measure-Orbit High look 41 60 70
Measure-Orbit Running look 60 0 10 0 1
Measure-Orbit Await idle 226
Measure-Orbit Stage finishclaw 1
Measure-Orbit Hit q 1
if((& $c status).reactionAge -ne 0){throw 'Q missed the staged claw'}
Measure-Orbit Anger idle 240
Measure-Orbit SecondGreen idle 126
Measure-Orbit SecondStage finishclaw 1
Measure-Orbit SecondHit tap 1
if((& $c status).mutationAge -ne 0){throw 'Second green claw missed'}
Measure-Orbit Fury idle 252
Measure-Orbit Growth idle 210
Measure-Orbit Mutation idle 258
Measure-Orbit Return idle 30
Measure-Orbit Hammer idle 168
