# Run ./Authoring/AramHud/Paint.ps1 from the project root with pwsh 7.
param([string]$Hero)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/Illuminator.cs" -ReferencedAssemblies System.Drawing.Common.dll,System.Drawing.Primitives.dll,System.ComponentModel.Primitives.dll,System.Private.Windows.Core.dll,System.Private.Windows.GdiPlus.dll,System.Runtime.InteropServices.dll,System.Numerics.Vectors.dll
if($Hero){[Illuminator]::Run($PSScriptRoot,$Hero)}else{[Illuminator]::Run($PSScriptRoot)}
