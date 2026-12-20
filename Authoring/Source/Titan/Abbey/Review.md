# The Holy Crick · Abbey review

Docs/Tools/README.md. Root controls the Unity worker and captures the training baseline. Compare the attached Cathedral Sweep at normal zoom. Key failure cases are a filled-in rose, a bell lost in masonry and a door blocked by the objective plinth. Match the low-angle silhouette at each Blender stage. Inspect the separated fragments and lit materials again in Unity.

## 20 December · Agent 3

Pass1 establishes the open arch and two distinct belfry heights. Pass2 adds tracery and archivolts. Pass3 adds the bronze insignia, damask and lanterns. Pass4 makes the rose legible and repeats the pinnacles. Pass5 tests chamfering. Inspecting the renders revealed the buttresses ended above ground, the banners lacked supports and the roof trim cut through the roof. Pass6 fixes all three, and limiting fine bevels avoids spending nearly 89k triangles on the front. Pass7 carries the insignia onto the gable. Pass8 adds projecting stone courses. Pass9 tears the banners, varies the broken parapets and scatters broken ashlar below them. Pass10 seats the bell beam, adds plinth courses and removes a flush wall overlap. The opening remains clear, and the bronze bell sits in silhouette. The rear remains a ruin. Shell/pass07 reads warmer green than the blue-green in Claw/Pass9. Compare both against the fog at contact.

Blender 5.3.1 rendered each numbered pass at 920 × 486 from one camera. Reviewed 1, 3, 5, 7, 9 and 10 directly. Reimported the published files with verify.py. Abbey had 25 named meshes and 48,762 triangles at 32.357 × 4.745 × 23 m. Bell had 17 meshes and 11,076 triangles at 5.869 × 5.869 × 18.1 m. Both retained UVs and materials. The editable .blend stages the bell beside the facade while the FBX files each use their own origin. Use 3 m repeating stone textures. Foundation meshes stay fixed. Each Fracture mesh has a centred pivot. Unity import direction, occlusion under attack, host and guest fragments, actual lighting and cost await integration review.

From this directory, run Blender on the generator with the desired stage number. Omit --publish for previews. Publishing also regenerates the editable file, so preserve hand edits first.

```powershell
$blender = "$env:ProgramFiles/Blender Foundation/Blender 5.3/blender.exe"
& $blender -b --factory-startup -t 4 --python-exit-code 1 -P ./abbey.py -- --publish 10
& $blender -b --factory-startup -t 4 --python-exit-code 1 -P ./verify.py
```
