# Legacy comparison only. Runtime uses the full user-supplied 664 x 659 PNG. Run from project root with pwsh.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$glb=[IO.File]::ReadAllBytes("$root/PortReference/Reference/app/assets/minionPhoto.glb")
$size=[BitConverter]::ToInt32($glb,12)
$header=[Text.Encoding]::UTF8.GetString($glb,20,$size) | ConvertFrom-Json
$source=$header.images | Where-Object { $_.name -eq 'face_crab' }
if ($source.mimeType -ne 'image/jpeg') {throw 'Expected the original face_crab photo'}
$view=$header.bufferViews[$source.bufferView]
$buffer=[IO.MemoryStream]::new($glb,(28+$size+$view.byteOffset),$view.byteLength)
$face=[Drawing.Bitmap]::new($buffer)
try {
    if($face.Width -ne 512 -or $face.Height -ne 512){throw 'Unexpected Chuddle face resolution'}
    $face.Save("$root/Authoring/AramProps/LegacyFace.png",[Drawing.Imaging.ImageFormat]::Png)
} finally {
    $face.Dispose()
    $buffer.Dispose()
}
