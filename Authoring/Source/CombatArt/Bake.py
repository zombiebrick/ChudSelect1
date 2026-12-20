"""Rebake the editable metalwork, rose window and illuminated page, optionally -- --publish."""
import pathlib, shutil, sys
import bpy

source = pathlib.Path(__file__).resolve().parent
root = source.parents[2]
build = root / 'Authoring/Build/CombatArt'
build.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(source / 'Parish.blend'))
scene = bpy.context.scene
assert scene.camera and scene.render.film_transparent
assert scene.render.resolution_x == scene.render.resolution_y == 1536
for label, count in [('Lion of the guard', 2), ('Nave tracery', 1), ('Illuminated leaf', 1)]:
    objects = [o for o in scene.objects if o.name.startswith(label)]
    assert len(objects) == count and all(o.data.polygons for o in objects), label
assert any(i.packed_file and 'RoyalPatina' in i.name for i in bpy.data.images)
print('Parish source audit passed')
if '--audit' not in sys.argv:
    output = build / 'Parish.png'
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)
    if '--publish' in sys.argv:
        shutil.copyfile(output, root / 'Assets/ChudSelect/Frontend/Match/Resources/CombatArt/Parish.png')
