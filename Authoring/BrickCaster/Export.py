"""Export the artist's one-mesh caster, its two ripple keys and 30 Hz local poses."""
from pathlib import Path
import hashlib
import json
import math
import struct

import bpy
from mathutils import Matrix, Vector

source=Path("Authoring/Source/BrickCaster/Brickmancer.blend")
stage=Path("Authoring/Build/BrickCaster/Unity")
stage.mkdir(parents=True,exist_ok=True)
assert Path(bpy.data.filepath).resolve()==source.resolve()
scene=bpy.context.scene
rig,= [o for o in scene.objects if o.type=="ARMATURE"]
skin,= [o for o in scene.objects if o.type=="MESH"]
assert skin.parent==rig and scene.render.fps==30 and scene.frame_end>=600
assert all(o.matrix_world==Matrix.Identity(4) for o in (rig,skin))
for name in ("Face","Knit","Tee","Chains","Lace"):
    img=bpy.data.images[name+".png"]
    data=img.packed_file.data
    assert data[:4]==b"\x89PNG"
    (stage/img.name).write_bytes(data)

# Y up, Z forward. This rotation is proper, so winding stays unchanged.
axis=Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
def convert(v):
    return v.x,v.z,-v.y

bones=list(rig.data.bones)
names=[b.name for b in bones]
parents=[names.index(b.parent.name) if b.parent else -1 for b in bones]
assert len(names)==65 and all(p<i for i,p in enumerate(parents))
heads=[Vector(convert(b.head_local)) for b in bones]
index={g.index:names.index(g.name) for g in skin.vertex_groups}
frames=600
shapes=skin.data.shape_keys.key_blocks
ripples=["Ripple.R","Ripple.L"]
scene.frame_set(1)
rig.hide_set(False)
# Store rotations about the bind pivot in hero axes. No FBX pre-rotations.
inverse=[b.matrix_local.inverted()@Matrix.Translation(b.head_local) for b in bones]
poses=bytearray()
max_shift=0
for f in range(1,frames+1):
    scene.frame_set(f)
    world=[]
    for i,name in enumerate(names):
        pose=axis@rig.pose.bones[name].matrix@inverse[i]@axis.transposed()
        p=parents[i]
        local=world[p].inverted()@pose if p!=-1 else pose
        world.append(pose)
        delta=local.translation-heads[i]+(heads[p] if p!=-1 else Vector())
        if name=="Spine":
            poses.extend(struct.pack("<3f",*delta))
            max_shift=max(max_shift,delta.length)
        else:
            assert delta.length<.0001,(name,delta)
        q=local.to_quaternion().normalized()
        poses.extend(struct.pack("<4h",*(round(v*32767) for v in (q.x,q.y,q.z,q.w))))
    poses.extend(struct.pack("<2B",*(round(shapes[k].value*255) for k in ripples)))
assert max_shift>.05
scene.frame_set(1)
for k in shapes:k.value=0
rig.data.pose_position="REST"
for m in skin.modifiers:m.show_viewport=False

# Collapse the dense subdivision cage before splitting UV and print boundaries.
# Blender propagates weights, projection masks and point-domain morph deltas.
geo=skin.data
for key in ripples+["Peace.L"]:
    attr=geo.attributes.new(key,'FLOAT_VECTOR','POINT')
    for v,dst in zip(geo.vertices,attr.data):
        dst.vector=shapes[key].data[v.index].co-v.co
mod=skin.modifiers.new('Arena density','DECIMATE')
# Keep the small finger loops intact through extreme posing.
detail=skin.vertex_groups.new(name="Fine articulation")
detail.add(list(range(77392,78644)),1.0,'REPLACE')
mod.vertex_group=detail.name
mod.invert_vertex_group=True
mod.vertex_group_factor=100.0
mod.ratio=.29
mod.use_collapse_triangulate=True
bpy.context.view_layer.update()
obj=skin.evaluated_get(bpy.context.evaluated_depsgraph_get())
g=obj.to_mesh()
g.calc_loop_triangles()
fade=g.attributes['PrintFade'].data
morph=[g.attributes[k].data for k in ripples]
uv=g.uv_layers.active.data
materials=[]
# Resource indices in Fabric.shader. Linear tints match Blender baseColor.
for m in g.materials:
    name=m.name.split()[0]
    mode={"Face":1,"Knit":2,"Walnut":3,"Tee":4,"Chains":5,"Lace":6,"Peach":7}.get(name,0)
    rgb=m.diffuse_color[:3]
    if mode==1 or mode==7:rgb=(.55,.314,.235)
    if mode==2:rgb=(.019,.021,.035)
    rough=m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value
    materials.append((mode,*rgb,rough))
assert {i[0] for i in materials}==set(range(8))
verts={}
indices=[]
buffer=bytearray()
delta=[bytearray(),bytearray()]
# A slightly lower head and a wider, shaded root fill the T-shirt collar.
neck=.017
lowest,highest=10,-10
for tri in g.loop_triangles:
    slot=tri.material_index
    mode,r,b,c,rough=materials[slot]
    for li in tri.loops:
        vi=g.loops[li].vertex_index
        u,v=uv[li].uv
        key=(vi,slot,round(u,6),round(v,6))
        if key not in verts:
            verts[key]=len(verts)
            vert=g.vertices[vi]
            p=vert.co.copy()
            normal=vert.normal
            groups=[(index[e.group],e.weight) for e in vert.groups if e.group in index and e.weight>0]
            assert len(groups) in (1,2)
            w=sum(j[1] for j in groups)
            assert abs(w-1)<.003
            if len(groups)==1:groups.append((0,0))
            tint=(r,b,c)
            if any(names[j]=='Head' or names[j].startswith('Hair.') for j,_ in groups):p.z-=neck
            elif mode==7 and abs(p.x)<.11 and p.z>1.31:
                t=min(1,max(0,(1.48-p.z)/.08))
                p.x*=1+.13*t
                p.y*=1+.09*t
                p.z-=neck*(1-t)
                tint=tuple(vv*(.63+.24*t) for vv in tint)
            lowest=min(p.z,lowest)
            highest=max(p.z,highest)
            assert normal.length>.95
            # Linear material colours avoid accidental gamma conversion.
            buffer.extend(struct.pack("<3f3f4f4fBBH",*convert(p),*convert(normal),
                u,v,mode,fade[vi].value,*tint,rough,groups[0][0],groups[1][0],
                round(65535*groups[0][1]/w)))
            for n,keydata in enumerate(morph):
                value=keydata[vi].vector
                if value.length>.00001:
                    delta[n].extend(struct.pack("<H3f",verts[key],*convert(value)))
        indices.append(verts[key])
assert abs(lowest)<.001 and 1.77<highest<1.86
assert len(verts)<65535 and len(indices)<160000
assert all(len(d)>14*100 for d in delta)
# Decimation transfers the new hand key along with the two fabric keys.
hand=g.attributes["Peace.L"].data
gesture=bytearray()
oldNormals=[v.normal.copy() for v in g.vertices]
for v in g.vertices:v.co+=hand[v.index].vector
g.update()
for key,k in verts.items():
    i=key[0]
    d=hand[i].vector
    if d.length>.000001:
        gesture.extend(struct.pack("<H6f",k,*convert(d),*convert(g.vertices[i].normal-oldNormals[i])))
assert len(gesture)//26>300
(stage/"Peace.bytes").write_bytes(struct.pack("<i",len(gesture)//26)+gesture)
obj.to_mesh_clear()
for i,name in enumerate(names):
    if name=="Head" or name.startswith("Hair."):heads[i].y-=neck
result=stage/'Skin.bytes'
with result.open('wb') as out:
    out.write(struct.pack("<4s4i",b"ZBC1",len(names),len(verts),len(indices),frames))
    for i,name in enumerate(names):
        p=parents[i]
        local=heads[i]-(heads[p] if p!=-1 else Vector())
        out.write(bytes([len(name)])+name.encode('ascii')+struct.pack("<i3f",p,*local))
    out.write(buffer)
    out.write(struct.pack("<%dH"%len(indices),*indices))
    for d in delta:
        out.write(struct.pack("<i",len(d)//14))
        out.write(d)
    out.write(poses)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
report={"triangles":len(indices)//3,"vertices":len(verts),"bones":len(bones),"floor":lowest,
        "height":highest,"frames":frames,"ripples":[len(d)//14 for d in delta],
        "input":digest(source),"script":digest(Path(__file__)),
        "assets":{p.name:digest(p) for p in sorted(stage.iterdir()) if p.suffix in ('.png','.bytes')}}
(stage/'Audit.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))

