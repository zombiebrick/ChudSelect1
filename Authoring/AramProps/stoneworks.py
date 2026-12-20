"""Blender 5.3.1 -b --factory-startup -P Authoring/AramProps/stoneworks.py
Convert the original Relics blockouts into sculpted, manifold stonework and market stall.
Preview by default. Use -- --existing --publish to export the saved models."""
import bpy,bmesh,struct,sys
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from math import pi,sin,cos,atan2
from pathlib import Path
here=Path(__file__).resolve().parent
base=here.parent/'Source/AramProps'
dest=here.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps'
ctx=bpy.context
bpy.context.preferences.filepaths.save_version=0
target=base/'Stoneworks.blend'
spec={'turret':(6,.035),'nexus':(5,.035),'shop':(3.497,.028)}
def islands(bm):
    for v in bm.verts:v.tag=False
    parts=[]
    for v in bm.verts:
        if v.tag:continue
        v.tag=True
        part=[v]
        for p in part:
            for e in p.link_edges:
                w=e.other_vert(p)
                if not w.tag:
                    w.tag=True
                    part.append(w)
        parts.append(part)
    return sorted(parts,key=len,reverse=True)
def seams(mesh,name):
    bm=bmesh.new()
    bm.from_mesh(mesh)
    def bind(pos,scale,key):
        geo=bmesh.ops.create_cube(bm,size=1)
        for v in geo['verts']:
            v.co=V([p+d*t for p,d,t in zip(pos,scale,v.co)])
        for face in {f for v in geo['verts'] for f in v.link_faces}:face.material_index=mesh.materials.find(key)
    if name=='shop':
        bind((0,0,.377),(.64,.64,.488),'633933')
        bind((0,0,2.69),(3.35,.151,.36),'633933')
        bind((0,-.84,.157),(3.69,.38,.145),'633933')
        for side in [-1,1]:
            bind((side*1.41,-1.25,2.42),(.073,.073,.75),'282128')
            bind((side*1.59,.0,2.57),(.15,2.06,.23),'633933')
            for end in (-1,1):
                bind((side*1.59,end*.925,2.704),(.135,.135,.32),'633933')
    bm.to_mesh(mesh)
    bm.free()
def sculpt(ob,h,voxel):
    bpy.ops.object.select_all(action='DESELECT')
    ctx.view_layer.objects.active=ob
    ob.select_set(True)
    m=ob.data
    seams(m,ob.name)
    m.calc_loop_triangles()
    keys=[m.materials[t.material_index].name for t in m.loop_triangles]
    tree=BVHTree.FromPolygons([v.co.copy() for v in m.vertices],[list(f.vertices) for f in m.loop_triangles],all_triangles=True)
    m.remesh_voxel_size=voxel
    m.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    soften=ob.modifiers.new('Worn edges','SMOOTH')
    soften.factor=.58
    soften.iterations=4
    bpy.ops.object.modifier_apply(modifier=soften.name)
    dec=ob.modifiers.new('Carve','DECIMATE')
    dec.ratio=min(1,18400/(len(m.polygons)*2))
    dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
    bm=bmesh.new()
    bm.from_mesh(m)
    groups=islands(bm)
    print(ob.name,'components before cleanup',[(len(g),list(g[0].co)) for g in groups[:9]],flush=True)
    # Discard enclosed debris. Retain the levitating gemstone and its orrery.
    keep=3 if ob.name=='nexus' else 2 if ob.name=='turret' else 1
    drop=[v for i,g in enumerate(groups) if i>=keep or len(g)<80 for v in g]
    if drop:bmesh.ops.delete(bm,geom=drop,context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(m)
    bm.free()
    bottom=min(v.co.z for v in m.vertices)
    height=max(v.co.z for v in m.vertices)-bottom
    assert abs(height-h)<.2
    for f in m.polygons:
        p=f.center
        x,y,z=p
        key=keys[tree.find_nearest(p)[2]]
        if ob.name=='turret' and 3.198<z<3.34:
            key='236663'
        if ob.name=='shop':
            if z>2.57:key='236663'
            if y<-1.37 and z>2.289 and z<2.57:key='c7b69a'
            if y<-1.37 and 2.16<z<2.289:key='cc9046'
            if y<-1.02 and .17<z<1.04 and key in ('633933','9b6141'):key='633933'
        f.material_index=m.materials.find(key)
    for v in m.vertices:v.co.z=(v.co.z-bottom)*h/height
    m.update()
def export(ob):
    m=ob.data
    bm=bmesh.new()
    bm.from_mesh(m)
    m.calc_loop_triangles()
    count=len(m.loop_triangles)
    stats=dict(components=len(islands(bm)),nonmanifold=sum(not v.is_manifold for v in bm.verts),inconsistent=sum(not e.is_contiguous for e in bm.edges),tris=count,volume=bm.calc_volume(signed=True),height=ob.dimensions.z)
    print(ob.name,stats,flush=True)
    bm.free()
    assert stats['nonmanifold']==0 and not stats['inconsistent'] and stats['volume']>0 and count<20000 and stats['components']==1
    buf=bytearray(struct.pack('<I',count))
    flags={'236663':1,'47a79c':2,'66ffdd':3,'ffb45a':4,'cc9046':5,'f4cf85':5}
    for tri in m.loop_triangles:
        c=m.materials[tri.material_index].name
        buf.extend(bytes.fromhex(c)+bytes([flags.get(c,0)]))
        for i in tri.vertices:
            x,y,z=m.vertices[i].co
            buf.extend(struct.pack('<fff',x,z,-y))
    return buf
def proof():
    sc=bpy.context.scene
    sc.world=bpy.data.worlds.new('Evening')
    sc.world.color=(.22,.26,.34)
    bpy.ops.object.light_add(type='SUN',rotation=(.5,-.63,-.23))
    bpy.context.object.data.energy=3
    bpy.ops.object.camera_add(location=(4,-20,9))
    cam=sc.camera=bpy.context.object
    cam.rotation_euler=(V((0,0,2.57))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=14.3
    sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2
    sc.render.resolution_x=1030;sc.render.resolution_y=540
    sc.render.filepath=str(here/'stoneworks.png')
    bpy.ops.render.render(write_still=True)
if '--existing' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(target))
else:
    bpy.ops.wm.open_mainfile(filepath=str(base/'Relics.blend'))
    bpy.data.objects.remove(bpy.data.objects['acolyte'],do_unlink=True)
    for name,(h,voxel) in spec.items():sculpt(bpy.data.objects[name],h,voxel)
buffers={name:export(bpy.data.objects[name]) for name in spec}
if '--existing' not in sys.argv:bpy.ops.wm.save_as_mainfile(filepath=str(target))
if '--publish' in sys.argv:
    for name,buf in buffers.items():(dest/(name+'.bytes')).write_bytes(buf)
else:proof()
