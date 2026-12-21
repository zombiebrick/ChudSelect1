param([switch]$Publish,[switch]$Verify,[switch]$FromBlend)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try {
$build='Authoring/Build/ZombieBrick'
$source='Authoring/Source/ZombieBrick'
$assets='Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick'
function Test-BrickBundle($mode) {
 py Authoring/ZombieBrick/validate.py $mode
 if ($LASTEXITCODE) {throw "Zombie Brick validation failed ($mode)"}
}
if ($Verify) {Test-BrickBundle published;return}
if (!$Publish) {
 New-Item -ItemType Directory -Force $source,$build | Out-Null
 py Authoring/ZombieBrick/paint.py
 if ($LASTEXITCODE) { throw "Pillow required" }
 $blender=Get-ChildItem "$env:ProgramFiles/Blender Foundation/Blender 5.3*/blender.exe" | Select-Object -First 1
 & $blender.FullName -b -t 8 --python-exit-code 1 -P Authoring/ZombieBrick/build.py
 if ($LASTEXITCODE) { throw "Blender audit failed" }
 $mode=if ($FromBlend) {'--read'} else {'--generate'}
 & $blender.FullName -b -t 6 --factory-startup --python-exit-code 1 -P Authoring/ZombieBrick/Performance.py -- $mode --stage
 if ($LASTEXITCODE) { throw "Animation bake failed" }
 & $blender.FullName -b -t 6 --factory-startup --python-exit-code 1 -P Authoring/ZombieBrick/Tab.py
 if ($LASTEXITCODE) { throw "HUD bake failed" }
 Test-BrickBundle preview
 return
}
Test-BrickBundle publish
New-Item -ItemType Directory -Force $assets | Out-Null
Copy-Item "$source/Atlas.png","$source/Surface.png","$source/AnatomyGame.png","$source/AnatomyDetail.png","$build/ZombieBrick.fbx" $assets
Copy-Item "$build/Performance.bytes","$build/Tab/TabFlipbook.png" $assets
& ./Authoring/AramHud/Paint.ps1 -Hero zombiebrick
& ./Authoring/ZombieBrick/Glyphs.ps1
& ./Authoring/ZombieBrick/Foley.ps1
Test-BrickBundle published
} finally {Pop-Location}
