param([Parameter(Mandatory)][string]$Take)
$ErrorActionPreference='Stop'
$c='./Authoring/ChudTools/Chud.ps1'
$d=New-Item -Type Directory "Docs/Champions/burger/Previews/$Take"
if((& $c status).frame -ne 0){throw 'Fresh paused burger required'}
function Save-Meal($name,$ticks,$x=0,$z=0,$action='idle'){
 & $c run $action -Ticks $ticks -X $x -Z $z | Out-Null
 Copy-Item -LiteralPath (& $c frame orbit -Yaw 166 -Pitch 6 -Distance 4).result "$d/$name.png"
 if($name -in 'Open','Stuffed','Shot','Stop'){Copy-Item -LiteralPath (& $c frame hud).result "$d/$name-hud.png"}
}
Save-Meal Run 16 .8 .6
Save-Meal Reach 23 .8 .6
Save-Meal Stop 6
Save-Meal Open 12
Save-Meal Bite 7
Save-Meal Stuffed 13
Save-Meal Swallow 33
Save-Meal Ready 28
& $c target -X 4 -Z 6 | Out-Null
Save-Meal Shot 2 0 0 hold
Save-Meal Trail 4 0 0 hold
Save-Meal Side 36 1
Save-Meal Slide 9
Save-Meal Rest 26