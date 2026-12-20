"""Convert the original gnash.glb with orientation and scale markers."""
import bpy
from pathlib import Path
import shutil
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(root/'PortReference/Reference/app/assets/gnash.glb'))
for name,loc in [('Up',(0,0,1)),('Front',(0,-1,0)),('Origin',(0,0,0))]:
    bpy.ops.object.empty_add(location=loc)
    bpy.context.object.name=name
path=root/'Authoring/Build/Gnash.fbx'
bpy.ops.export_scene.fbx(filepath=str(path),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(path))
for name in ['BottomTeeth','TopTeeth','Front','Origin','Up']:
    print(name,bpy.data.objects[name].dimensions)
shutil.copyfile(path,root/'Assets/ChudSelect/Art/Rat/Resources/Gnash.fbx')
