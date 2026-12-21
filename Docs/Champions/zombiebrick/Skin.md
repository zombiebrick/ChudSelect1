# Brick Caster single-mesh import

The source is [BrickCasterSkin45.blend](../../../Authoring/Source/BrickCaster/BrickCasterSkin45.blend). The Blender exporter evaluates an arena-density copy with the rig at rest, preserving the named bones, UV seams, portrait fade, cloth morphs and normalized skin weights. A live shader uses the five packed PNG images for the face, knit, shirt, trouser and shoe details. The neck root widens under the shirt and the head pivot sits 17 mm lower. Blender source files stay untouched.

Run Authoring/BrickCaster/Export.ps1 for the staged data and inspect Authoring/Build/BrickCaster/Unity/Audit.json. Use -Publish to copy assets after preview or -Verify to compare hashes. The source and exporter hashes prevent stale publish. Run Blender in background on the same source with -P Authoring/BrickCaster/Audit.py to independently decode the published binary and compare it with the source animation.

## Offline evidence

* Blender 5.3.1 staged and published one mesh of 25,485 vertices, 45,278 triangles and 65 bones, grounded at zero with a bind height of 1.803 metres before arena scaling. Two trouser blend shapes use 1,416 and 1,263 nonzero vertex deltas respectively.
* Hash verification passed for the mesh and five texture resources. The packed ZBC1 buffer has 390 sampled frames at 30 Hz. Validation checked the complete record layout, frame quaternions, indices, normals, eight surface groups and both trouser keys. Twelve Blender pose comparisons spanning the idle, wind-up, recall, ultimate, collapse and revival had a maximum pivot error of 0.040 mm after the neck adjustment.
* The Unity 2022.3.62f3 bundled Mono compiler accepted ZombieBrickSurfaces.cs against the engine modules. A single shared mesh, material and read-only pose table serve character instances. Each view has its own transforms and cloth weights.
* The integration owner controls Unity and records actual lighting, contrast, silhouette, applied motion, gallery and match evidence separately in MIGRATION.md. Shader compilation, live framerate and multiplayer views were not tested by this exporter reviewer.
