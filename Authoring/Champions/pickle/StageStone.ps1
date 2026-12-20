$ErrorActionPreference='Stop'
& "$PSScriptRoot/StageGrove.ps1" | Out-Null
$file='Library/BriarReview/Assets/ChudSelect/Editor/GroveReview.cs'
$src=Get-Content $file -Raw
$i=$src.IndexOf('                    front.enabled=false;')
$j=$src.IndexOf('                var extra=front.targetTexture;',$i)
$body=Get-Content "$PSScriptRoot/StoneCheck.cs.txt" -Raw
$src=$src.Substring(0,$i)+$body+"`n"+$src.Substring($j)
Set-Content $file $src.Replace('Library/Grove','Library/Stone')
Set-Content Library/BriarReview/Assets/ReviewHud.cs '// No HUD for movement capture.'