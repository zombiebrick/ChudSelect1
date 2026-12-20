# Call with the worker paused at Sloan's solo dummy. No additional editor.
param([string]$Take='BlockReel',[switch]$Interrupt)
$ErrorActionPreference='Stop'
if($Take -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Choose a short take name'}
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$state=& $c status
if($state.hero -notin 'pickle','kaiser' -or $state.phase -ne 'paused' -or $state.lockout -or $state.clash){throw 'Expected a ready Sloan or Crick'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/../../Library/$Take"
foreach($name in 'Teeth','Swing','Anvil'){
    # Include half a second of uninterrupted gameplay and the return to normal framing.
    $before=& $c run drill -Ticks 54
    for($frame=0;$frame -lt 60;$frame++){
        if($frame -gt 0){
            $action=if($frame -ge 16 -and $frame -le 18){'block'}
                elseif($Interrupt -and $name -eq 'Swing' -and $frame -eq 8){'tap'}
                elseif($Interrupt -and $name -eq 'Anvil' -and $frame -eq 9){'q'}else{'idle'}
            $state=& $c run $action -Ticks 2
            if($frame -eq 16 -and !$state.guard){throw "Missed guard entry for $name"}
            if($frame -eq 18 -and $state.clash -ne 75){throw "Did not block $name"}
            if([Math]::Abs($state.x-$before.x)+[Math]::Abs($state.z-$before.z) -gt .001){throw "Player moved during $name"}
        }
        $path=(& $c frame).result
        Copy-Item -LiteralPath $path -Destination (Join-Path $folder.FullName ("{0}-{1:D3}.png" -f $name,$frame))
    }
    if($state.clash -or $state.blocks -ne ($before.blocks+1)){throw "Wrong cue count for $name"}
    Write-Output "$name complete"
}
& $c run drill | Out-Null
$folder.FullName
