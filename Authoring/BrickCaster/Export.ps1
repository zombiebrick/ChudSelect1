param([switch]$Publish,[switch]$Verify)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try {
    $stage='Authoring/Build/BrickCaster/Unity'
    $dest='Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/Caster'
    $source='Authoring/Source/BrickCaster/Brickmancer.blend'
    $script='Authoring/BrickCaster/Export.py'
    if(!$Publish -and !$Verify) {
        $blender=Get-ChildItem "$env:ProgramFiles/Blender Foundation/Blender 5.3*/blender.exe" | Select-Object -First 1
        & $blender.FullName -b $source -t 10 --python-exit-code 1 -P $script
        if($LASTEXITCODE){throw 'Caster export failed'}
    }
    $audit=Get-Content "$stage/Audit.json" -Raw|ConvertFrom-Json
    if((Get-FileHash $source).Hash -ne $audit.input -or (Get-FileHash $script).Hash -ne $audit.script){
        throw 'Stale export. Preview and inspect again.'
    }
    foreach($file in $audit.assets.PSObject.Properties){
        if((Get-FileHash "$stage/$($file.Name)").Hash -ne $file.Value){throw "Changed staging file $($file.Name)"}
    }
    if($Publish){
        foreach($file in $audit.assets.PSObject.Properties){
            Copy-Item -LiteralPath "$stage/$($file.Name)" -Destination $dest
        }
    }
    if($Publish -or $Verify){
        foreach($file in $audit.assets.PSObject.Properties){
            if((Get-FileHash "$dest/$($file.Name)").Hash -ne $file.Value){throw "Changed live file $($file.Name)"}
        }
    }
    "PASS $($audit.bones) bones, $($audit.vertices) vertices, $($audit.triangles) triangles, $($audit.frames) poses"
} finally {
    Pop-Location
}
