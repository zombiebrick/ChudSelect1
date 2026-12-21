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
v=[];f=[];slot=[];audit={};leafData={}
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
def finish(label,origin=None):
    if not f:return
    if label.startswith(("Verge","Litter")):assert not any(abs(x)<5.6 and y>19 for x,y,z in v)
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
    flutter=mesh.uv_layers.new(name="Flutter",do_init=False) if leafData else None
    for face in mesh.polygons:
        if ids[face.material_index]=='Bark' and len(face.vertices)==4:
            face.use_smooth=True
        if face.vertices[0] in leafData:
            for i in face.loop_indices:
                coord,params=leafData[mesh.loops[i].vertex_index]
                uv.data[i].uv=coord
                flutter.data[i].uv=params
            continue
        a=max(range(3),key=lambda k:abs(face.normal[k]))
        if ids[face.material_index]==V and a!=2:
            heights=[mesh.vertices[k].co.z for k in face.vertices]
            low,high=min(heights),max(heights)
            assert high>low
            for i in face.loop_indices:
                p=mesh.vertices[mesh.loops[i].vertex_index].co
                uv.data[i].uv=(p[1 if a==0 else 0]/3,(p.z-low)/(high-low))
            continue
        for i in face.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co;uv.data[i].uv=(p[1 if a==0 else 0]/3,p[1 if a==2 else 2]/3)
    obj=b.data.objects.new(label,mesh);s.collection.objects.link(obj)
    mid=origin if origin is not None else sum((Vector(q) for q in obj.bound_box),Vector())/8
    for vert in mesh.vertices:vert.co-=mid
    obj.location=mid
    obj.rotation_euler.z=theta
    audit[label]=[len(mesh.vertices),len(mesh.loop_triangles),ids]
    v.clear();f.clear();slot.clear();leafData.clear()

random.seed(879)
R=random.uniform;pick=random.choice
def post(x,y,scale):
    start=len(v)
    for i,(a,q,n,m) in enumerate([(0,1.0,.22,A),(.22,.86,.55,A),(.77,1,.12,L),(.89,.88,.14,A)]):
        pier(x,y,a,[(0,q*.67),(.04,q*.71),(n-.03,q*.71),(n,q*.65)],m,4,1,.034)
    pier(x,y,1.03,[(0,.4),(.075,.39),(.12,.23),(.23,.29)],S,6)
    pier(x,y,1.23,[(0,.31),(.06,.31),(.1,.26)],B,6)
    pier(x,y,1.33,[(0,.23),(.42,.265)],V,6)
    for n in range(6):
        a=(n+.5)*pi/3
        pier(x+.26*cos(a),y+.26*sin(a),1.28,[(0,.035),(.53,.037)],S,5)
    pier(x,y,1.75,[(0,.32),(.06,.35),(.1,.39),(.28,.08),(.36,.065)],S,6)
    pier(x,y,1.82,[(0,.385),(.04,.395)],B,6)
    pier(x,y,2.06,[(0,.066),(.09,.106),(.24,0.01)],B,6)
    for i in range(start,len(v)):
        u,w,h=v[i]
        v[i]=(x+(u-x)*scale,y+(w-y)*scale,h*scale)
    for i in range(7):
        for k in range(random.randint(1,3)):
            block(x+copysign(1,x)*(.94+i*.93),y+R(-.12,.12),k*.28,.9,.64,.275,pick([A,A,L]))
def twig(p,q,r,end,n=6,bend=None):
    axis=(q-p).normalized()
    p=p-axis*(r*.47)
    q=q+axis*(end*.47)
    a=axis.orthogonal().normalized()
    c=axis.cross(a)
    j=len(v)
    # Bow the load-bearing limbs and flare their collars without changing
    # the canopy sockets or consuming the seeded layout's random stream.
    steps=10 if bend is not None else 3 if r>.10 else 1
    if steps>1:n+=4
    for ring in range(steps+1):
        u=ring/steps
        pt=p.lerp(q,u)+sin(pi*u)*r*(a*.44+c*.27)
        if bend is not None:
            pt=p.lerp(bend,u).lerp(bend.lerp(q,u),u)
        size=(r+(end-r)*u)*(1+.42*(1-u)**5 if bend is not None else 1)
        for i in range(n):
            t=tau*i/n
            v.append(pt+size*(1+.084*cos(5*t+u))*(a*cos(t)+c*sin(t)))
    if r>.06:
        emit(tuple(reversed(range(j,j+n))),"Bark")
        emit(tuple(range(j+n*steps,j+n*(steps+1))),"Bark")
    for ring in range(steps):
        for i in range(n):
            k=j+(i+1)%n
            emit((j+i,k,k+n,j+i+n),'Bark')
        j+=n
def blade(p,a,c,mat,kind):
    # UV0 continuous from petiole to tip. UV1 shares a wind phase per leaf
    # and tells the material whether to ripple in wind or kick up underfoot.
    seed=sin(p.x*15+p.y*48+p.z*27)*43758.5453%1
    normal=a.cross(c).normalized()
    j=len(v)
    for row in range(3):
        y=row*.5
        for col in range(3):
            x=col-1
            # Raised midrib with a bowed tip and asymmetric curled margins.
            curl=(.12*(1-abs(x))+.08*x*(seed-.5)-.13*(row-1)**2)
            if kind==2:curl=.018+.064*(1-abs(x))+.038*y
            k=len(v)
            v.append(p+a*x+c*y+normal*(curl*a.length))
            leafData[k]=((col*.5,y),(seed,kind))
            if col and row:
                emit((k-4,k-3,k),mat)
                emit((k-4,k,k-1),mat)

def maple(p,r,t,angle,mat):
    a=Vector((cos(t),sin(t),0))*r
    c=Vector((-sin(t)*cos(angle),cos(t)*cos(angle),sin(angle)))*r
    blade(p-c*.45,a,c*2,mat,2)

def spray(p,t,pitch,r,mat):
    a=Vector((-sin(t),cos(t),0))*r
    c=Vector((cos(t)*cos(pitch),sin(t)*cos(pitch),sin(pitch)))*r
    blade(p,a*1.06,c*2.04,mat,1)

def cluster(q,r):
    # Staggered twig fans with copper tips and dark undersides.
    phase=R(0,tau)
    for i in range(7):
        t=phase+i*2.4
        height=.53-i*.16+R(-.12,.12)
        span=R(.46,.87)*(1-abs(height)*.55)
        end=q+Vector((span*cos(t),span*sin(t),height))*r
        twig(q,end,.036*r,.009*r,3)
        tint=R(-.25,.25)
        for k in range(8):
            a=t+R(-1.7,1.7)
            h=R(-.22,.22)
            pos=q.lerp(end,R(.46,1.13))+Vector((R(-.17,.17),R(-.17,.17),h))*r
            light=height+h+tint+R(-.55,.55)
            mat='Cider' if light>.56 else 'Russet' if light<-.14 else 'Maple'
            # Consume the same random sequence so paths and tree positions stay fixed.
            pitch=R(-1.13,.69)
            size=R(.155,.318)*r
            spray(pos,a,pitch,size,mat)

hooks=[]
def canopy(side,x,y,z,scale):
    # Arch away from the nave. Leave sight lines under the crown and
    # draw the eye upward through a pair of uneven, wind-sheared tiers.
    z*=1.67 if y!=18 else 1.51
    scale*=1.10 if y!=18 else 1.01
    tips=[]
    base=Vector((x,y,-.17))
    shoulder=Vector((x+side*.93,y,z*.53))
    bend=base.lerp(shoulder,.58)+Vector((-.24*side,.28,0))
    twig(base,shoulder,.39*scale,.24*scale,9,bend)
    for n in range(5):
        a=tau*n/5+R(-.23,.23)
        p=shoulder+Vector((1.51*cos(a)+.23*side,1.23*sin(a),z*R(.22,.35)+.42*side*cos(a)))*scale
        tips.append(p)
        elbow=shoulder.lerp(p,.53)+Vector((R(-.22,.22),R(-.23,.23),-.16))
        twig(shoulder,elbow,.18*scale,.126*scale)
        twig(elbow,p,.134*scale,.076*scale)
        for j in range(5):
            b=a+(j-2)*.88+R(-.22,.22)
            span=R(1.25,1.96)
            q=p+Vector((cos(b)*span+.42*side,sin(b)*span,R(.43,1.27)+.52*(j%2)+.45*side*cos(b)))*scale
            fork=p.lerp(q,.55)+Vector((R(-.24,.24),R(-.24,.24),.13))
            twig(p,fork,.079*scale,.042*scale,5)
            twig(fork,q,.046*scale,.018*scale,4)
            cluster(q,1.14*scale)
    hooks.append(min(tips,key=lambda p:side*p.x+.45*p.y))

def pendant(label,hook):
    # Blackened ribs, a rolled copper eave, gold finials and a glass heart.
    x,y,z=hook
    pier(x,y,z,[(-1.54,.018),(0,.018)],S,6)
    pier(x,y,z,[(-1.89,.31),(-1.85,.32),(-1.79,.21),(-1.59,.075),(-1.53,.086),(-1.47,.04)],B,8)
    pier(x,y,z,[(-2.44,.195),(-1.89,.26)],V,8)
    pier(x,y,z,[(-2.71,.014),(-2.59,.066),(-2.56,.04),(-2.47,.25),(-2.42,.25)],B,8)
    for k in range(8):
        t=tau*(k+.5)/8
        a=len(v)
        pier(x,y,z,[(-2.44,.022),(-1.88,.023)],S,5)
        for j in range(a,len(v)):
            u,w,h=v[j];r=.193 if h<z-2 else .258
            v[j]=(u+r*cos(t),w+r*sin(t),h)
    finish('Pendant'+label,hook)
    heart=hook-Vector((0,0,2.1))
    x,y,z=heart
    pier(x,y,z,[(-.082,.004),(-.015,.033),(.043,.023),(.058,.004)],'Wax',6)
    for sign in (-1,1):
        for height,span in ((.135,.151),(-.085,.1)):
            shape=[(x,z),(x+span*.54*sign,z+height*.98),(x+span*sign,z+height),(x+span*.85*sign,z+height*.31)]
            prism(shape,y,.008,'Wax')
    finish('Fae'+label,heart)
def clump(x,y,r):
    for i in range(10):
        a=R(0,tau);x1=x+R(-.23,.23);y1=y+R(-.24,.24)
        h=R(.09,.44)*r;w=R(.012,.043)
        j=len(v)
        v.extend([(x1-w,y1,-.025),(x1+w,y1,-.025),(x1+h*.62*cos(a),y1+h*.62*sin(a),h)])
        m=pick(['Moss','Straw','Straw'])
        emit((j,j+1,j+2),m);v.extend([(u,w+.001,h) for u,w,h in v[j:j+3]]);emit((j+5,j+4,j+3),m)
for side in [-1,1]:
    label='West' if side<0 else 'East'
    for i,(x,y,size) in enumerate([(6.3,17.6,1.08),(8.8,5+side*2,.79),(6,-12+side, .93)]):
        post(side*x,y,size)
        finish('Lantern'+label+str(i))
    # Preserve the deterministic canopy and ground scatter after removing
    # two stretches of wall from the avenue.
    for _ in range(14):
        for k in range(random.randint(1,3)):
            R(-.12,.12);pick([A,A,L])
    canopy(side,side*8.3,18,5.8,1.2)
    finish('Maple'+label+'0')
    canopy(side,side*17.6,10,5.3,1.45)
    finish('Maple'+label+'1')
    state=random.getstate()
    canopy(side,side*11.5,2,4.9,1.24)
    finish('Maple'+label+'2')
    canopy(side,side*14,-9,5.6,1.35)
    random.setstate(state)
    finish('Maple'+label+'3')
    for n in range(120):
        x=side*R(4.95,9);y=R(6,22)
        if abs(y-5-.5*abs(x))<2.35:continue
        if abs(x)<6.05 and y>18.55:continue
        clump(x,y,min(1,abs(x)*.28))
        if n%3==0:
            pier(x,y,-.08,[(0,R(.15,.41)),(R(.09,.27),R(.1,.23)),(R(.19,.41),.061)],pick([S,A,A]),5,.81,R(0,5))
    finish('Verge'+str(side))
    for n in range(230):
        y=R(4,23)
        # Thin windrows on the shoulders with occasional loose leaves.
        x=side*(R(.28,7.5) if n%7==0 else R(3.93,6.81)+.58*sin(y*.8))
        if abs(y-5-.5*abs(x))<2.0 and n%5:continue
        if abs(x)<5.85 and y>18.75:continue
        leaf=(Vector((x,y,R(.019,.061))),R(.025,.15),R(0,tau),R(-.13,.13),pick(['Russet','Maple','Cider','Straw']))
        if abs(x)>3.8 and n%3:maple(*leaf)
    finish('Litter'+str(side))
for key,hook in zip([k[5:] for k in audit if k.startswith('Maple')],hooks,strict=True):
    assert hook.z>4
    pendant(key,hook)
total=sum(q[1] for q in audit.values())
print(total)
assert total<170402 and len(audit)==34
(d/'audit.json').write_text(json.dumps(audit,indent=2),newline='\n')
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
# Reuse the in-game art for authoring previews. Keep texture assignment
# outside the FBX export since Unity supplies a separate animated shader.
if 'publish' not in sys.argv:
    image=b.data.images.load(str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/October.png'))
    for name in ['Cider','Russet','Maple','Straw']:
        m=materials[name]
        nodes=m.node_tree.nodes
        link=m.node_tree.links.new
        p=nodes.get('Principled BSDF')
        tex=nodes.new('ShaderNodeTexImage');tex.image=image
        mix=nodes.new('ShaderNodeMixRGB')
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1
        mix.inputs[2].default_value=tuple((.26+.9*sqrt(q))*k for q,k in zip(m.diffuse_color,(1.3,2.2,2.6,1)))
        link(tex.outputs['Color'],mix.inputs[1])
        link(mix.outputs[0],p.inputs['Base Color'])
        link(tex.outputs['Alpha'],p.inputs['Alpha'])
    s.cycles.samples=6
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Autumn.blend'))
    target=d.parents[3]/'Assets/ChudSelect/Resources/Titan/Autumn.fbx'
    b.ops.export_scene.fbx(filepath=str(target),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(target))
    for obj in b.context.scene.objects:
        if obj.type!='MESH':continue
        assert obj.data.uv_layers and len(obj.data.loop_triangles)==audit[obj.name][1]
        assert {m.name for m in obj.data.materials}==set(audit[obj.name][2])
        if obj.name.startswith(('Maple','Litter')):
            assert len(obj.data.uv_layers)==2
            uv,flutter=obj.data.uv_layers
            kind=2 if obj.name.startswith('Litter') else 1
            marked=[i for i,t in enumerate(flutter.data) if abs(t.uv.y-kind)<.01]
            assert marked and len(marked)%24==0
            assert set(tuple(uv.data[i].uv) for i in marked)=={(x/2,y/2) for x in range(3) for y in range(3)}
        if obj.name.startswith(('Verge','Litter')):
            for vert in obj.data.vertices:
                x,y,z=obj.matrix_world@vert.co
                assert abs(x)>=5.6 or y<=19
    assert sum(len(o.data.loop_triangles) for o in b.context.scene.objects if o.type=='MESH')==total
else:
    s.render.filepath=str(d/('View'+sys.argv[-1]+'.png'));b.ops.render.render(write_still=True)
