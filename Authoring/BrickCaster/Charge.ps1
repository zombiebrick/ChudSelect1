# Rebuild the whole VOICEVOX set together to keep the sustained vowel and release matched.
$ErrorActionPreference='Stop'
py "$PSScriptRoot/Tsumugi.py"
if($LASTEXITCODE -ne 0){throw 'VOICEVOX generation failed. Check Library/Vox.'}
