param([string]$Folder='Docs/Champions/burger/Previews')
$ErrorActionPreference='Stop'
foreach($pair in @('CamBefore CrabBefore','CamAfter CrabAfter','CamAfter ratMatch','CamAfter pickleMatch','CamAfter kaiserMatch')){
 $first,$second=$pair.Split(' ')
 if(!(Test-Path "$Folder/$second/Free.csv")){continue}
 $rows=foreach($name in 'Start','Right','Left','Home','Brake','Pan','Free'){
  $base=Import-Csv "$Folder/$first/$name.csv"
  $other=Import-Csv "$Folder/$second/$name.csv"
  if(!$base.Count -or $base.Count -ne $other.Count){throw "Missing frames in $pair $name"}
  $eye=$angles=$fov=0
  for($i=0;$i -lt $base.Count;$i++){
   $a=$base[$i];$b=$other[$i]
   if($a.frame -ne $b.frame){throw 'Mismatched tick'}
   $x=[double]$a.x-[double]$b.x;$y=[double]$a.y-[double]$b.y;$z=[double]$a.z-[double]$b.z
   $eye=[Math]::Max([double]$eye,[math]::Sqrt($x*$x+$y*$y+$z*$z))
   foreach($field in 'yaw','pitch'){
    $angles=[math]::Max([double]$angles,[math]::Abs([double]$a.$field-[double]$b.$field))
   }
   $fov=[math]::Max([double]$fov,[math]::Abs([double]$a.fov-[double]$b.fov))
  }
  [pscustomobject]@{Ben=$first;Reference=$second;Segment=$name;Samples=$base.Count;MaxEyeMetres=$eye;MaxAngleDegrees=$angles;MaxFovDegrees=$fov}
 }
 $rows
}