param([switch]$FromBlend)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try {
 $blender=Get-ChildItem "$env:ProgramFiles/Blender Foundation/Blender 5.3*/blender.exe" | Select-Object -First 1
 $mode=if($FromBlend){'--read'}else{'--generate'}
 & $blender.FullName -b -t 6 --factory-startup --python-exit-code 1 -P Authoring/ZombieBrick/Performance.py -- $mode
 if($LASTEXITCODE){throw 'Performance bake failed'}
} finally {Pop-Location}
