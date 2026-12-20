# Bells above the sea

SkyIsles.blend holds the editable meshes in four batches. Saint Aurelia is the church and twin cataract. Sunspire is the castle and river. Reaches contains the distant islands and close framing terrain. Swallows carries the flock. The Unity shader animates the sky, cloud banks, sails, falls, spray and birds. It addresses Blender material slots by their names in publish.py. Keep the names intact.

To republish manual changes, save the Blender file and run from project root

```powershell
$b='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$env:BLENDER_USER_RESOURCES=(Resolve-Path Authoring/SkyIsles).Path
& $b -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 Authoring/SkyIsles/SkyIsles.blend -P Authoring/SkyIsles/publish.py
```

isles.py rebuilds the entire Blender file and publishes it. Regenerating replaces manual edits. Keep a backup of custom changes before regeneration. The Unity runtime in Assets/ChudSelect/Frontend/Stage uses layer 27, with an isolated post-processing volume. Dispose CathedralHall before entering SkyIsles. The character turntables still use layer 28. The camera settles over 2.39 seconds.

The revised vista has 65,975 faces. The two new leaf slots consume the existing DanielHarbour Autumn and Fir alpha textures. Author each card as a quad from lower left through lower right, upper right and upper left. UVs come from that order on import. Patina and Relief come from the spawn area. The church uses small rosettes, an elevated bridge connects it to Sunspire, and the falls disperse in mist. For framing, adjust the physical camera in SkyIsles.Tick separately from the render texture sizes in FrontLineup. The settled camera is at Z -14.7 with 52.5 degrees vertical field of view.
