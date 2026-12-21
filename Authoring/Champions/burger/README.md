# Ben movement and burger review

Work from the project root in Blender 5.3.1. The editable finished file is Authoring/Source/burger/Ben_18_Supper.blend. Keep hand edits in a versioned copy before regenerating. To rebuild from Ben_12_Handling.blend, run each script on the previous output. The numbered files are outside Assets.

| Authoring/Champions/burger | Output under Authoring/Source/burger | Review |
| --- | --- | --- |
| stride.py | Ben_14_Stride.blend | -- --preview --quick renders walks, sprint, crouch, directional travel and jumps |
| brake.py | Ben_15_Brake.blend | -- --review renders the braking contacts |
| feast.py | Ben_16_Feast.blend | Replaces Treat with vertex-painted food geometry |
| eat.py | Ben_17_Eat.blend | -- --preview --quick renders the hand and head poses |
| seams.py | Ben_18_Supper.blend | Cuts and joins the garment surfaces and adds the facial morphs |
| inspect_export.py | Build/Tailored.fbx and Build/Tailored.json | Reimports and compares the rig, animation names, shape keys, mesh, weights, UVs, materials and stress poses |

For example, run the following in PowerShell after adapting the executable path to your installation.

```powershell
$blender=(Get-ChildItem 'C:/Program Files/Blender Foundation/*/blender.exe')[0].FullName
& $blender -b Authoring/Source/burger/Ben_18_Supper.blend --python-exit-code 1 -P Authoring/Champions/burger/inspect_export.py
```

The seam pass is tied to the topology in the source file. Rerun it only on the unstitched input. The head, mouth, hair, attachments and weapon share the skinned renderer while retaining separate material or detail surfaces. Independent accessories must move with their assigned bone. Keep the imported 3-slot order and enable blend shape import. Replace only the published FBX after inspecting the preview and JSON, retaining its .meta. Do not replace a rig in an active Play session.

## Motion

The forward, reverse and lateral clips share right and left contact phases at 0 and 0.5. BenView advances one phase by measured travel. A stop uses the last travel vector to pick a brake direction, with 29 ticks of recovery. The displacement, scuffs and squeak are presentation only. During pickup the upper body can eat while the lower body finishes a skid. Firing and aiming have priority over the eating arm pose. The face and cut-in still play. The pickup awards armor immediately on the host.

## Evidence

The integration owner can run Supper.ps1 -Take NAME on a fresh paused offline burger to sample the pickup, chomp, recovery, fire, strafe and brake. For a movie, start again at tick zero and run SupperFilm.ps1 -Take NAME. Reassemble with Blender -b --factory-startup -P Authoring/Champions/burger/supper_film.py -- Library/NAME. The isolated camera capture excludes HUD and live audio. The edit places Devour, Skid and Tommy samples on the matching frames. Review the actual HUD using the separate stills. Node scripts devour.cjs, skid.cjs and tommy.cjs regenerate these audio assets.
