param([string]$Path="$HOME/Downloads/e55.gif",[switch]$ReuseHeads)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
if(!$ReuseHeads){
 $bl=(Get-ChildItem 'C:/Program Files/Blender Foundation/*/blender.exe')[0].FullName
 & $bl -b Authoring/Source/burger/Ben_18_Supper.blend -t 4 --python-exit-code 1 -P "$PSScriptRoot/doorbell.py"
 if($LASTEXITCODE){throw 'Ben camera pass failed'}
}
$gif=[Drawing.Image]::FromFile($Path)
$heads=0..10 | ForEach-Object { [Drawing.Image]::FromFile("$pwd/Library/RingHead$_.png") }
$size=384
$sheet=[Drawing.Bitmap]::new(8*$size,8*$size,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$draw=[Drawing.Graphics]::FromImage($sheet)
$draw.InterpolationMode='HighQualityBicubic'
$draw.SmoothingMode='AntiAlias'
# Remove the long frozen intro. Frame 15 is impact. Source timings alternate 30/40 ms.
$keys=@{
  58=@(303,137,335,-6,0)
  59=@(303,139,312,-4,1)
  60=@(303,141,220,-3,3)
  61=@(305,148,186,-2,5)
  62=@(308,156,161,-1,6)
  63=@(309,159,152,0,7)
  77=@(320,159,176,8,8)
  78=@(324,180,155,4,9)
  79=@(298,180,169,-5,10)
  80=@(320,163,171,9,9)
  81=@(320,163,159,-5,8)
  82=@(318,164,159,4,8)
  83=@(329,157,156,-5,8)
  84=@(314,155,154,4,9)
  85=@(309,155,153,3,8)
  87=@(320,155,153,2,9)
  88=@(320,155,153,2,10)
}
function pt($x,$y){ [Drawing.Point]::new($x,$y) }
function Draw-TrackedHead([int]$n){
 $pose=if($keys.ContainsKey($n)){$keys[$n]}elseif($n -lt 58){$keys[58]}else{
   $t=$n*.42
   311+2*[math]::Sin($t)
   158+1.5*[math]::Cos(2*$t)
   151
   3*[math]::Sin($t)
   [int](8+2*[math]::Sin($t))
 }
 $x,$y,$w,$angle,$poseIndex=$pose
 $draw.TranslateTransform($x,$y)
 $draw.RotateTransform($angle)
 $matrix=[Drawing.Imaging.ColorMatrix]::new()
 if($n -gt 76){
   $matrix.Matrix42=.16
   $matrix.Matrix41=.06
   $matrix.Matrix40=.032
   if($n -lt 84){
     $matrix.Matrix33=.63+.05*($n-77)
     $matrix.Matrix42=.3
   }
 }else{
   $matrix.Matrix00=.92
   $matrix.Matrix11=.88
   $matrix.Matrix22=.83
 }
 $attrs=[Drawing.Imaging.ImageAttributes]::new()
 $attrs.SetColorMatrix($matrix)
 $draw.DrawImage($heads[$poseIndex],[Drawing.Rectangle]::new(-.5*$w,-.5*$w,$w,$w),0,0,352,352,[Drawing.GraphicsUnit]::Pixel,$attrs)
 $attrs.Dispose()
}
try{
 if($gif.GetFrameCount([Drawing.Imaging.FrameDimension]::Time) -ne 135){throw 'Expected original doorbell clip'}
 for($i=0;$i -lt 64;$i++){
  $n=if($i -lt 15){@(52,55,57,58,59,60,61,62,63,65,67,69,71,72,73)[$i]}else{[int](77+57*($i-15)/48)}
  $null=$gif.SelectActiveFrame([Drawing.Imaging.FrameDimension]::Time,$n)
  $x=($i%8)*$size;$y=[int][math]::Floor($i/8)*$size
  $draw.ResetTransform()
  $draw.SetClip([Drawing.Rectangle]::new($x,$y,$size,$size))
  $draw.TranslateTransform($x,$y)
  $draw.ScaleTransform($size/540,$size/529)
  $draw.DrawImage($gif,-1,-1,542,531)

  # The source has a pause icon baked into the moving chest and hand.
  # Mask that small region with an animated multifaceted gem.
  $pulse=1.0+.07*[math]::Cos($i*.7)
  $saved=$draw.Save()
  $draw.TranslateTransform(270,264)
  $draw.ScaleTransform($pulse,$pulse)
  $draw.FillPolygon([Drawing.Brushes]::MidnightBlue,[Drawing.Point[]]@(pt -22 -32; pt 22 -32;pt 40 -8;pt 0 42;pt -40 -8))
  $draw.FillPolygon([Drawing.Brushes]::DeepSkyBlue,[Drawing.Point[]]@(pt -20 -29;pt 20 -29;pt 36 -8;pt 0 37;pt -36 -8))
  $draw.FillPolygon([Drawing.Brushes]::LightCyan,[Drawing.Point[]]@(pt -20 -29;pt 20 -29;pt 13 -8;pt -13 -8))
  $draw.FillPolygon([Drawing.Brushes]::RoyalBlue,[Drawing.Point[]]@(pt -13 -8;pt 13 -8;pt 0 37))
  $draw.FillPolygon([Drawing.Brushes]::Blue,[Drawing.Point[]]@(pt 13 -8;pt 36 -8;pt 0 37))
  $draw.DrawLine([Drawing.Pens]::White,-35,-8,35,-8)
  $draw.Restore($saved)
  Draw-TrackedHead $n
 }
 $sheet.Save("$pwd/Assets/ChudSelect/Champions/burger/Resources/Ben/Doorbell.png",[Drawing.Imaging.ImageFormat]::Png)
 $preview=[Drawing.Bitmap]::new(900,600)
 $g=[Drawing.Graphics]::FromImage($preview)
 $j=0
 foreach($idx in 0,5,6,13,18,23,28,40,62){
   $g.DrawImage($sheet,[Drawing.Rectangle]::new(($j%3)*300,[math]::Floor($j/3)*200,300,200),($idx%8)*$size,[math]::Floor($idx/8)*$size,$size,256,[Drawing.GraphicsUnit]::Pixel)
   $j++
 }
 $preview.Save("$pwd/Library/DoorbellProof.png")
 $g.Dispose();$preview.Dispose()
}finally{
 foreach($head in $heads){$head.Dispose()}
 $draw.Dispose();$sheet.Dispose();$gif.Dispose()
}
