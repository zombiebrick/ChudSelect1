$ErrorActionPreference='Stop'
$editor="C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/MonoBleedingEdge"
& "$editor/bin/mono.exe" "$editor/lib/mono/4.5/mcs.exe" -r:System.Drawing -out:Library/Abbey.exe Authoring/Frontend/Abbey.cs
if($LASTEXITCODE){throw "Compile failed"}
& ./Library/Abbey.exe
