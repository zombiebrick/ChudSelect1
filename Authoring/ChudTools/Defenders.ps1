# Switch heroes on the already-owned offline worker. Capture each defender's Chomp block.
param([string]$Take='DefenderReview')
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
foreach($hero in 'kaiser','rat','burger','crab'){
    & $c stop | Out-Null
    & $c play -Hero $hero | Out-Null
    $start=& $c run drill -Ticks 34
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $folder.FullName "$hero-ready.png")
    & $c run block -Ticks 5 | Out-Null
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $folder.FullName "$hero-raising.png")
    & $c run block -Ticks 10 | Out-Null
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $folder.FullName "$hero-raised.png")
    $contact=& $c run block -Ticks 87
    if($contact.blocks -ne 1 -or $contact.hp -ne $contact.maxHp -or $contact.clash -ne 62){throw "Block failed for $hero"}
    $path=(& $c frame).result
    Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName "$hero.png")
    $end=& $c run idle -Ticks 72
    if($end.clash -or $end.blocks -ne 1){throw "Release failed for $hero"}
    Copy-Item -LiteralPath (& $c frame).result -Destination (Join-Path $folder.FullName "$hero-released.png")
    Write-Output "$hero passed"
}
