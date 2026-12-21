$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$version=((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -split ': ')[1]
$bin="C:/Program Files/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge/bin"
$out="$root/Library/AramItems"
New-Item -ItemType Directory -Path $out -Force | Out-Null
& "$bin/mono.exe" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest "-out:$out/Tests.exe" "$root/Assets/ChudSelect/Frontend/Match/AramItems.cs" "$PSScriptRoot/Stubs.cs" "$PSScriptRoot/Tests.cs"
if ($LASTEXITCODE) { throw 'Aram item test compile failed' }
& "$bin/mono.exe" "$out/Tests.exe"
if ($LASTEXITCODE) { throw 'Aram item tests failed' }
