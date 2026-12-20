# Use a task-specific plan at the start of a request, then update only the completed count and evidence.
param(
    [Parameter(Mandatory)][int]$Completed,
    [Parameter(Mandatory)][string]$Detail,
    [string]$Flag='',
    [string]$Plan
)
$ErrorActionPreference='Stop'
$path=Join-Path $PSScriptRoot 'state.js'
if($Plan){
    $data=Get-Content -Raw -LiteralPath $Plan | ConvertFrom-Json
}else{
    $js=(Get-Content -Raw -LiteralPath $path).Trim()
    $data=$js.Substring(14,$js.Length-15) | ConvertFrom-Json
}
if(!$data.title -or !$data.tasks.Count -or $Completed -lt 0 -or $Completed -gt $data.tasks.Count){throw 'Check the task title, steps and completion count.'}
foreach($pair in $data.tasks){if($pair.Count -ne 2){throw 'Each step needs a title and a note.'}}
$state=[ordered]@{title=$data.title;sub=$data.sub;tasks=$data.tasks;n=$Completed;details=$Detail;flag=$Flag;time=(Get-Date -Format HH:mm:ss)}
$content='window.report('+($state|ConvertTo-Json -Depth 6 -Compress)+')'
$temp=Join-Path $PSScriptRoot ('update-'+[Guid]::NewGuid()+'.tmp')
[IO.File]::WriteAllText($temp,$content,[Text.UTF8Encoding]::new($false))
[IO.File]::Replace($temp,$path,($temp+'.bak'))
Remove-Item -LiteralPath ($temp+'.bak')
