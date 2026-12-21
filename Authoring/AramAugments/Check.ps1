$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$version=((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -split ': ')[1]
$bin="C:/Program Files/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge/bin"
$out="$root/Library/AramAugments"
New-Item -ItemType Directory -Path $out -Force | Out-Null
& "$bin/mono.exe" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest "-out:$out/Check.exe" "$root/Assets/ChudSelect/Frontend/Match/AramAugments.cs" "$root/Assets/ChudSelect/Frontend/Match/AramAugmentCatalog.cs" "$PSScriptRoot/Checks.cs"
if ($LASTEXITCODE) { throw 'Augment compile failed' }
& "$bin/mono.exe" "$out/Check.exe"
if ($LASTEXITCODE) { throw 'Augment checks failed' }
