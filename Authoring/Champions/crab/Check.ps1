$ErrorActionPreference='Stop'
$u='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data'
$m="$u/MonoBleedingEdge"
$mono="$m/bin/mono.exe"
$compiler="$m/lib/mono/4.5/csc.exe"
$d="$PSScriptRoot/../../../Assets/ChudSelect"
$crab="$d/Champions/crab"
node --permission --allow-fs-read=. "$PSScriptRoot/oracle.mjs"
if($LASTEXITCODE){throw 'oracle'}
& $mono $compiler /nologo /r:System.Numerics.dll /out:$PSScriptRoot/Checks.exe "$crab/KacperCombat.cs" "$PSScriptRoot/Checks.cs"
if($LASTEXITCODE){throw 'compile'}
& $mono "$PSScriptRoot/Checks.exe"
if($LASTEXITCODE){throw 'tests'}
$refs=Get-ChildItem "$u/Managed/UnityEngine/UnityEngine*.dll" | ForEach-Object {"/r:$($_.FullName)"}
$files=(Get-ChildItem "$crab/*.cs").FullName
& $mono $compiler /nologo /target:library /r:System.Numerics.dll "/r:$m/lib/mono/4.5/Facades/netstandard.dll" @refs "/out:$PSScriptRoot/view.dll" @files "$d/Runtime/ChampionStatuses.cs" "$d/Runtime/RatCombat.cs" "$d/Runtime/RatNicotine.cs"
if($LASTEXITCODE){throw 'view'}
Write-Output 'Standalone presentation compile passed'
