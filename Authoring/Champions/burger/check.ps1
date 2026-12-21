$ErrorActionPreference='Stop'
$unity='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data'
$mono="$unity/MonoBleedingEdge/bin/mono.exe"
$compiler="$unity/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$src='Assets/ChudSelect/Champions/burger'
$build="$PSScriptRoot/Build"
New-Item -ItemType Directory -Force $build | Out-Null
& $mono $compiler /nologo /r:System.Numerics.dll "/out:$build/Check.exe" "$src/BenController.cs" "$PSScriptRoot/Check.cs"
if ($LASTEXITCODE) { throw 'Compile failed' }
$actual=& $mono "$build/Check.exe"
if ($LASTEXITCODE) { throw 'Native checks failed' }
$expected=node --permission --allow-fs-read=. "$PSScriptRoot/oracle.mjs"
if ($LASTEXITCODE -or ($expected -join '|') -ne ($actual -join '|')) {
    Compare-Object $expected $actual
    throw 'Battle trace mismatch'
}
'Seven Battle damage traces, four timer traces and native assertions passed'
$managed="$unity/Managed/UnityEngine"
$refs=@('CoreModule','AudioModule','AnimationModule') | ForEach-Object {"/r:$managed/UnityEngine.$_.dll"}
$files=Get-ChildItem "$src/*.cs" | Select-Object -ExpandProperty FullName
& $mono $compiler /nologo /target:library "/r:$unity/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll" /r:System.Numerics.dll "/out:$build/Ben.dll" $refs $files "Assets/ChudSelect/Frontend/Match/CombatArt.cs"
if ($LASTEXITCODE) { throw 'View compile failed' }
'Unity assembly reference compile passed'


