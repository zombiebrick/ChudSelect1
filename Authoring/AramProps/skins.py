"""Run in Blender 5.3, with -- --publish to commit both validated skins."""
import bpy,struct,json,sys,bmesh
from pathlib import Path
folder=Path(__file__).resolve().parent
dest=folder.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps'
def vec(p):return struct.pack('<fff',p.x,p.z,-p.y)
def export(model):
    bpy.ops.wm.open_mainfile(filepath=str(folder.parent/'Source/AramProps'/(model+'.blend')))
    mesh,=[o for o in bpy.context.scene.objects if o.type=='MESH']
    rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    m=mesh.data
    bm=bmesh.new()
    bm.from_mesh(m)
    assert all(v.is_manifold for v in bm.verts)
    left=set(bm.verts)
    queue=[left.pop()]
    while queue:
        v=queue.pop()
        for edge in v.link_edges:
            other=edge.other_vert(v)
            if other in left:
                left.remove(other)
                queue.append(other)
    assert not left
    bm.free()
    colors=m.color_attributes['Color']
    assert colors.domain=='POINT'
    m.calc_loop_triangles()
    bones=sorted(rig.data.bones,key=lambda b:len(b.parent_recursive))
    names=[b.name for b in bones]
    assert len(m.vertices)<65536 and len(bones)<64
    out=bytearray(struct.pack('<III',len(m.vertices),len(m.loop_triangles),len(bones)))
    for b in bones:
        key=b.name.encode('ascii')
        out+=struct.pack('<B',len(key))+key+struct.pack('<i',names.index(b.parent.name) if b.parent else -1)+vec(rig.matrix_world@b.head_local)
    for v in m.vertices:
        weights=sorted([(g.weight,names.index(mesh.vertex_groups[g.group].name)) for g in v.groups if g.weight>0],reverse=True)
        assert 0<len(weights)<=4 and abs(sum(w for w,i in weights)-1)<.001
        weights+=[(0.,0)]*(4-len(weights))
        out+=vec(mesh.matrix_world@v.co)
        out+=bytes(max(0,min(255,round(x*255))) for x in colors.data[v.index].color_srgb)
        out+=struct.pack('<4B4f',*[i for w,i in weights],*[w for w,i in weights])
    for tri in m.loop_triangles:out+=struct.pack('<HHH',*tri.vertices)
    return out,dict(vertices=len(m.vertices),triangles=len(m.loop_triangles),bones=names,connected=True)
results={name:export(name) for name in ['Chuddle3','Knight3']}
(folder/'skins.json').write_text(json.dumps({n:a for n,(buf,a) in results.items()},indent=2))
if '--publish' in sys.argv:
    # Keep the existing resource paths and .meta GUIDs for all connected skins.
    for name,(buf,a) in results.items():(dest/(name[:-1]+'2.bytes')).write_bytes(buf)
