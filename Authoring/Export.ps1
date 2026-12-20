param([switch]$Publish, [switch]$Preview, [string]$Blender = $env:BLENDER_EXE)
$ErrorActionPreference = 'Stop'
if (!$Blender) {
    $Blender = Get-ChildItem "$env:ProgramFiles\Blender Foundation\Blender *\blender.exe" |
        Sort-Object { [version]$_.VersionInfo.ProductVersion.Split(' ')[0] } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
if (!$Blender) { throw 'Set BLENDER_EXE to the location of blender.exe' }
$flags = @()
if ($Preview) { $flags += '--preview' }
$previous = $env:BLENDER_USER_RESOURCES
try {
    $env:BLENDER_USER_RESOURCES = "$PSScriptRoot/Build/BlenderUser"
    & $Blender -b --factory-startup --disable-autoexec -t 4 "$PSScriptRoot/Source/Daniel21.blend" --python-exit-code 1 -P "$PSScriptRoot/export.py" -- @flags
} finally {
    $env:BLENDER_USER_RESOURCES = $previous
}
if ($LASTEXITCODE -ne 0) { throw "Blender failed ($LASTEXITCODE). Unity files unchanged." }
if ($Publish) {
    $target = "$PSScriptRoot/../Assets/ChudSelect/Art/Rat"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$PSScriptRoot/Build/face_rat.png" $target -Force
    Copy-Item "$PSScriptRoot/Build/Daniel.fbx" $target -Force
}
