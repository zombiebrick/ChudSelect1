# Hall of Five and podium

The cathedral is a Blender environment. The meshes in Hall.blend are the editable source. Unity receives six static mesh batches via Resources/Hall.bytes, with material IDs assigned by Blender material name. The named Floor batch renders separately from the mirrored architecture. Keep those names. Shader materials implement leaded glass, reflective marble, masonry, moving cloth, candlelight and dust. Material slot names are listed in publish.py. The gold and teal turntable is a separate generated lathe in HeroStage.

Save Blender edits before exporting. From the project root run

```powershell
$b='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$env:BLENDER_USER_RESOURCES=(Resolve-Path Authoring/Cathedral).Path
& $b -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 Authoring/Cathedral/Hall.blend -P Authoring/Cathedral/publish.py
```

hall.py rebuilds Hall.blend from scratch and publishes it. This overwrites manual edits, so only use it to regenerate the initial scene.

CathedralHall uses layer 26 for marble and 27 for the hall. The half-resolution style reflection uses a fixed 512 by 288 texture. Its camera mirrors the lobby camera tilt at floor height. Both cameras and the local URP volume are disposed when leaving the menu. The light shafts are animated translucent surfaces.

HeroStage renders a separate 800 to 2048 pixel square layer 28 portrait. It reuses Daniel and his action mixer, the existing Kacper and Briar rig loaders, Ben and Lord. After changing Daniel’s materials or FBX sub-assets use Chud Select > Rebind lobby Daniel. Capture portraits after the camera has rendered and preserve the RenderTexture alpha.
