"""Build the inset ceremonial lock. Preview before passing --publish."""
import bpy as b, math, json, sys
from pathlib import Path
from math import sin,cos,pi
from mathutils import Vector,Matrix
here=Path(__file__).resolve().parent
out=here.parents[2]/"Build"/"Reliquary"
out.mkdir(exist_ok=True,parents=True)
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
scene.render.fps=60
palette={"Obsidian":(.041,.062,.08),"Brass":(.82,.405,.11),"Jade":(.04,.85,.54),"Bronze":(.22,.096,.037)}
mats={}
for name,rgb in palette.items():
    m=b.data.materials.new(name)
    m.diffuse_color=(*rgb,1)
    m.use_nodes=True
    node=m.node_tree.nodes['Principled BSDF']
    node.inputs['Base Color'].default_value=(*rgb,1)
    node.inputs['Metallic'].default_value=.68
    if name=='Jade':
        node.inputs['Emission Color'].default_value=(*rgb,1)
        node.inputs['Emission Strength'].default_value=3
    mats[name]=m
def finish(name):
    ob=b.context.object
    ob.data.materials.append(mats[name])
    return ob
for radius,z,depth,mat in [(1.41,.02,.23,'Obsidian'),(1.28,.134,.053,'Bronze'),(1.18,.164,.056,'Obsidian'),(.49,.204,.042,'Brass'),(.45,.23,.04,'Obsidian')]:
    b.ops.mesh.primitive_cylinder_add(vertices=96,radius=radius,depth=depth,location=(0,0,z))
    ob=finish(mat)
    bevel=ob.modifiers.new('Edge','BEVEL')
    bevel.width=.015
    bevel.segments=2
    b.ops.object.modifier_apply(modifier=bevel.name)
for r,z,w,mat in [(1.34,.135,.022,'Brass'),(1.22,.16,.016,'Jade'),(1.12,.193,.012,'Brass'),(.94,.19,.013,'Brass'),(.58,.195,.02,'Jade'),(.415,.247,.017,'Bronze'),(.31,.249,.012,'Jade')]:
    b.ops.mesh.primitive_torus_add(major_segments=96,minor_segments=8,major_radius=r,minor_radius=w,location=(0,0,z))
    finish(mat)
for i in range(48):
    a=2*pi*i/48
    b.ops.mesh.primitive_cube_add(size=1,location=(1.035*cos(a),1.035*sin(a),.2),rotation=(0,0,a+.28))
    obj=finish('Brass' if i%4 else 'Jade')
    obj.dimensions=(.146 if i%4==0 else .086,.027,.022)
b.ops.object.select_all(action='SELECT')
b.ops.object.join()
obj=b.context.object
obj.name='Votive lock'
b.ops.object.origin_set(type='ORIGIN_CURSOR')
b.ops.object.transform_apply(location=True,rotation=True,scale=True)
# A carved claw curls over the bezel. Three angular samples keep the hinge rigid.
mesh=obj.data
import bmesh
bm=bmesh.new()
bm.from_mesh(mesh)
hinges=[]
for i in range(8):
    a=(i+.5)*pi/4
    d=Vector((cos(a),sin(a),0)); axis=Vector((-sin(a),cos(a),0))
    pivot=.51*d+Vector((0,0,.244))
    last=None
    for k in range(13):
        t=k/12
        mid=pivot+d*(.115*sin(pi*t)-.17*t*t)+Vector((0,0,.59*t))
        ring=[]
        for j in range(8):
            angle=j*pi/4
            v=bm.verts.new(mid+axis*(.147*cos(angle)*(1-.98*t*t))+d*(.061*sin(angle)*(1-.95*t)))
            ring.append(v)
            hinges.append((v,pivot,axis))
        if last:
            for j in range(8):
                f=bm.faces.new((last[j-1],last[j],ring[j],ring[j-1]))
                f.material_index=obj.material_slots.find('Jade' if j==1 and 2<k<11 else 'Brass' if j in (2,7) or k in (2,11,12) else 'Bronze')
        else: bm.faces.new(ring[::-1])
        last=ring
    bm.faces.new(last)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
bm.verts.index_update()
ids=[(v.index,p,a) for v,p,a in hinges]
bm.to_mesh(mesh);bm.free()
b.ops.object.editmode_toggle()
b.ops.mesh.select_all(action='SELECT')
b.ops.uv.smart_project(island_margin=.004)
b.ops.object.editmode_toggle()
obj.shape_key_add(name='Basis')
for i in range(1,4):
    key=obj.shape_key_add(name='Unseal'+str(i))
    for idx,p,axis in ids:
        key.data[idx].co=p+Matrix.Rotation(math.radians(29*i),3,axis)@(mesh.vertices[idx].co-p)
    for frame in range(4):
        key.value=float(i==frame)
        key.keyframe_insert('value',frame=1+frame*18)
scene.frame_start=1;scene.frame_end=55;scene.frame_set(1)
mesh.calc_loop_triangles()
audit={'slots':[m.name for m in mesh.materials],'tris':len(mesh.loop_triangles),'keys':list(mesh.shape_keys.key_blocks.keys()),'uv':len(mesh.uv_layers)}
assert set(audit['slots'])==set(palette) and audit['tris']<30000 and audit['uv'] and not mesh.validate() and len(ids)==832
(out/'audit.json').write_text(json.dumps(audit))
if '--publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(here/'Reliquary.blend'))
    b.ops.export_scene.fbx(filepath=str(here.parents[3]/'Assets/ChudSelect/Resources/Titan/Reliquary.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True,use_mesh_modifiers=False)
b.ops.object.camera_add(location=(1,-4,2.1))
cam=b.context.object
cam.rotation_euler=(Vector((0,0,.32))-cam.location).to_track_quat('-Z','Y').to_euler()
scene.camera=cam
b.ops.object.light_add(type='AREA',location=(1,-1,3))
b.context.object.data.energy=420
scene.render.engine='CYCLES';scene.cycles.samples=4
scene.render.resolution_x=540;scene.render.resolution_y=360
scene.render.resolution_percentage=100
for frame in (1,55):
    scene.frame_set(frame)
    scene.render.filepath=str(out/f'{frame}.png')
    b.ops.render.render(write_still=True)
