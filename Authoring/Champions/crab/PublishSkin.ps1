param([string]$Version = '04',[switch]$Publish)
$ErrorActionPreference='Stop'
$blender=Join-Path $env:ProgramFiles 'Blender Foundation/Blender 5.3/blender.exe'
$env:OPENBLAS_NUM_THREADS='1'
foreach ($task in 'export','verify') {
    & $blender -b -t 2 --factory-startup --disable-autoexec --python-exit-code 1 -P "$PSScriptRoot/skin.py" -- $task $Version
    if($LASTEXITCODE){throw "$task failed"}
}
foreach($name in 'kacper','crabPhoto'){
    Get-Content "$PSScriptRoot/stage/Skin_$name.json"
    if($Publish){
        $file="$PSScriptRoot/stage/Skin_$name.bytes"
        $dest="$PSScriptRoot/../../../Assets/ChudSelect/Champions/crab/Resources/Kacper/Skin_$name.bytes"
        Copy-Item -LiteralPath $file -Destination $dest
        if((Get-FileHash $file).Hash -ne (Get-FileHash $dest).Hash){throw "$name copy failed"}
    }
}
