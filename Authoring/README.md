# Blender authoring

Use Blender for modelling, rigging, animation and environment art. Work on editable .blend files under Authoring/Source. Daniel21.blend started as a copy of PortReference/Authoring/Daniel21.blend. Keep PortReference immutable and all .blend files outside Unity Assets.

Run these PowerShell commands from the Unity project root. The first builds and audits without touching Unity. The second also updates the two files under Assets/ChudSelect/Art/Rat, preserving Unity .meta files.

```powershell
./Authoring/Export.ps1 -Preview
./Authoring/Export.ps1 -Publish
```

The wrapper detects Blender under Program Files. To choose a build, pass -Blender 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' or set BLENDER_EXE. Tested with 5.3.1. Background mode uses factory settings, disabled automatic script execution and a project-local resource cache. Save Blender edits before running. The export process never saves the scene. Review Build/Daniel.png after -Preview and Build/audit.json after a successful run. A failed run may leave partial or stale staging files.

## Daniel contract

* Mesh Daniel, armature Rig, metres, Blender -Y facing and Z up. FBX -Z forward and Y up, file units enabled and scale 1. Preserve hierarchy including sockets. No added leaf bones. Export all actions at one sample per frame, 30 fps in the source, with no curve simplification or additional NLA takes.
* The audit checks normalized skinning, the 18-bone tail chain, bone motion in all nine expected RAT_ clips, UVs, vertex colors and 11 slots. A clean-scene FBX reimport checks dimensions, vertex count, influence counts, tail coverage, material names, action ranges and shape key names. Jaw and the three socket bones have no direct vertex weights in this source.
* Keep face_rat packed in the .blend. The exporter decodes the packed JPEG and writes an external sRGB PNG with Standard color management. Complex Blender node networks need Unity material equivalents. Use linear vertex colors for Satin enamel, multiply them by face_rat on Facial projection, and retain Ring and Fur base colors.
* In Unity use a Generic rig, preserve bones and blend shapes, disable root motion and loop Scurry. After publishing, verify orientation, floor contact, face UVs and clip playback in Unity. The Blender preview is a separate Cycles render of the source.
* This entry point targets Daniel only. For additional assets, reuse the FBX axis and unit conventions, add asset-specific checks and publish paths, and omit animation and skeleton settings for static meshes.

## Supplemental rat animation

Run this command from the project root to regenerate the three in-place body clips. Omit --publish to stage only. This generator reads Source/Daniel21.blend, replaces actions in memory and saves a separate editable Build/Motion.blend. Regeneration overwrites that generated copy, so save manual variations separately under Source first. Neither the original nine clips nor Daniel.fbx change.

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --disable-autoexec -t 4 Authoring/Source/Daniel21.blend --python-exit-code 1 -P Authoring/motion.py -- --publish
```

The generator bakes a rig-only Build/Motion.fbx at 50 fps and validates the reimport before copying to Assets/ChudSelect/Art/Rat/Resources/Motion.fbx. All 60 bones retain their parents. Body and the tail remain at rest for runtime movement and secondary animation. The idle and sweep keep all four paws planted. Use the Generic hierarchy and select by clip suffix.

| Suffix | Duration | Sampling |
| --- | --- | --- |
| RAT_Idle | 4 s | Loop breathing, two sniffs, glances and offset ear flicks |
| RAT_Jump | 0.8 s | Nonlooping compression, spring, tuck, reach and landing. Align touchdown near normalized 0.87 |
| RAT_Sweep | 0.24 s | Nonlooping counterpose with shoulders lagging the hip turn. Drive the tail separately |

## Packet and lighter

From the project root, run the following to rebuild and publish both original props. The script reads GLBs from PortReference, validates object names and orientation markers on reimport, and writes FBXs under Art/Rat/Resources. RatSmoke applies URP materials and drives lid, fingers and ignition. Preserve the object names and Origin, Front and Top markers.

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --disable-autoexec --python-exit-code 1 -P Authoring/hand_props.py
```

## Nape correction

Daniel exports apply nape.py in memory once to the original working mesh. The spine-weighted neck cap protruded when the torso rose and the head counter-rotated. The exporter deletes the 314-vertex cap and its 1,980 fur triangles. It extends the upper trunk and its coat across all six shape keys and the basis. Expect 121,017 vertices after export and FBX reimport. Keep Source/Daniel21.blend uncorrected to avoid applying the correction twice. Re-identify the neck and fur ranges after topology changes. The original mesh, shape key names, vertex ordering, material slots and animation data remain available in Source.
The same pass tapers ForeL and ForeR toward the shoulder sockets, blends their per-corner colors toward the flank palette, and extends the nape toward the skull for quadruped movement.


## Coat, teeth and HUD

The Daniel export runs groom.py after the neck edit. It separates the free tips of the existing triangular fur cards from their roots via vertex alpha. Do not strip vertex colours. The coat uses the same wind displacement in colour, shadow and depth passes. Head fibers extend over the crown and behind the ears. Source files remain unchanged.

Run Blender in background mode with --factory-startup --disable-autoexec --python-exit-code 1 -P Authoring/gnash.py to rebuild the two rodent incisors from gnash.glb, including the alignment markers. Run ./Authoring/HudArt.ps1 with PowerShell on Windows to rasterize the five editable WPF vector badges. The 3D inventory and held pack share the packet FBX and supplied photograph. Their separate cameras use runtime layers 29 and 30.
From the project root, run Blender in background mode with --factory-startup --python Authoring/cheese_prop.py to rebuild the stylized CheeseProp.fbx cosmetic directly in Art/Rat/Resources. Its named Origin, Tip and Face transforms are runtime anchors. Exit Play mode before publishing.


### Crick motion and mantle

Use Blender 5.3 in background mode with -noaudio, --python-exit-code 1 and the following paths relative to Authoring/Source/kaiser. Retain .meta files on publication.

* Run -b 12-Warden.blend -P royal_mantle.py -- Warden and repeat with 12-Mog.blend and Mog. This separates the 3,315 vertex Brocade from the armour. Review the 13-* sources and round-trip checks before copying Refined/MantleWarden.fbx and MantleMog.fbx to the existing RoyalWarden.fbx and RoyalMog.fbx in Assets/ChudSelect/Champions/kaiser/Resources/Kaiser. Reapply this step whenever regenerating the 12-* skins. IronMotion replaces only the separated velvet at runtime.
* Run -b 12-Warden.blend -P royal_stride.py -- save to regenerate the nine-clip override and editable RoyalStride.blend. The script checks shoulder contact and writes RoyalStride.bytes to Kaiser resources on success. iron_ward.py uses the same input for IronWard.blend and IronWard.bytes. Review the pommel heights before copying IronWard.bytes.
* Run -b 11-Warden.blend -P RoyalChain/bake.py -- save, then -b --factory-startup -P RoyalChain/clearance.py. Run node RoyalChain/verify.cjs and check the after section of RoyalChain/clearance.json before copying RoyalChain/RoyalMotion.bytes to Kaiser resources. This rig is the motion donor. The 13-* models provide the displayed skin.
