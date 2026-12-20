"""Blender 5.3.1 -b --factory-startup -P Authoring/AramProps/chuddle2.py
Rebuilds the welded Chuddle from the original blockout, saves rig & proof.
Use -- --existing to audit and render edits without regenerating the model."""
import ast,bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi
here=Path(__file__).resolve().parent
base=here.parent/'Source/AramProps'
target=base/'Chuddle2.blend'
ctx=bpy.context
bpy.context.preferences.filepaths.save_version=0
Z=V((0,0,1))
joints={'Root':((0,0,0),(0,0,.45))}
for s,name in [(1,'L'),(-1,'R')]:
    for j in range(3):
        y=-.26+.35*j
        joints['Leg'+name+str(j)]=((s*.34,y,.472),(s*.826,y+.21*(j-1),.214))
    joints['Claw'+name]=((s*.289,-.363,.461),(s*.588,-.794,.295))
    joints['Antenna'+name]=((s*.381,-.628,.991),(s*.91,-.321,1.388))
def pointBone(ob):
    if 'Antenna' in ob.name:return 'Antenna'+('R' if '-' in ob.name else 'L')
    if 'Claw' in ob.name:return 'Claw'+('R' if ob.name.startswith('12') else 'L')
    if 'Leg' in ob.name:
        s,j=ast.literal_eval(ob.name.split('Leg ')[1])
        return 'Leg'+('R' if s<0 else 'L')+str(j)
    return 'Root'
def islands(bm):
    groups=[]
    for v in bm.verts:v.tag=False
    for v in bm.verts:
        if v.tag:continue
        v.tag=True
        group=[v]
        for u in group:
            for e in u.link_edges:
                other=e.other_vert(u)
                if not other.tag:
                    other.tag=True
                    group.append(other)
        groups.append(group)
    return sorted(groups,key=len,reverse=True)
def closeGaps(obj):
    # Reinforce spectacle bridge, connect eyebrows, and attach inscribed lips.
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    def bead(pos,r,depth):
        geom=bmesh.ops.create_icosphere(bm,subdivisions=2,radius=r)
        for v in geom['verts']:
            v.co.y*=depth
            v.co+=V(pos)
    for s in (-1,1):
        bead((s*.159,-.845,1.02),.048,1.72)
        bead((s*.107,-.89,.621),.034,1.77)
        bead((s*.063,-.896,.961),.038,1.45)
    bm.to_mesh(obj.data)
    bm.free()
def assemble():
    bpy.ops.wm.open_mainfile(filepath=str(base/'Chuddle.blend'))
    bpy.ops.object.select_all(action='SELECT')
    vs=[];fs=[];info=[]
    for obj in ctx.scene.objects:
        data=obj.data
        data.calc_loop_triangles()
        bone=pointBone(obj)
        offset=len(vs)
        vs.extend(v.co.copy() for v in data.vertices)
        for tr in data.loop_triangles:
            fs.append([offset+i for i in tr.vertices])
            key=data.materials[tr.material_index].name
            info.append((bone,V([x/255 for x in bytes.fromhex(key)])))
    tree=BVHTree.FromPolygons(vs,fs,all_triangles=True)
    ctx.view_layer.objects.active=bpy.data.objects['00 Face']
    bpy.ops.object.join()
    ob=ctx.object
    ob.name='Chuddle'
    mesh=ob.data
    mesh.name='Chuddle'
    mesh.materials.clear()
    closeGaps(ob)
    mesh.remesh_voxel_size=.0088
    mesh.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    print('voxel faces',len(mesh.polygons),flush=True)
    soften=ob.modifiers.new('Soften','SMOOTH')
    soften.factor=.51
    soften.iterations=3
    bpy.ops.object.modifier_apply(modifier=soften.name)
    dec=ob.modifiers.new('Reduce','DECIMATE')
    dec.ratio=24240/(2*len(mesh.polygons))
    dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    groups=islands(bm)
    print('components',[(len(g),list(g[0].co)) for g in groups[:16]],flush=True)
    if len(groups)>1:
        bmesh.ops.delete(bm,geom=[v for g in groups[1:] for v in g],context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    offset=min(v.co.z for v in mesh.vertices)
    for v in mesh.vertices:v.co.z-=offset
    ob['GroundShift']=offset
    mesh.update()
    return ob,tree,info
def rig(ob,tree,info):
    mesh=ob.data
    arm=bpy.data.armatures.new('Chuddle skeleton')
    rig=bpy.data.objects.new('ChuddleRig',arm)
    ctx.collection.objects.link(rig)
    ctx.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(a,b) in joints.items():
        e=arm.edit_bones.new(name)
        e.head=a;e.tail=b
        if name!='Root':e.parent=arm.edit_bones['Root']
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.parent=rig
    mod=ob.modifiers.new('Bend','ARMATURE')
    mod.object=rig
    groups={name:ob.vertex_groups.new(name=name) for name in joints}
    attr=mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='POINT')
    for poly in mesh.polygons:poly.use_smooth=True
    weights=[];neighbors=[[] for v in mesh.vertices]
    for e in mesh.edges:
        a,b=e.vertices
        neighbors[a].append(b)
        neighbors[b].append(a)
    for v in mesh.vertices:
        p=v.co+Z*ob['GroundShift']
        x,y,z=p
        _,_,k,_=tree.find_nearest(p)
        bone,c=info[k]
        a,b=joints[bone]
        w=max(0,min(1,((p-V(a)).length-.097)/.258)) if bone!='Root' else 0
        weights.append((bone,w))
        color=c.copy()
        glow=c.y>.925 and c.x>.734 and c.z<.685
        if -.91<y<-.853 and .861<z<.96 and .072<abs(x)<.254:
            r=math.hypot(abs(x)-.155,z-.916)
            if r<.083:color=V((.807,.909,.73))
            if r<.044:
                color=V((.08,.104,.09))
                if math.hypot(abs(x)-.144,z-.929)<.014:
                    color=V((1,1,.73))
                    glow=True
        if z>.475 and z<.704 and y<-.836:
            d=abs(x)
            if d<.243 and abs(z-(.629+.01*sin(d*17)-.063*(d/.243)**4))<.011:color=V((.05,.067,.076))
        if y<-.74 and z>.98 and z<1.12 and .047<abs(x)<.33 and abs(z-(.956+.409*abs(x)))<.031:
            color=V((.066,.081,.087))
        # Patina follows the shell ridges and darkens inward creases.
        recess=sum((mesh.vertices[i].co-v.co).normalized().dot(v.normal) for i in neighbors[v.index])/len(neighbors[v.index])
        tone=1-.67*min(.45,max(0,recess))+.042*sin(39*x+17*y)*cos(21*y-19*z)
        if bone=='Root' and y>-.52 and z>.433:
            tone+=.067*sin(23*y+2.8*abs(x))+.057*(z-.68)
        attr.data[v.index].color_srgb=(*[min(1,a*tone) for a in color],0 if glow else 1)
    for _ in range(3):
        sm=[]
        for i,(bone,w) in enumerate(weights):
            totals={}
            for k in neighbors[i]:
                name,val=weights[k]
                totals[name]=totals.get(name,0)+val
            name=max(totals,key=totals.get) if w==0 else bone
            sm.append((name,.5*(w+totals.get(name,0)/len(neighbors[i]))))
        weights=sm
    for i,(name,w) in enumerate(weights):
        w=0 if w<.005 else 1 if w>.995 else w
        if w:groups[name].add([i],w,'REPLACE')
        if w<1:groups['Root'].add([i],1-w,'REPLACE')
    mat=bpy.data.materials.new('Chuddle | Verdigris')
    mat.use_nodes=True
    tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.48
    paint=tree.nodes.new('ShaderNodeVertexColor')
    paint.layer_name='Color'
    tree.links.new(paint.outputs[0],bs.inputs['Base Color'])
    rim=tree.nodes.new('ShaderNodeMath')
    rim.operation='SUBTRACT';rim.inputs[0].default_value=1
    tree.links.new(paint.outputs['Alpha'],rim.inputs[1])
    tree.links.new(rim.outputs[0],bs.inputs['Emission Strength'])
    tree.links.new(paint.outputs[0],bs.inputs['Emission Color'])
    mesh.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT')
    ctx.view_layer.objects.active=ob
    ob.select_set(True)
if '--existing' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(target))
    ob=bpy.data.objects['Chuddle']
else:
    ob,tree,info=assemble()
    rig(ob,tree,info)
mesh=ob.data
bm=bmesh.new()
bm.from_mesh(mesh)
audit=dict(points=len(mesh.vertices),triangles=len(mesh.loop_triangles),components=len(islands(bm)),nonmanifold=sum(not e.is_manifold for e in bm.edges),inconsistent=sum(not e.is_contiguous for e in bm.edges),volume=bm.calc_volume(signed=True),dimensions=list(ob.dimensions),maxWeights=max(len(v.groups) for v in mesh.vertices),worstError=max(abs(1-sum(g.weight for g in v.groups)) for v in mesh.vertices),boneUse={g.name:sum(w.group==g.index and w.weight>.5 for v in mesh.vertices for w in v.groups) for g in ob.vertex_groups})
audit.update(glowing=sum(v.color_srgb[3]<.5 for v in mesh.color_attributes['Color'].data),nonmanifoldVertices=sum(not v.is_manifold for v in bm.verts),degenerate=sum(f.calc_area()<1e-10 for f in bm.faces),floor=min(v.co.z for v in mesh.vertices))
print(audit)
bm.free()
(here/'chuddle2.json').write_text(json.dumps(audit,indent=2))
assert audit['components']==1 and audit['nonmanifold']==audit['inconsistent']==0 and audit['volume']>0 and audit['worstError']<1e-5 and audit['maxWeights']<=4
assert 14000<audit['triangles']<28000 and min(audit['boneUse'].values())>0
if '--existing' not in sys.argv:bpy.ops.wm.save_as_mainfile(filepath=str(target))
sc=ctx.scene
sc.world=bpy.data.worlds.new('Fog')
sc.world.color=(.124,.194,.27)
bpy.ops.object.light_add(type='SUN',rotation=(.65,-.42,-.33))
bpy.context.object.data.energy=3.2
bpy.ops.object.camera_add(location=(-3,-5.4,2.54))
cam=sc.camera=bpy.context.object
cam.rotation_euler=(Z*.78-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=2.83
sc.render.engine='CYCLES';sc.cycles.samples=5;sc.cycles.max_bounces=2
sc.render.resolution_x=835;sc.render.resolution_y=649
sc.render.filepath=str(here/'chuddle2.png')
bpy.ops.render.render(write_still=True)
