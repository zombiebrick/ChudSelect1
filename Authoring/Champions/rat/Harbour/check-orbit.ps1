$u='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data'
$m="$u/MonoBleedingEdge"
$env:MONO_PATH="$u/Managed/UnityEngine"
$d='Authoring/Champions/rat/Harbour'
$front='Assets/ChudSelect/Frontend'
$cameraSources=@(
    "$front/Match/TitanCamera.cs","$front/Match/SharedBattle.cs","$front/Match/BrickCombat.cs","$front/Match/LocalArena.cs",
    "$front/Match/AramLane.cs","$front/Match/AramItems.cs","$front/Match/AramAugments.cs",
    "$front/Party/PartySession.cs","$front/Party/PartyRelay.cs","$front/Party/PartyWire.cs",
    "Assets/ChudSelect/Champions/pickle/PickleCombat.cs"
)
& "$m/bin/mono.exe" "$m/lib/mono/4.5/csc.exe" /nologo @cameraSources /r:System.Numerics.dll /r:"$env:MONO_PATH/UnityEngine.PhysicsModule.dll" /out:"$d/OrbitCheck.exe" /r:"$env:MONO_PATH/UnityEngine.CoreModule.dll" /r:"$env:MONO_PATH/UnityEngine.InputLegacyModule.dll" /r:"$m/lib/mono/4.5/Facades/netstandard.dll" "$d/OrbitCheck.cs" Assets/ChudSelect/Runtime/RatCombat.cs Assets/ChudSelect/Runtime/RatNicotine.cs Assets/ChudSelect/Champions/rat/DanielOrbit.cs Assets/ChudSelect/Editor/RatCombatChecks.cs
if($LASTEXITCODE -eq 0){ & "$m/bin/mono.exe" "$d/OrbitCheck.exe" }
if($LASTEXITCODE -ne 0){throw 'Daniel orbit check failed'}
