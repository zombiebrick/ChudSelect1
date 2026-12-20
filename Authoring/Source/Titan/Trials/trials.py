"""blender -b --factory-startup --python-exit-code 1 -P trials.py [-- publish]"""
import bpy as b,bmesh,json,math,sys,random,uuid,re,shutil
from math import cos,sin,tau,pi
from mathutils import Vector as V
from pathlib import Path
d=Path(__file__).resolve().parent
dest=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
mats={}
for label,h in dict(Brass='B48649',Bronze='BA703E',Jade='25FC7C',Verdigris='49816A',Ivory='FBD796',Damask='9B1B22',Kelp='1B3934',Obsidian='161627',Votive='FF9226',Slate='463D48',Maple='D33713').items():
    m=mats[label]=b.data.materials.new(label)
    rgb=tuple((i/255)**2.2 for i in bytes.fromhex(h))+(1,)
    m.diffuse_color=rgb;m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=rgb
    bs.inputs['Metallic'].default_value=.48 if label in ('Bronze','Brass') else .04
    bs.inputs['Roughness'].default_value=.27 if label in ('Jade','Brass') else .57
    bs.inputs['Emission Color'].default_value=rgb
    bs.inputs['Emission Strength'].default_value={'Jade':1.22,'Votive':3}.get(label,0)
verts=[];faces=[];slots=[];audit={};objects=[]
def face(q,m):
    faces.append(q);slots.append(m)
def loft(rows,m,caps=True):
    start=len(verts);n=len(rows[0]);total=len(rows)
    for row in rows:verts.extend(row)
    for k in range(total-1 if caps else total):
        a=start+k*n; z=start+((k+1)%total)*n
        for i in range(n):
            j=(i+1)%n
            face((a+i,a+j,z+j,z+i),m if isinstance(m,str) else m[k])
    if caps:
        face(tuple(range(start,start+n)),m if isinstance(m,str) else m[0])
        face(tuple(range(start+(total-1)*n,start+total*n)),m if isinstance(m,str) else m[-1])
def wheel(profile,m,n=32):
    loft([[(r*cos(i*tau/n),r*sin(i*tau/n),z) for i in range(n)] for r,z in profile],m)
def pipe(points,w,m,n=7,loop=False):
    rows=[]
    for j,p in enumerate(points):
        tangent=(V(points[(j+1)%len(points) if loop else min(j+1,len(points)-1)])-V(points[j-1 if loop else max(0,j-1)])).normalized()
        a=tangent.cross(V((0,1,0)) if abs(tangent.y)<.93 else V((1,0,0))).normalized()
        c=tangent.cross(a).normalized()
        r=w if isinstance(w,(int,float)) else w[j]
        rows.append([V(p)+r*(a*cos(tau*i/n)+c*sin(tau*i/n)) for i in range(n)])
    loft(rows,m,not loop)
def ring(r,z,w,m):
    loft([[((r+w*cos(tau*j/8))*cos(tau*i/48),(r+w*cos(tau*j/8))*sin(tau*i/48),z+w*sin(tau*j/8)) for i in range(48)] for j in range(8)],m,False)
def bead(p,r,m):
    loft([[V(p)+V((r*cos(a)*cos(i*tau/10),r*cos(a)*sin(i*tau/10),r*sin(a))) for i in range(10)] for a in [-1.4,-.8,0,.8,1.4]],m)
def finish(label,height,x):
    mesh=b.data.meshes.new(label)
    mesh.from_pydata(verts,[],faces);names=list(dict.fromkeys(slots))
    for m in names:mesh.materials.append(mats[m])
    mesh.polygons.foreach_set('material_index',[names.index(v) for v in slots])
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh);bm.free();mesh.update()
    low=min(v.co.z for v in mesh.vertices);high=max(v.co.z for v in mesh.vertices)
    for v in mesh.vertices:v.co.z=(v.co.z-low)*height/(high-low)
    mesh.update()
    uv=mesh.uv_layers.new(name='Cut')
    for p in mesh.polygons:
        dominant=max(range(3),key=lambda i:abs(p.normal[i]))
        for i in p.loop_indices:
            a=mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv=(a[1 if dominant==0 else 0], a[1 if dominant==2 else 2])
    assert not mesh.validate()
    mesh.calc_loop_triangles()
    ob=b.data.objects.new(label,mesh);s.collection.objects.link(ob)
    objects.append((ob,x))
    audit[label]=dict(vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),slots=names,height=height)
    faces.clear();verts.clear();slots.clear()
# Cathedral bell, scalloped rays and luminous clapper
wheel([(.43,0),(.47,.05),(.47,.095),(.32,.12),(.26,.16),(.35,.2)],'Obsidian',12)
ring(.36,.107,.023,'Brass')
for r,w,m in [(1.04,.039,'Brass'),(.98,.012,'Votive')]:
    pipe([(r*cos(tau*i/76),.12,1.33+r*sin(tau*i/76)) for i in range(76)],w,m,7,True)
for i in range(24):
    a=tau*i/24
    pipe([(r*cos(a),.12,1.33+r*sin(a)) for r in (.94,1.06,1.29 if i%3==0 else 1.14)],[.012,.046,.004],'Votive' if i%3==0 else 'Bronze',4)
wheel([(.57,.75),(.65,.73),(.68,.79),(.66,.84),(.51,.92),(.42,1.1),(.36,1.46),(.34,1.63),(.25,1.73),(.08,1.78)],'Bronze',48)
for z,r in [(.79,.675),(.89,.571),(1.03,.459),(1.56,.357),(1.63,.34)]:
    ring(r,z,.018,'Brass' if z!=.89 else 'Votive')
for i in range(12):
    a=i*tau/12
    pipe([(r*cos(a),r*sin(a),z) for r,z in ((.43,1.1),(.402,1.29),(.37,1.48))],[.004,.036,.006],'Brass',4)
    bead((.6*cos(a),.6*sin(a),.885),.035,'Brass')
wheel([(.14,1.74),(.13,1.82),(.078,1.83),(.076,2.32),(.12,2.35),(.04,2.46)],'Brass',12)
wheel([(.043,.43),(.04,.77)],'Brass',10)
for y in (-.508,.508,0):
    h=.42 if y==0 else 1.3
    size=.015 if y==0 else .012
    loft([[(size*scale*16*sin(a)**3,y+dep,h+size*scale*(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a))) for a in [tau*i/32 for i in range(32)]] for scale,dep in ((.72,-.07),(1,0),(.72,.07))],'Votive')
finish('TrialBell',2.6,-3.1)
# Molten tear with glassy surface, trailing currents and a split chalice
wheel([(.29,0),(.33,.042),(.33,.085),(.17,.13),(.11,.21),(.21,.25),(.31,.38),(.29,.42),(.19,.39)],'Kelp',12)
for r,z in ((.32,.07),(.185,.127),(.15,.21),(.30,.41)):ring(r,z,.016,'Brass')
loft([[(x+r*cos(i*tau/28),r*sin(i*tau/28),z+.019*sin(i*tau/28*3+z*10)) for i in range(28)] for x,r,z in [(0,.07,.43),(0,.208,.49),(-.018,.30,.62),(-.015,.31,.76),(0,.27,.9),(.044,.165,1.08),(.065,.092,1.2),(.012,.059,1.36),(-.061,.029,1.47),(-.07,.004,1.58)]],'Jade')
for i in range(5):
    a=i*tau/5
    pipe([(r*cos(a+q),r*sin(a+q),z) for q,r,z in [(0,.21,.26),(.2,.335,.41),(.5,.376,.70),(.83,.32,.96),(1,.28,1.11)]],[.06,.076,.043,.022,.004],'Verdigris')
    bead((.34*cos(a+1),.34*sin(a+1),1.18+.089*sin(a*3)),.038,'Jade')
for i in range(2):
    a=pi*i
    pipe([(r*cos(a+q),r*sin(a+q),z) for q,r,z in [(0,.27,.49),(.6,.341,.66),(1,.344,.8),(1.35,.284,.96),(1.7,.193,1.08)]],[.016,.025,.012,.02,.006],'Ivory')
finish('TrialSoul',1.6,-.45)
# Cleaved basalt with offset molten strata
rng=random.Random(730)
def shard(x,y,r,h,dx,dy):
    seed=rng.uniform(-pi,pi)
    side=[rng.uniform(.75,1.15) for _ in range(6)]
    rows=[]
    for z,w in [(0,1),(.27,.89),(.32,.92),(.58,.76),(.61,.72),(.88,.41),(1,.035)]:
        row=[]
        for j,u in enumerate(side):
            a=seed+tau*j/6+z*.31
            row.append((x+z*dx+cos(a)*r*u*w,y+z*dy+sin(a)*r*u*w,h*(z+.088*sin(3*a+z*2)*min(1,z*8,(1-z)*8))))
        rows.append(row)
    loft(rows,['Slate','Votive','Obsidian','Maple','Slate','Obsidian'])
shard(0,0,.55,3,.34,-.12)
for i in range(9):
    a=tau*i/9
    shard(.53*cos(a),.53*sin(a),.35,rng.uniform(.92,2.3),.75*cos(a),.75*sin(a))
for i in range(20):
    a=tau*i/20
    shard(.92*cos(a),.92*sin(a),.23,rng.uniform(.26,.72),.43*cos(a),.43*sin(a))
finish('TrialFault',3,2.46)
for ob,x in objects:ob.location.x=x
def aim(o):o.rotation_euler=(V((0,0,1.3))-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(2.1,-14,4.3));cam=b.context.object;aim(cam);cam.data.type='ORTHO';cam.data.ortho_scale=10;s.camera=cam
for pos,power in [((-3,-4,6),610),((3,4,5),860)]:
    b.ops.object.light_add(type='AREA',location=pos);lamp=b.context.object;lamp.data.energy=power;lamp.data.size=4;aim(lamp)
s.world=b.data.worlds.new('Gloaming');s.world.color=(.065,.058,.097)
s.render.engine='CYCLES';s.cycles.samples=12;s.cycles.use_denoising=True
s.render.resolution_percentage=100;s.render.resolution_x=960;s.render.resolution_y=420
s.render.filepath=str(d/'Preview.png');b.ops.render.render(write_still=True)
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Trials.blend'))
    for ob,x in objects:
        b.ops.object.select_all(action='DESELECT');ob.select_set(True);b.context.view_layer.objects.active=ob;ob.location.x=0
        b.ops.export_scene.fbx(filepath=str(d/(ob.name+'.fbx')),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_selection=True,use_triangles=True)
        ob.location.x=x
    for name,data in audit.items():
        b.ops.wm.read_factory_settings(use_empty=True)
        f=d/(name+'.fbx');b.ops.import_scene.fbx(filepath=str(f))
        obj=next(iter(b.context.scene.objects));mesh=obj.data
        assert abs(obj.dimensions.z-data['height'])<.005 and obj.location.length<.001,(obj.dimensions[:],obj.location[:])
        assert mesh.uv_layers and data['slots']==[m.name for m in mesh.materials] and len(mesh.polygons)==data['triangles']
        data['reimport']=True
    for name in audit:
        f=d/(name+'.fbx');shutil.copy2(f,dest/f.name);f.unlink()
        meta=dest/(name+'.fbx.meta')
        if not meta.exists():
            content=(dest/'Relic.fbx.meta').read_text()
            meta.write_bytes(re.sub(r'guid: [a-f0-9]{32}','guid: '+uuid.uuid4().hex,re.sub(r'[ \t]+\n','\n',content)).encode())
    (d/'audit.json').write_bytes(json.dumps(audit,indent=2).encode())
print(audit)
