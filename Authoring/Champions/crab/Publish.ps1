$ErrorActionPreference='Stop'
node "$PSScriptRoot/audit.cjs"
if($LASTEXITCODE){throw 'Audit failed'}
$out=Join-Path $PSScriptRoot '../../../Assets/ChudSelect/Champions/crab/Resources/Kacper'
foreach($name in 'crabPhoto','kacper','bober'){
    Copy-Item -LiteralPath "$PSScriptRoot/stage/$name.bytes" -Destination $out
    if($name -ne 'bober'){Copy-Item -LiteralPath "$PSScriptRoot/stage/$name.jpg" -Destination "$out/face_$name.jpg"}
}
foreach($name in 'bober','papers','miau','eagle','stand','returnCat'){
    Copy-Item -LiteralPath "$PSScriptRoot/stage/voice_$name.wav" -Destination $out
}
