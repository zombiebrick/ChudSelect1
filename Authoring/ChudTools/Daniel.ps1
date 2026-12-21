param([string]$Take='DanielArena')
$ErrorActionPreference='Stop'
$c="$PSScriptRoot/Chud.ps1"
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$dest=Join-Path "$root/Library" $Take
if($Take -notmatch '^[A-Za-z0-9_-]+$' -or (Test-Path $dest)){throw "Use a fresh take name"}
$start=& $c status
if($start.hero -ne 'rat' -or $start.phase -ne 'paused' -or $start.frame -ne 0){throw 'Start a fresh isolated rat worker'}
New-Item -ItemType Directory -Path $dest | Out-Null
function Record-DanielFrame($label,$sample,$good,[switch]$Wide) {
    $sample | ConvertTo-Json -Compress | Add-Content "$dest/steps.jsonl"
    $shot=if($Wide){& $c frame}else{& $c frame orbit -Yaw 216 -Pitch 6 -Distance 3.9}
    Copy-Item -LiteralPath $shot.result -Destination "$dest/$label.png"
    if($label -in 'Travel','Packet','Light','Smoke','Inhale','Rush','Expiry'){
        $hud=& $c frame hud
        if($hud.frame -ne $sample.frame){throw "HUD capture advanced the simulation"}
        Copy-Item -LiteralPath $hud.result -Destination "$dest/$label-Hud.png"
    }
    if(!$good){throw "Review $label at tick $($sample.frame)"}
    "PASS $label tick $($sample.frame)" | Tee-Object -FilePath "$dest/summary.txt" -Append
}
(& $c coverage).result | Set-Content "$dest/coverage.txt"
(& $c verify).result | Set-Content "$dest/verify.txt"
(& $c visual).result | Set-Content "$dest/visual.txt"
(& $c smoke).result | Set-Content "$dest/smoke.txt"
& $c target -Z 2 | Out-Null
$s=& $c run idle -Ticks 6 -X .3
Record-DanielFrame Travel $s (!$s.sector) -Wide
$s=& $c run q -Ticks 10
Record-DanielFrame Bite $s (!$s.sector -and $s.hits -eq 1 -and $s.cooldown[1] -gt 0) -Wide
$s=& $c run idle -Ticks 27
Record-DanielFrame Recovery $s (!$s.sector -and $s.hits -eq 1) -Wide
& $c target -X 7 -Z 10 | Out-Null
$s=& $c run c -Ticks 25
Record-DanielFrame Packet $s ($s.drag -gt 0 -and $s.lightWeight -gt .5)
$s=& $c run idle -Ticks 54
Record-DanielFrame Light $s ($s.drag -gt 0 -and $s.lightWeight -gt .5)
$s=& $c run tap -Ticks 12
Record-DanielFrame Smoke $s ($s.pack -eq 19 -and $s.exhale -gt 0)
& $c target -Z 10 | Out-Null
$s=& $c run e -Ticks 14
Record-DanielFrame Dive $s ($s.y -gt 1) -Wide
$s=& $c run idle -Ticks 21
Record-DanielFrame Dig $s ($s.dig -gt 0) -Wide
$s=& $c run jump -Ticks 15
Record-DanielFrame Emerge $s ($s.y -gt 0 -and !$s.dig) -Wide
& $c run idle -Ticks 40 | Out-Null
$s=& $c run r -Ticks 71
Record-DanielFrame Inhale $s ($s.channel -gt 0 -and !$s.rush -and $s.inhaleWeight -gt .5) -Wide
$s=& $c run idle -Ticks 61
Record-DanielFrame Rush $s ($s.rush -gt 9 -and !$s.cooldown[2] -and !$s.sector) -Wide
$s=& $c run idle -Ticks 596
Record-DanielFrame Expiry $s (!$s.rush -and !$s.sector) -Wide
