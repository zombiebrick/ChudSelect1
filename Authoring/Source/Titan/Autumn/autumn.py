"""Autumn courtyard trim. Blender -b --factory-startup -P autumn.py -- [publish].
Compare Test02-524 with Ref02. Keep middle lane clear and lamps on edges at zoom 11.
"""
import bpy as b, random, json,sys
from math import *
from mathutils import Vector
from pathlib import Path
d=Path(__file__).resolve().parent
theta=0
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
materials={}
palette=dict(Moss='819046',Ashlar='897365',Limestone='C5AB8E',Slate='463D48',Bronze='BA703E',Wax='FFF0AA',Maple='D33713',Russet='8A180C',Cider='FF731D',Straw='C1933E',Bark='462E29',Votive='FF9226')
for name,c in palette.items():
    rgb=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))
    m=b.data.materials.new(name);materials[name]=m;m.diffuse_color=(*rgb,1);m.use_nodes=True
    p=m.node_tree.nodes.get("Principled BSDF");p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Emission Color'].default_value=(*rgb,1)
    p.inputs['Emission Strength'].default_value=4 if name in ('Votive','Wax') else .12 if name in ('Cider','Maple') else 0
A='Ashlar';L='Limestone';S='Slate';B='Bronze';V='Votive'
v=[];f=[];slot=[];audit={}
def emit(q,m):
    f.append(q);slot.append(m)
def pier(x,y,z,profile,m=A,n=8,scale=1,twist=0):
    j=len(v)
    for h,r in profile:
        for i in range(n):
            t=(i+.5)*tau/n+twist
            v.append((x+r*cos(t),y+r*sin(t)*scale,z+h))
    emit(tuple(reversed(range(j,j+n))),m)
    for h,r in profile[1:]:
        for i in range(n):
            a=j+i;t=j+(i+1)%n
            emit((a,t,t+n,a+n),m)
        j+=n
    emit(tuple(range(j,j+n)),m)
def block(x,y,z,w,l,h,m=A):
    a=w*sqrt(.5)
    pier(x,y,z,[(0,a),(h,a)],m,4,l/w)
def prism(points,y,t,m=A):
    j=len(v);n=len(points)
    p=list(points)
    if sum(a[0]*q[1]-a[1]*q[0] for a,q in zip(p,p[1:]+p[:1]))<0:p.reverse()
    v.extend((x,u,z) for u in (y-t*.5,y+t*.5) for x,z in p)
    emit(tuple(range(j,j+n)),m);emit(tuple(reversed(range(j+n,j+n*2))),m)
    for i in range(n):
        a=j+i;k=j+(i+1)%n;emit((a,a+n,k+n,k),m)
def finish(label):
    if not f:return
    mesh=b.data.meshes.new(label)
    mesh.from_pydata(v,[],f)
    ids=list(dict.fromkeys(slot))
    for mid in ids:mesh.materials.append(materials[mid])
    mesh.polygons.foreach_set('material_index',[ids.index(x) for x in slot])
    assert not mesh.validate()
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    
    bm.to_mesh(mesh);bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name='Mortar')
    for face in mesh.polygons:
        a=max(range(3),key=lambda k:abs(face.normal[k]))
        for i in face.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co;uv.data[i].uv=(p[1 if a==0 else 0]/3,p[1 if a==2 else 2]/3)
    obj=b.data.objects.new(label,mesh);s.collection.objects.link(obj)
    mid=sum((Vector(q) for q in obj.bound_box),Vector())/8
    for vert in mesh.vertices:vert.co-=mid
    obj.location=mid
    obj.rotation_euler.z=theta
    audit[label]=[len(mesh.vertices),len(mesh.loop_triangles),ids]
    v.clear();f.clear();slot.clear()

random.seed(879)
R=random.uniform;pick=random.choice
def post(x,y):
    for i,(a,q,n,m) in enumerate([(0,1.0,.22,A),(.22,.86,.55,A),(.77,1,.12,L),(.89,.88,.14,A)]):
        pier(x,y,a,[(0,q*.67),(.04,q*.71),(n-.03,q*.71),(n,q*.65)],m,4,1,.034)
    pier(x,y,1.03,[(0,.4),(.075,.39),(.12,.23),(.23,.29)],S,6)
    pier(x,y,1.23,[(0,.31),(.06,.31),(.1,.26)],B,6)
    pier(x,y,1.33,[(0,.23),(.42,.265)],V,6)
    pier(x,y,1.45,[(0,.243),(.22,.26)],'Wax',6)
    for n in range(6):
        a=(n+.5)*pi/3
        pier(x+.26*cos(a),y+.26*sin(a),1.28,[(0,.035),(.53,.037)],S,5)
    pier(x,y,1.75,[(0,.32),(.06,.35),(.1,.39),(.28,.08),(.36,.065)],S,6)
    pier(x,y,1.82,[(0,.385),(.04,.395)],B,6)
    pier(x,y,2.06,[(0,.066),(.09,.106),(.24,0.01)],B,6)
    for i in range(7):
        for k in range(random.randint(1,3)):
            block(x+copysign(1,x)*(.94+i*.93),y+R(-.12,.12),k*.28,.9,.64,.275,pick([A,A,L]))
def twig(p,q,r,end,n=6):
    axis=(q-p).normalized()
    a=axis.orthogonal().normalized()
    c=axis.cross(a)
    j=len(v)
    for pt,size in ((p,r),(q,end)):
        for i in range(n):
            t=tau*i/n
            v.append(pt+size*(a*cos(t)+c*sin(t)))
    for i in range(n):
        k=j+(i+1)%n
        emit((j+i,k,k+n,j+i+n),'Bark')
def maple(p,r,t,angle,mat):
    # Deliberate pointed lobe tips and small side barbs.
    a=Vector((cos(t),sin(t),0))*r
    c=Vector((-sin(t)*cos(angle),cos(t)*cos(angle),sin(angle)))*r
    j=len(v);v.append(p+Vector((0,0,r*.21)))
    for x,y in [(0,-.45),(-.81,-.28),(-.43,.06),(-.85,.6),(-.28,.42),(0,1.35),(.28,.42),(.85,.6),(.43,.06),(.81,-.28)]:
        v.append(p+a*x+c*y)
    for i in range(10):
        face=(j,j+1+i,j+1+(i+1)%10)
        emit(face,mat)
        if i==9:
            v.extend([q+Vector((0,0,-.001)) for q in v[j:j+11]])
            for k in range(10):emit((j+11,j+12+(k+1)%10,j+12+k),mat)
def canopy(side,x,y,z,scale):
    base=Vector((x,y,-.17))
    shoulder=Vector((x+side*.75,y,z*.56))
    twig(base,shoulder,.39*scale,.26*scale,9)
    for n in range(5):
        a=tau*n/5
        p=shoulder+Vector((1.7*cos(a),1.1*sin(a),z*.38))*scale
        twig(shoulder,p,.2*scale,.105*scale)
        for j in range(5):
            b=a+R(-1.55,1.55)
            q=p+Vector((cos(b)*1.8,sin(b)*1.4,R(.13,1.83)))*scale
            twig(p,q,.108*scale,.028*scale,5)
            for k in range(22):
                at=q+Vector((R(-.82,.82),R(-.72,.72),R(-.7,.42)))*scale
                maple(at,R(.11,.31)*scale,R(0,tau),R(-1.6,1.6),pick(['Maple','Russet','Maple','Cider']))
def clump(x,y,r):
    for i in range(10):
        a=R(0,tau);x1=x+R(-.23,.23);y1=y+R(-.24,.24)
        h=R(.12,.64)*r;w=R(.012,.043)
        j=len(v)
        v.extend([(x1-w,y1,-.025),(x1+w,y1,-.025),(x1+h*.62*cos(a),y1+h*.62*sin(a),h)])
        m=pick(['Moss','Straw','Straw'])
        emit((j,j+1,j+2),m);v.extend([(u,w+.001,h) for u,w,h in v[j:j+3]]);emit((j+5,j+4,j+3),m)
for side in [-1,1]:
    for x,y in [(5.5,17.6),(7.6,10+side),(8,4),(8,-5),(6,-14)]:
        post(side*x,y)
    finish('Lanterns'+str(side))
    canopy(side,side*8.3,18,5.8,1.2)
    canopy(side,side*17.6,10,5.3,1.45)
    finish('Maple'+str(side))
    for n in range(210):
        x=side*R(1.7,8);y=R(6,22)
        clump(x,y,min(1,abs(x)*.28))
        if n%3==0:
            pier(x,y,-.08,[(0,R(.15,.41)),(R(.09,.27),R(.1,.23)),(R(.19,.41),.061)],pick([S,A,A]),5,.81,R(0,5))
    finish('Verge'+str(side))
    for n in range(510):
        x=side*R(.18,7.5);y=R(4,23)
        maple(Vector((x,y,R(.019,.061))),R(.025,.15),R(0,tau),R(-.13,.13),pick(['Russet','Maple','Cider','Straw']))
    finish('Litter'+str(side))
total=sum(q[1] for q in audit.values())
print(total)
assert total<108000
(d/'audit.json').write_text(json.dumps(audit,indent=2))
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='SUN',location=(45,-35,26))
sun=b.context.object;sun.data.energy=5;sun.data.color=(1,.76,.55)
aim(sun,(0,0,0))
s.world=b.data.worlds.new('Evening');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.57,.47,.46,1)
b.ops.object.camera_add(location=(-1.38,25,1.85))
cam=s.camera=b.context.object;cam.data.lens=19.5
aim(cam,(.5,14,3.5))
s.render.engine='CYCLES';s.cycles.samples=2;s.cycles.use_denoising=True;s.cycles.max_bounces=1
s.render.resolution_percentage=100;s.render.resolution_x=960;s.render.resolution_y=540
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Autumn.blend'))
    target=d.parents[3]/'Assets/ChudSelect/Resources/Titan/Autumn.fbx'
    b.ops.export_scene.fbx(filepath=str(target),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(target))
    assert sum(len(o.data.loop_triangles) for o in b.context.scene.objects if o.type=='MESH')==total
else:
    s.render.filepath=str(d/('View'+sys.argv[-1]+'.png'));b.ops.render.render(write_still=True)

