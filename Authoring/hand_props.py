"""Convert the reference's material-colored hand props. Run blender -b --factory-startup -P Authoring/hand_props.py."""
import bpy
from pathlib import Path
import shutil

root = Path(__file__).resolve().parent.parent
target = root / 'Assets/ChudSelect/Art/Rat/Resources'

def print_carton(obj):
    # Coordinates on the supplied 364 x 500 photograph. Map each half of
    # the print separately so the photographed seam follows the hinge.
    mesh = obj.data
    uv = mesh.uv_layers.active or mesh.uv_layers.new()
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    x0,y0,z0 = map(min,zip(*points))
    x1,y1,z1 = map(max,zip(*points))
    print(obj.name, x0,y0,z0,x1,y1,z1)
    faces = {i:p for p in mesh.polygons for i in p.loop_indices}
    for loop in mesh.loops:
        x,y,z = points[loop.vertex_index]
        u,v = (x-x0)/(x1-x0), (z-z0)/(z1-z0)
        if obj.name == 'Lid':
            px = (40+231*u)*(1-v)+(48+213*u)*v
            py = (126+4*u)*(1-v)+(30+5*u)*v
        else:
            px = (48+245*u)*(1-v)+(40+232*u)*v
            py = (428-4*u)*(1-v)+(144+4*u)*v
        normal = obj.matrix_world.to_quaternion() @ faces[loop.index].normal
        if abs(normal.z)>.7:
            # Keep the exposed hinge and inner flap clear of stretched type.
            px,py = 53+42*u, 94+21*(y-y0)/(y1-y0)
        uv.data[loop.index].uv = (px/364,1-py/500)

for name in ['packet', 'lighter']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(root / f'PortReference/Reference/app/assets/{name}.glb'))
    scene = bpy.context.scene
    if name == 'packet':
        for obj in list(scene.objects):
            if obj.name.startswith(('Text','Chevron')):
                bpy.data.objects.remove(obj,do_unlink=True)
            elif obj.name in ('Pack','Lid'):
                print_carton(obj)
    print([(obj.name, [m.name for m in obj.data.materials]) for obj in scene.objects])
    for axis, loc in [('Top',(0,0,1)), ('Front',(0,-1,0)), ('Origin',(0,0,0))]:
        bpy.ops.object.empty_add(location=loc)
        bpy.context.object.name = axis
    fbx = root / f'Authoring/Build/{name}.fbx'
    bpy.ops.export_scene.fbx(filepath=str(fbx), object_types={'MESH','EMPTY'},
        axis_forward='-Z', axis_up='Y', global_scale=1, apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=False, bake_anim=False)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    assert all(k in bpy.data.objects for k in ['Top','Front','Origin','Lid' if name == 'packet' else 'Striker'])
    shutil.copyfile(fbx, target/fbx.name)
