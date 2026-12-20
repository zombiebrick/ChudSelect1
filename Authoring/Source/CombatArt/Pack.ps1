# Pack only existing source art. Run from the project root.
param([switch]$Publish)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$build=Join-Path (Get-Location) 'Authoring/Build/CombatArt'
$dest=Join-Path (Get-Location) 'Assets/ChudSelect/Frontend/Match/Resources/CombatArt'
function Write-AtlasSheet($name,$side,[string[]]$entries) {
    if ($entries.Count -ne 16) { throw 'Expected sixteen inputs' }
    $atlas=[Drawing.Bitmap]::new($side*4,$side*4)
    $g=[Drawing.Graphics]::FromImage($atlas)
    $g.InterpolationMode='HighQualityBicubic'
    $g.PixelOffsetMode='Half'
    $g.CompositingMode='SourceCopy'
    for ($i=0;$i -lt 16;$i++){
        $base='Assets/Epic Toon FX/Textures'
        $key=$entries[$i]
        if($key.StartsWith('@')){$base='Assets/OrdosFX/Magic Slashes FX/Textures';$key=$key.Substring(1)}
        $split=$key.Split('/')
        $src=[Drawing.Bitmap]::new((Resolve-Path "$base/$($split[0]).png").Path)
        $n=1;$id=0
        if($split.Length -gt 1){$n=[int]$split[1];$id=[int]$split[2]}
        $target=[Drawing.Rectangle]::new(($i%4*$side),([math]::Floor($i/4)*$side),$side,$side)
        $w=$src.Width/$n;$h=$src.Height/$n
        $g.DrawImage($src,$target,[single]($id%$n*$w),[single]([math]::Floor($id/$n)*$h),[single]$w,[single]$h,[Drawing.GraphicsUnit]::Pixel)
        $src.Dispose()
    }
    $atlas.Save("$build/$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose();$atlas.Dispose()
    if($Publish){Copy-Item "$build/$name.png" "$dest/$name.png" -Force}
}
Write-AtlasSheet Brushwork 256 @(
    'magic_line','magic_runecircle','gradient_vertical_spiky','ring_shockwave',
    'slash03','@Dust2','sparkle2','slash_circle01',
    'magic_line_sharp','explosion_spike01','cloud_2x2_soft/2/2','lightray1',
    'portal_ring_twisty','glow2','leaf_3x3/3/4','@Slash1')
Write-AtlasSheet Conditions 96 @(
    'drop_opaque','skull2','fire_soft/2/3','snowflake',
    'skull4','feather/2/1','heart','heart2broken',
    'cloud_magic','explosion_spike02','sparkle','lightning1',
    'triangle_curve','healing','shield_magic','star')
