"""Verify the published FBX geometry in a clean Blender scene."""
import bpy, json
from pathlib import Path
here = Path(__file__).parent
audit = json.loads((here/'Audit15.json').read_text())
for name, spec in audit.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    src = here.parents[3]/'Assets/ChudSelect/Resources/Titan'/(name+'.fbx')
    bpy.ops.import_scene.fbx(filepath=str(src))
    objects = [o for o in bpy.context.scene.objects if o.type=='MESH']
    assert sorted(o.name for o in objects)==sorted(spec['objects'])
    assert sum(len(o.data.loop_triangles) for o in objects)==spec['triangles']
    assert all(o.data.uv_layers and o.data.materials for o in objects)
    points = [o.matrix_world@v.co for o in objects for v in o.data.vertices]
    size = [round(max(p[i] for p in points)-min(p[i] for p in points),3) for i in range(3)]
    assert all(abs(a-b)<.01 for a,b in zip(size,spec['dimensions'])),size
    print(name,len(objects),size,'OK')


