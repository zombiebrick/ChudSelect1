# Render four authored monochrome glyphs, tinted by the shared dial palette.
Add-Type -AssemblyName System.Drawing
$sheet=[Drawing.Bitmap]::new(512,128)
$g=[Drawing.Graphics]::FromImage($sheet)
$g.SmoothingMode='AntiAlias'
$pen=[Drawing.Pen]::new([Drawing.Color]::White,6)
function Polygon([int[]]$coords){
    $pts=for($i=0;$i -lt $coords.Length;$i+=2){[Drawing.Point]::new($coords[$i],$coords[$i+1])}
    $g.FillPolygon([Drawing.Brushes]::White,[Drawing.Point[]]$pts)
}
# Cleft stone, broken ground and cutting edge
Polygon @(27,76,78,21,102,21,95,48,43,88,39,81,78,44)
Polygon @(14,54,32,68,50,92,49,105,9,62)
Polygon @(24,80,31,87,13,111,4,103)
Polygon @(58,82,80,85,115,62,96,90,119,100,85,96,73,112,72,95)
Polygon @(48,24,53,11,58,24,71,28,58,31,53,44,48,32,36,28)
$g.TranslateTransform(128,0)
# Hooked thorn, speed marks and a curling vine
Polygon @(36,62,112,16,91,83,78,54,92,37)
Polygon @(12,46,70,19,56,36)
Polygon @(75,81,102,91,66,102)
$g.DrawBezier($pen,88,41,10,70,19,126,58,103)
$g.DrawBezier($pen,58,103,78,85,26,84,8,66)
Polygon @(44,78,37,54,30,71)
$g.TranslateTransform(128,0)
foreach($i in 1,2){
    $g.DrawArc($pen,44,27,40,49,177,186)
    $g.DrawRectangle($pen,33,53,62,44)
    $g.FillEllipse([Drawing.Brushes]::White,57,64,14,14)
    $g.DrawLine($pen,64,73,64,85)
    if($i -eq 2){Polygon @(19,43,6,27,26,35);Polygon @(109,43,122,27,102,35);Polygon @(64,20,58,11,64,1,70,11)}
    $g.TranslateTransform(128,0)
}
$sheet.Save((Join-Path $PSScriptRoot '../../../Assets/ChudSelect/Champions/pickle/Resources/BriarDials.png'),[Drawing.Imaging.ImageFormat]::Png)
$pen.Dispose();$g.Dispose();$sheet.Dispose()
