param(
 [Parameter(Position=0)][ValidateSet('start','front','status','stop','play','sync','shutdown','run','target','inspect','frame','anim','replay','vfx','visual','verify','coverage','smoke','profile')][string]$Command='status',
 [Parameter(Position=1)][string]$Action='idle',
 [ValidateSet('aram-rat','aram-zombiebrick','titan-zombiebrick','zombiebrick','rat','burger','pickle','crab','kaiser','titan','titan-rat','titan-pickle','titan-burger','titan-crab','titan-kaiser','titan-study1','titan-study2','titan-study3','titan-study4','titan-study5','titan-study6','titan-study7','titan-study8','titan-study9','titan-study10')][string]$Hero='pickle',
 [int]$Ticks=1,[int]$Frame=-1,[int]$Id=0,[string]$Property='',[float]$Value=0,
 [float]$X=0,[float]$Z=0,[float]$Yaw=0,[float]$Pitch=12,[float]$Distance=5,[float]$Range=12,[switch]$Sprint,
 [int]$Timeout=150
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$work=Join-Path $root 'Library/AramReview'
$box=Join-Path $work 'Library/ChudTools'
$unity='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$encoding=[Text.UTF8Encoding]::new($false)
$until=[datetime]::UtcNow.AddSeconds($Timeout)
function Copy-WorkshopProject {
 foreach($part in 'Packages','ProjectSettings','Docs/Champions','Assets'){
   $src=Join-Path $root $part
   $dst=Join-Path $work $part
   if(Test-Path $dst){if((Get-Item $dst).Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Linked tree $dst"}}
   robocopy $src $dst /E /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
   if($LASTEXITCODE -ge 8){throw "Copy failed $part"}
 }
}
function Wait-Worker {
 if([datetime]::UtcNow -gt $until){throw "Timeout. Inspect $work/Bridge.log before retrying."}
 if($process -and $process.HasExited){throw "Worker exited. See $work/Bridge.log"}
 Start-Sleep -Milliseconds 150
}
function Invoke-WorkshopRequest([string]$verb){
 $stem=Join-Path $mail ([guid]::NewGuid().ToString('N'))
 $data=@{command=$verb;action=$Action;hero=$Hero;ticks=$Ticks;frame=$Frame;id=$Id;property=$Property;value=$Value;x=$X;z=$Z;yaw=$Yaw;pitch=$Pitch;distance=$Distance;range=$Range;sprint=$Sprint.IsPresent}
 [IO.File]::WriteAllText("$stem.tmp",($data|ConvertTo-Json -Compress),$encoding)
 [IO.File]::Move("$stem.tmp","$stem.request")
 try {
  while(!(Test-Path "$stem.reply")){Wait-Worker}
 }catch{
  if(Test-Path "$stem.request"){Remove-Item -LiteralPath "$stem.request" -ErrorAction SilentlyContinue}
  throw
 }
 # Retry reading the same reply while Unity finishes closing its file. Never replay input.
 for($attempt=0; ;$attempt++){
  try { $reply=[IO.File]::ReadAllText("$stem.reply")|ConvertFrom-Json; break }
  catch [IO.IOException] {if($attempt -ge 30){throw};Start-Sleep -Milliseconds 12}
 }
 if(!$reply.ok){throw $reply.result}
 return $reply
}
if((Test-Path $work) -and ((Get-Item $work).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Refusing linked worker directory'}
$process=$null
if($Command -eq 'start'){
 $null=New-Item -ItemType Directory -Force -Path $box
 $lock=[IO.File]::Open("$box/launch.lock",'OpenOrCreate','ReadWrite','None')
 try {
  if(Test-Path "$work/Temp/UnityLockfile"){throw 'Review project already open. Check status.'}
  Copy-WorkshopProject
  [IO.File]::WriteAllText("$box/isolated",$root)
  $old=$env:CHUD_HERO
  try {
   $env:CHUD_HERO=$Hero
   $process=Start-Process -FilePath $unity -ArgumentList ('-projectPath "'+$work+'" -noaudio -executeMethod ChudSelect.Editor.LiveBridge.Boot -logFile "'+$work+'/Bridge.log"') -WindowStyle Hidden -PassThru
  }finally{$env:CHUD_HERO=$old}
  while(!(Test-Path "$box/worker.pid") -or [IO.File]::ReadAllText("$box/worker.pid") -ne "$($process.Id)"){Wait-Worker}
 }finally{$lock.Dispose()}
}else{
 if(!(Test-Path "$box/worker.pid")){throw 'Run Chud.ps1 start first'}
 $process=Get-Process -Id ([int][IO.File]::ReadAllText("$box/worker.pid")) -ErrorAction SilentlyContinue
 if(!$process -or $process.ProcessName -ne 'Unity'){throw 'Worker offline. Run Chud.ps1 start'}
}
$mail=Join-Path $box $process.Id
if($Command -eq 'sync'){
 if((Invoke-WorkshopRequest status).phase -ne 'edit'){throw 'Use stop before sync'}
 Copy-WorkshopProject
 Invoke-WorkshopRequest refresh
 return
}
if($Command -ne 'start'){$outcome=Invoke-WorkshopRequest $Command}
if($Command -in 'start','play','stop'){
 $expected=if($Command -eq 'stop'){'edit'}else{'paused'}
 do {Wait-Worker;$outcome=Invoke-WorkshopRequest status} until($outcome.phase -eq $expected)
}
if($Command -eq 'shutdown'){if(!$process.WaitForExit(30000)){throw 'Worker still closing'}}
$outcome
