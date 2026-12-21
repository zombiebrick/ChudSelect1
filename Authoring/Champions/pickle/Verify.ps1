$ErrorActionPreference='Stop'
$u='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data'
$m="$u/MonoBleedingEdge"
$a=$PSScriptRoot
$out=Join-Path $a "../../../Library/RootstockChecks"
New-Item -ItemType Directory -Path $out -Force | Out-Null
$p=Join-Path $a '../../../Assets/ChudSelect/Champions/pickle'
$runtime=Join-Path $p '../../Runtime'
$mono="$m/bin/mono.exe"
$csc="$m/lib/mono/4.5/csc.exe"
# The original oracle and Checks.cs cover the retired source kit.
& $mono $csc /nologo /r:System.Numerics.dll "/out:$out/Checks.exe" "$p/PickleCombat.cs" "$a/RootstockChecks.cs"
if ($LASTEXITCODE) { throw 'Core compile failed' }
& $mono "$out/Checks.exe"
if ($LASTEXITCODE) { throw 'Simulation checks failed' }
$refs=Get-ChildItem "$u/Managed/UnityEngine/UnityEngine*.dll" | ForEach-Object {"/r:"+$_.FullName}
& $mono $csc /nologo /r:System.Numerics.dll "/r:$m/lib/mono/4.5/Facades/netstandard.dll" /t:library "/out:$out/Review.dll" $refs "$p/*.cs" "$p/../../Frontend/Match/CombatArt.cs" "$runtime/ChampionStatuses.cs" "$runtime/RatCombat.cs" "$runtime/RatNicotine.cs"
if ($LASTEXITCODE) { throw 'Isolated presentation compile failed' }
if ((Get-FileHash "$a/../../Source/pickle/RootBody.bytes").Hash -ne (Get-FileHash "$p/Resources/BriarForms.bytes").Hash) { throw 'Staged asset differs' }
& (Join-Path $a '../../Frontend/Duels.ps1')
Write-Output 'Rootstock, shared duels, isolated Unity API compile and asset hash passed.'

