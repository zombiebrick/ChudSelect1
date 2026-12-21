# Zombie Brick production

Run from the Unity project root with Blender 5.3, Python and Pillow. Coordinate with the integration owner. Stay out of active Play when replacing assets.

1. Run `./Authoring/ZombieBrick/Export.ps1 -Verify` for a read-only comparison of existing build outputs and runtime assets. This requires the local Build folder. It checks structural compatibility, not visual fidelity.
2. Save custom Blender edits separately before regenerating. Run `./Authoring/ZombieBrick/Export.ps1` to rebuild the painted textures, puppet, animation library and tablet sheet. This rewrites generated source blends and staging files outside Unity. Add `-FromBlend` to retain the existing Performance.blend timeline. Keep the joint order and clip boundaries defined in Performance.py.
3. Inspect Authoring/Build/ZombieBrick. Review Audit.json, Full, Rear, Half, Exposed, Spine and Detail renders. Check Performance.json and Tab/TabFlipbook.png. A successful preview writes Bundle.json with input and output hashes.
4. Run `./Authoring/ZombieBrick/Export.ps1 -Publish` only after review. It checks the receipt before copying, rebuilds the HUD and audio, then validates again. Rerun preview if an input changed. Keep Unity metadata. The separate direct Performance.ps1 shortcut writes into Unity and bypasses staging.
5. For the Unity particle prefab use [the particle workflow](../../Docs/Champions/zombiebrick/Particles.md). Use [the tools guide](../../Docs/Tools/README.md) for Change Review, visual checklist and repeated live captures.

## Ten offline checks

The validator covers brick counts by region and last-piece assignment, triangle budget, source-to-runtime file hashes, texture dimensions, all tablet frames, FBX node names and indexed joint order, clip timing and movement counts, normalized rotations and loop closure, beating heart with jaw and gut motion, and HUD glyphs plus sound and effect dependencies. Blender checks individual brick faces during generation. Review actual animation, compression, impacts, silhouettes and audio in the game separately.

Alley Cat passed staging, publication and read-only validation at 43,402 triangles on 2026-12-21. The single AlleyCat skin has 28 bones. Performance keys animate 27, with the bottle driven by a spring. The editable file retains hidden control geometry for the copy-transform rig. Only the armature, weighted skin, detachable blocks and ability props export. Keep AlleyCat.png at its original size for the painted UV islands and Sprays.png for the curved brick courses. The runtime drape handles Guts scale and motion.

