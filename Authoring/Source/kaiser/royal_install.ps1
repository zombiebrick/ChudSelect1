$ErrorActionPreference='Stop'
$src=$PSScriptRoot
$dest='Assets/ChudSelect/Champions/kaiser/Resources/Kaiser'
node "$src/testRoyal.cjs"
if($LASTEXITCODE){throw 'Royal motion failed'}
foreach($file in 'RoyalWarden.fbx','RoyalMog.fbx','RoyalPatina.png','RoyalWardenMotion.bytes'){
 $target=Join-Path $dest ($file.Replace('WardenMotion','Motion'))
 Copy-Item -LiteralPath "$src/$file" -Destination $target
 if((Get-FileHash -LiteralPath "$src/$file").Hash -ne (Get-FileHash -LiteralPath $target).Hash){throw $file}
}
