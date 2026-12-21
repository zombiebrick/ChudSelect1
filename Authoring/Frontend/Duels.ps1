$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$version = ((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -split ': ')[1]
$bin = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge/bin"
$party = "$root/Assets/ChudSelect/Frontend/Party"
$env:MONO_PATH=(Resolve-Path "$bin/../../Managed/UnityEngine").Path
$out= "$root/Library/PartyTest"
New-Item -ItemType Directory -Path $out -Force | Out-Null
& "$bin/mono.exe" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest "-out:$out/Duels.exe" "$party/PartySession.cs" "$party/PartyRelay.cs" "$party/PartyWire.cs" -r:System.Numerics.dll "-r:$bin/../../Managed/UnityEngine/UnityEngine.CoreModule.dll" "-r:$bin/../lib/mono/4.5/Facades/netstandard.dll" "$root/Assets/ChudSelect/Runtime/RatCombat.cs" "$root/Assets/ChudSelect/Runtime/RatNicotine.cs" "$party/../../Champions/pickle/PickleCombat.cs" "$party/../Match/SharedBattle.cs" "$party/../Match/BrickCombat.cs" "$party/../Match/LocalArena.cs" "$party/../Match/AramLane.cs" "$party/../Match/AramItems.cs" "$party/../Match/AramAugments.cs" "$party/../Match/AramAugmentCatalog.cs" "$PSScriptRoot/Duels.cs"
if ($LASTEXITCODE) { throw 'Combat test compile failed' }
& "$bin/mono.exe" "$out/Duels.exe"
if ($LASTEXITCODE) { throw "Duel failed" }
