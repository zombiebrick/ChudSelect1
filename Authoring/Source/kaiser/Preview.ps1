param([string]$EditorData='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data')
$ErrorActionPreference='Stop'
$assets='Assets/ChudSelect/Champions/kaiser'
$mono="$EditorData/MonoBleedingEdge/bin/mono.exe"
$framework="$EditorData/MonoBleedingEdge/lib/mono/4.5"
$modules="$EditorData/Managed/UnityEngine"
$build="Authoring/Champions/kaiser/Cache"
New-Item -ItemType Directory -Force $build | Out-Null
node "Authoring/Champions/kaiser/oracle.mjs"
if($LASTEXITCODE){throw 'Reference mismatch'}
& $mono "$framework/mcs.exe" -r:System.Numerics -out:"$build/check.exe" "$assets/KaiserController.cs" "Authoring/Champions/kaiser/Checks.cs"
if($LASTEXITCODE){throw 'Controller compile failed'}
& $mono "$build/check.exe"
if($LASTEXITCODE){throw 'Native mismatch'}
# Alias the existing Unity assembly so its older copy of this champion cannot shadow the working tree.
"extern alias shared;" | Set-Content "$build/Markers.cs"
(Get-Content "$assets/KaiserMarkers.cs" -Raw).Replace("ChampionStatuses","shared::ChudSelect.ChampionStatuses") | Add-Content "$build/Markers.cs"
& $mono "$framework/mcs.exe" -target:library -r:System.Numerics -r:"$framework/Facades/netstandard.dll" -r:"$modules/UnityEngine.CoreModule.dll" -r:"$modules/UnityEngine.AudioModule.dll" -r:"$modules/UnityEngine.AnimationModule.dll" -r:shared=Library/ScriptAssemblies/Assembly-CSharp.dll -out:"$build/view.dll" "$assets/KaiserController.cs" "Authoring/Source/kaiser/KaiserView.new.cs" "Authoring/Source/kaiser/IronMotion.cs" "Authoring/Source/kaiser/FaultStone.cs" "$build/Markers.cs"
if($LASTEXITCODE){throw 'Presentation compile failed'}
Write-Output 'Isolated presentation compile passed'


