param([switch]$Entrance,[switch]$Climb,[switch]$Compare,[switch]$Studies,[switch]$Sever)
if($Entrance -and ($Climb -or $Compare -or $Studies -or $Sever)){throw "Run -Entrance separately"}
if($Sever -and ($Climb -or $Compare -or $Studies)){throw 'Run -Sever separately'}
if($Studies -and ($Climb -or $Compare)){throw 'Run -Studies separately from -Climb and -Compare'}
$test=if($Climb){"HuntClimb"}else{"HuntRoutes"}
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$version = ((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -split ': ')[1]
$bin = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge/bin"
$party = "$root/Assets/ChudSelect/Frontend/Party"
$env:MONO_PATH=(Resolve-Path "$bin/../../Managed/UnityEngine").Path
$out= "$root/Library/HuntRoutes"
if($Studies){$out="$out/Studies"}
if($Sever){$out="$out/Sever"}
New-Item -ItemType Directory -Path $out -Force | Out-Null
& "$bin/mono.exe" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest "-out:$out/$test.exe" "$party/PartySession.cs" "$party/PartyRelay.cs" "$party/PartyWire.cs" -r:System.Numerics.dll "-r:$bin/../../Managed/UnityEngine/UnityEngine.CoreModule.dll" "-r:$bin/../lib/mono/4.5/Facades/netstandard.dll" "$root/Assets/ChudSelect/Runtime/RatCombat.cs" "$root/Assets/ChudSelect/Runtime/RatNicotine.cs" "$party/../../Champions/pickle/PickleCombat.cs" "$party/../Match/SharedBattle.cs" "$party/../Match/BrickCombat.cs" "$party/../Match/LocalArena.cs" "$party/../Match/AramLane.cs" "$party/../Match/AramItems.cs" "$party/../Match/AramAugments.cs" "$party/../Match/AramAugmentCatalog.cs" "$PSScriptRoot/$test.cs"
if ($LASTEXITCODE) { throw "Hunt route compilation failed" }
if($Entrance){ & "$bin/mono.exe" "$out/$test.exe" entrance }
elseif($Sever){ & "$bin/mono.exe" "$out/$test.exe" sever }
elseif($Studies){ & "$bin/mono.exe" "$out/$test.exe" studies }
elseif($Compare -and !$Climb){ & "$bin/mono.exe" "$out/$test.exe" compare }
else{ & "$bin/mono.exe" "$out/$test.exe" }
if ($LASTEXITCODE) { throw "Hunt route regression" }
