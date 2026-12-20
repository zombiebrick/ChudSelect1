# Restore the specific Cleveland Museum CC0 photographs referenced by Atlas.py.
$ErrorActionPreference='Stop'
$cache=(New-Item -ItemType Directory -Force "$PSScriptRoot/../../../Library/AramPhotos").FullName
$records=Get-Content "$PSScriptRoot/Sources.json" -Raw | ConvertFrom-Json
$records | ForEach-Object -ThrottleLimit 4 -Parallel {
    $file=Join-Path $using:cache "$([int]$_.id).jpg"
    if($_.share_license_status -ne 'CC0' -or $_.photo -notlike 'https://openaccess-cdn.clevelandart.org/*'){throw 'Unexpected photo source'}
    if(!(Test-Path $file)){
        Invoke-WebRequest -Uri $_.photo -OutFile $file -TimeoutSec 30 -MaximumRetryCount 2
    }
}
