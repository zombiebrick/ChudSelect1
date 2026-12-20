# Run at the ready dummy after Blocking.ps1. A guarded hit, a lateral escape and a miss.
$ErrorActionPreference='Stop'
$c=Join-Path $PSScriptRoot 'Chud.ps1'
$state=& $c status
if($state.hero -ne 'pickle' -or $state.phase -ne 'paused' -or $state.lockout -or $state.clash){throw 'Expected ready solo Sloan'}
& $c run gauntlet -Ticks 15 | Out-Null
$blocked=& $c run block -Ticks 124
if($blocked.attempts -ne 1 -or $blocked.defences -ne 1 -or $blocked.clash -ne 26){throw 'Held block not scored'}
& $c run idle -Ticks 161 | Out-Null
$evaded=& $c run idle -Ticks 130 -X 1
if($evaded.attempts -ne 2 -or $evaded.defences -ne 2 -or $evaded.hp -ne $evaded.maxHp){throw 'Sidestep not scored'}
$hit=& $c run idle -Ticks 300
if($hit.attempts -ne 3 -or $hit.defences -ne 2 -or $hit.hp -ge $hit.maxHp){throw 'Unguarded attack not scored'}
$restored=& $c run gauntlet
if($restored.attempts -or $restored.defences){throw 'Failed to exit gauntlet'}
'PASS • block, sidestep, miss and exit'
