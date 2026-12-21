"""Export props only. Run blender -b Authoring/Source/BrickCaster/BrickCaster.blend -P Authoring/BrickCasterEffects/Casting.py -- [--publish]."""
import bpy as b
from pathlib import Path
from struct import pack
import sys

root=Path(__file__).resolve().parents[2]
assets=root/'Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/FX'
preview=root/'Authoring/Build/BrickCasterEffects'
preview.mkdir(exist_ok=True,parents=True)
stage=preview/'Casting.bytes'
scene=b.context.scene
scene.frame_set(1)
objects=scene.objects
graph=b.context.evaluated_depsgraph_get()
# Each colour is baked from the Blender Principled base colour.
def mesh(items, apply_modifiers=True, children=True):
    verts={}
    indices=[]
    for item in items:
        if item.type not in ('MESH','CURVE'): continue
        source=item.evaluated_get(graph) if apply_modifiers else item
        data=source.to_mesh()
        data.calc_loop_triangles()
        for tri in data.loop_triangles:
            m=data.materials[tri.material_index]
            glow=255 if m.name.startswith("Molten") else 0
            tint=[min(255,max(0,round(255*v))) for v in m.diffuse_color[:3]]
            for k in tri.loops:
                p=data.vertices[data.loops[k].vertex_index].co
                n=data.corner_normals[k].vector
                if children:
                    mat=item.matrix_local
                    p=mat@p
                    n=(mat.to_3x3().inverted().transposed()@n).normalized()
                v=pack('<6f4B',p.x,p.z,-p.y,n.x,n.z,-n.y,*tint,glow)
                indices.append(verts.setdefault(v,len(verts)))
        source.to_mesh_clear()
    assert 0<len(verts)<65535 and len(indices)%3==0
    print('PROP',items[0].name,len(verts),len(indices)//3,flush=True)
    return pack('<ii',len(verts),len(indices))+b''.join(verts)+pack('<%dH'%len(indices),*indices)

props=[mesh([objects['Firebrick']]),
       mesh([objects['Firebrick']],False),
       mesh(list(objects['Paw strike 1'].children)),
       mesh([objects['Fractured paving']],False,False)]
data=b'ZBC1'+b''.join(props)
if '--publish' in sys.argv:
    assert stage.read_bytes()==data, 'preview changed'
    (assets/stage.name).write_bytes(data)
else:
    stage.write_bytes(data)
