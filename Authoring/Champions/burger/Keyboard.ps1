param([string]$Path="$env:USERPROFILE/Downloads/chud-chudjak.gif")
# Decode the supplied animation for Unity. Twelve sampled frames per sheet.
Add-Type -AssemblyName System.Drawing
$gif=[System.Drawing.Image]::FromFile($Path)
$sheet=[System.Drawing.Bitmap]::new(4*$gif.Width,3*$gif.Height)
$draw=[System.Drawing.Graphics]::FromImage($sheet)
try{
 $frames=$gif.GetFrameCount([System.Drawing.Imaging.FrameDimension]::Time)
 for($i=0;$i -lt 12;$i++){
  $null=$gif.SelectActiveFrame([System.Drawing.Imaging.FrameDimension]::Time,[int]($i*$frames/12))
  $draw.DrawImageUnscaled($gif,($i%4)*$gif.Width,[int][math]::Floor($i/4)*$gif.Height)
 }
 $sheet.Save("$pwd/Assets/ChudSelect/Champions/burger/Resources/Ben/Keyboard.png",[System.Drawing.Imaging.ImageFormat]::Png)
}finally{$draw.Dispose();$sheet.Dispose();$gif.Dispose()}
