Add-Type -AssemblyName System.Drawing
$d='Library/BriarReview/Library'
$canvas=[Drawing.Bitmap]::new(1440,3*305+50)
$g=[Drawing.Graphics]::FromImage($canvas)
$g.Clear([Drawing.Color]::FromArgb(14,19,20))
$g.InterpolationMode='HighQualityBicubic'
$font=[Drawing.Font]::new('Georgia',14)
$small=[Drawing.Font]::new('Segoe UI',10)
$g.DrawString("SLOAN    /    TRAINING COURT",$font,[Drawing.Brushes]::Wheat,14,13)
$g.DrawString("UNITY 2022.3    •    URP     /     F7   CYCLE LOOKS",$small,[Drawing.Brushes]::Gainsboro,1134,17)
$names=@('Hearth','Sunbreak','Moonstone','Wildwood','Silver print','Ashfall')
foreach($n in 0..5){
    $x=($n%3)*480;$y=[Math]::Floor($n/3)*305+50
    $g.DrawString("0$($n+1)    $($names[$n])",$font,[Drawing.Brushes]::Wheat,$x+12,$y)
    $i=[Drawing.Image]::FromFile((Resolve-Path "$d/Grove$((53800+$n)).png"))
    $g.DrawImage($i,[int]($x+8),[int]($y+31),464,261);$i.Dispose()
}
foreach($n in 0..2){
$x=$n*480;$y=660
$g.DrawString(@('Stillgrove    /    Sunbreak','Heartwood    /    Wildwood','Earthfall    /    Ashfall')[$n],$font,[Drawing.Brushes]::Wheat,$x+12,$y)
$num=@(10601,470,65005)[$n]
$i=[Drawing.Image]::FromFile((Resolve-Path "$d/Grove$num.png"));$g.DrawImage($i,[int]($x+8),691,464,261);$i.Dispose()
}
$canvas.Save((Join-Path (Get-Location) 'Docs/Champions/pickle/Previews/Looks.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$canvas.Dispose();$font.Dispose();$small.Dispose()