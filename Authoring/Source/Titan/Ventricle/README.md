# Ventricle

Run Blender 5.3.1 from the project root to regenerate this procedural source and review the inventory before copying the exported bytes into Unity.

```powershell
$blender="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"
$d="Authoring/Source/Titan/Ventricle"
& $blender -b --factory-startup --python-exit-code 1 -P "$d/build.py"
& $blender -b "$d/Ventricle.blend" --python-exit-code 1 -P "$d/preview.py"
Get-Content "$d/audit.json"
# Inspect Audit.png and audit.json before publishing
Copy-Item "$d/Ventricle.bytes" Assets/ChudSelect/Resources/Titan/Ventricle.bytes
```

Carapace.png, Gill.png and Audit.png show the green, exposed and hardened stages with the underlying Claw.blend for fit. The Blender Workbench views isolate layers with solid materials. The runtime controls the contact, pulse and timing in Hemolymph.shader. Regenerating replaces Ventricle.blend. Save manual sculpt experiments separately.

The VEN1 file stores two meshes, each with vertex and index counts followed by position, normal, material tag, delay and island center as eleven floats per vertex, followed by 16-bit triangle indices. PresentationCoverage validates the binary and the shader. Inspect the broken hand, t=44, 55 and 76 of MoltFrame, and both cell faces in motion before shipping.
