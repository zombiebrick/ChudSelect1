# Use the real host/guest transport fixture and inject extra shop assertions in a disposable copy.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$version=((Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1) -split ': ')[1]
$bin="C:/Program Files/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge/bin"
$env:MONO_PATH=(Resolve-Path "$bin/../../Managed/UnityEngine").Path
$out="$root/Library/AramItems"
New-Item -ItemType Directory -Path $out -Force | Out-Null
$party="$root/Assets/ChudSelect/Frontend/Party"
$match="$root/Assets/ChudSelect/Frontend/Match"
$src=Get-Content "$root/Authoring/Frontend/OnlineChecks.cs" -Raw
$marker='b.Request(0,1); Pump(40);'
if(!$src.Contains($marker)){throw 'Online inventory fixture has changed'}
$checks=@'
        b.Request(4,21); Pump(40);
        Check(b.Me.CanUndo && b.Me.Build.Price(21)>0 && b.Me.Build.Price(21)<2000,"partial quick buy and full recipe credit");
        Check(b.Me.Build.Price(21)==a.Players[1].Build.Price(21),"mirrored host quick buy");
        b.Request(3,0);Pump(30);
        Check(!b.Me.CanUndo && b.Me.Build.Price(21)==2450,"one undo for all quick parts");
        b.Request(4,250);Pump(30);
        Check(!b.Me.CanUndo && b.Me.Build.Price(21)==2450,"guest cannot inject catalogue entries");
'@
$src.Replace($marker,$checks+[Environment]::NewLine+$marker).Replace('b.Request(0,2); Pump(40);','b.Request(4,21);b.Request(0,2); Pump(40);') | Set-Content "$out/Guest.cs"
& "$bin/mono.exe" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest "-out:$out/Guest.exe" "$party/PartySession.cs" "$party/PartyRelay.cs" "$party/PartyWire.cs" -r:System.Numerics.dll "-r:$bin/../../Managed/UnityEngine/UnityEngine.CoreModule.dll" "-r:$bin/../lib/mono/4.5/Facades/netstandard.dll" "$root/Assets/ChudSelect/Runtime/RatCombat.cs" "$root/Assets/ChudSelect/Runtime/RatNicotine.cs" "$match/../../Champions/pickle/PickleCombat.cs" "$match/SharedBattle.cs" "$match/BrickCombat.cs" "$match/LocalArena.cs" "$match/AramLane.cs" "$match/AramItems.cs" "$match/AramAugments.cs" "$match/AramAugmentCatalog.cs" "$root/Assets/ChudSelect/Editor/ChudTools/GameCoverage.cs" "$root/Authoring/Frontend/GuestCoverage.cs" "$out/Guest.cs"
if($LASTEXITCODE){throw 'Shop transport fixtures failed to compile'}
& "$bin/mono.exe" "$out/Guest.exe"
if($LASTEXITCODE){throw 'Guest purchase failed'}
