param([string]$Ffmpeg)
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$state=& $c status
if($state.hero -ne 'pickle' -or $state.frame -ne 0 -or $state.phase -ne 'paused'){throw 'Start fresh on pickle before this take'}
$base="$PWD/Library/VfxReview"
$d=New-Item -ItemType Directory "$base/Shockwave-$(Get-Date -Format yyyyMMdd-HHmmss)"
$null=& $c run idle -Ticks 8
$null=& $c target -Z 9
$null=& $c run hold -Ticks 104
$null=& $c run idle -Ticks 12
for($i=0;$i -lt 112;$i++){
 $action=if($i -eq 46){'q'}else{'idle'}
 $s=& $c run $action -Ticks 1
 $path=(& $c frame orbit -Yaw 55 -Pitch 13 -Distance 9.6).result
 Copy-Item -LiteralPath $path -Destination ("$d/{0:D3}.png" -f $i)
 if($i%10 -eq 0){"$i hits=$($s.hits) frame=$($s.frame)"}
}
if($s.hits -ne 2){throw "Expected charged slam and empowered Q on the dummy, saw $($s.hits) hits"}
if(!$Ffmpeg){$d.FullName;return}
& $Ffmpeg -hide_banner -loglevel error -y -framerate 24 -i "$d/%03d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart "$d/Sloan-Upheaval.mp4"
if($LASTEXITCODE){throw 'Encode failed'}


