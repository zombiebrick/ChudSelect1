"""Blender headless 5.3.1. From this folder run -b -P banks.py -- publish."""
import bpy as b,sys,json,re,uuid,random,shutil
from math import sin,cos,tau
from pathlib import Path
from mathutils import Vector
d=Path(__file__).resolve().parent
assets=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
out=d.parents[3]/'Authoring/Build/Escarpment'
out.mkdir(parents=True,exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
rng=random.Random(652)
R=rng.uniform
def G(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)
def hill(x,z):
    a=abs(x)
    u=G((z+1)/21 if x<0 else (z-4)/16)
    spine=11-5*u+(1 if x<0 else -1)*u*(1-u)*5
    flank=G((a-2.55)/2.25)*G((9-abs(a-spine))/6)
    outcrop=sin(.83*x+z*.35)+.53*sin(1.79*z-x*.61)+.3*sin(2.7*x+z)
    choir=(5.97*u+outcrop*u*(1-u)*1.36)*flank*G((23-z)/2.6)
    gully=(a-9.5-.19*z)/6
    ditch=1.52*G(1-gully*gully-((z+3)/10)**2)
    return choir-ditch+3.5*G(1-((a-24)/9)**2-((z-4)/9)**2)-1.38*G(1-((a-27)/6)**2-((z+14)/11)**2)
verts=[];faces=[];slots=[]
def vertex(x,z,h):
    verts.append((-x,-z,h))
def face(m,*indices):
    faces.append(indices);slots.append(m)
roots=[]
def outcrop(x,z,size,low=False):
    n=rng.randint(5,8)
    base=len(verts)
    noise=[R(.7,1.2) for i in range(n)]
    twist=R(-1,1)
    for k,(f,h) in enumerate(((.93,-.67),(1,.26),(.65,.6))):
        for i in range(n):
            angle=i*tau/n+twist+k*.1
            dx=size*f*noise[i]*cos(angle)
            dz=size*.76*f*noise[i]*sin(angle)
            bed=hill(x+dx,z+dz)
            rim=hill(x,z)+size*(h+R(-.09,.09))+.22*dx
            # Cut the base into the actual downhill face. The ring above it
            # follows the slope so large blocks don't present a flat underside.
            if k==0:
                roots.append(len(verts))
                rim=min(rim,bed-.19)
            elif k==1:
                rim=.36*rim+.64*(bed+size*.13)
            if low and k:rim=bed+.69*(rim-bed)
            vertex(x+dx,z+dz,rim)
            if k:
                u=base+i+n*(k-1)
                v=base+(i+1)%n+n*(k-1)
                face(0 if k==1 or R(0,1)<.45 else 1,u,v,v+n,u+n)
    face(2 if R(0,1)<.68 else 1,*range(base+n*2,base+n*3))
def tuft(x,z,r):
    for j in range(8):
        a=j*2.4
        h=r*R(.52,1.3)
        dx,dz=h*cos(a),h*sin(a)
        i=len(verts)
        for t,w,y in ((.12,-.094,-.35),(.12,.094,-.35),(.28,.069,.6),(.68,0,1),(.28,-.069,.6)):
            vertex(x+t*dx+w*dz,z+t*dz-w*dx,hill(x,z)+h*y)
        face(2 if R(0,1)<.65 else 3,i,i+1,i+2,i+3,i+4)
def leaf(x,z):
    i=len(verts)
    a=R(0,tau)
    size=R(.065,.16)
    for t,w in ((-.9,0),(-.5,-.78),(-.15,-.41),(.5,-.82),(.33,-.29),(1,0),(.33,.29),(.5,.82),(-.15,.41),(-.5,.78)):
        u=x+size*(t*cos(a)-w*sin(a));v=z+size*(t*sin(a)+w*cos(a))
        vertex(u,v,hill(u,v)+.048+abs(w)*.032)
    face(rng.choice([4,4,5]),*range(i,i+10))
for side in (-1,1):
    for j in range(108):
        z=R(4,19.6)
        u=G((z-1)/19)
        path=11-5*u-side*u*(1-u)*5
        width=rng.choice((-1,1))*R(1.85,4.6)
        x=side*(path+width)
        if abs(x)<3.25:continue
        size=min(abs(width)-1.4,abs(x)-2.77,R(.25,1.28))
        if j%2:outcrop(x,z,size)
        for k in range(6):
            tuft(x+R(-.65,.65),z+R(-.65,.65),R(.17,.61))
        for k in range(5):
            leaf(x+R(-1.35,1.35),z+R(-1.35,1.35))
# A fall of shale below the two exposed downhill faces. Add after the
# original pass so the seed and the remaining verge are unchanged.
for x,z in [(-7.3,4.3),(-13.9,4.1),(4,8.4),(13.7,4.8)]:
    side=1 if x>0 else -1
    for j in range(22):
        q=j/21
        u=x+R(-1.15,1.15)
        w=z-.59-q*1.76+R(-.2,.2)
        t=G((w+1)/21 if side<0 else (w-4)/16)
        path=11-5*t-side*t*(1-t)*5
        size=R(.32,.68)*(1-.73*q)
        if abs(abs(u)-path)<1.33+size or abs(u)<3.1+size:continue
        outcrop(u,w,size,True)
s=b.context.scene
mesh=b.data.meshes.new('Choir banks')
mesh.from_pydata(verts,[],faces)
palette=dict(Slate='463D48',Ashlar='897365',Moss='819046',Straw='C1933E',Russet='8A180C',Cider='FF731D')
for name,hex in palette.items():
    m=b.data.materials.new(name)
    m.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(hex))+(1,)
    m.use_nodes=True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=m.diffuse_color
    mesh.materials.append(m)
mesh.polygons.foreach_set('material_index',slots)
assert not mesh.validate()
mesh.update()
uv=mesh.uv_layers.new(name='Bank')
for p in mesh.polygons:
    k=max(range(3),key=lambda k:abs(p.normal[k]))
    for i in p.loop_indices:
        pt=mesh.vertices[mesh.loops[i].vertex_index].co
        uv.data[i].uv=(pt[(k+1)%3]/3,pt[(k+2)%3]/3)
obj=b.data.objects.new('Escarpment',mesh);s.collection.objects.link(obj)
b.ops.object.light_add(type='SUN',location=(1,5,12))
b.context.object.data.energy=4
b.context.object.rotation_euler=(.33,.51,.8)
b.ops.object.camera_add(location=(0,9,6))
s.camera=b.context.object
s.camera.rotation_euler=(Vector((0,-14,3))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.camera.data.lens=25
s.render.engine='CYCLES';s.cycles.samples=2
s.render.resolution_x=720;s.render.resolution_y=350;s.render.resolution_percentage=100
s.render.filepath=str(d/'Verge.png')
b.ops.wm.save_as_mainfile(filepath=str(d/'Escarpment.blend'))
b.ops.render.render(write_still=True)
fbx=out/'Escarpment.fbx'
b.ops.export_scene.fbx(filepath=str(fbx),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(fbx))
obj,=[o for o in b.context.scene.objects if o.type=='MESH']
m=obj.data
assert len(m.uv_layers)==1 and len(m.loop_triangles)<58000 and len(m.materials)==6 and len(m.vertices)<65535
points={tuple(round(c,3) for c in obj.matrix_world@v.co) for v in m.vertices}
for i in roots:
    x,y,z=verts[i]
    assert z<=hill(-x,-y)-.189
    assert any(tuple(round(q,3) for q in (x+dx,y+dy,z+dz)) in points
               for dx in (0,.001,-.001) for dy in (0,.001,-.001) for dz in (0,.001,-.001))
audit=dict(materials=[a.name for a in m.materials],triangles=len(m.loop_triangles),vertices=len(m.vertices),embedded_roots=len(roots))
(d/'audit.json').write_text(json.dumps(audit,indent=2))
if 'publish' in sys.argv:
    shutil.copyfile(fbx,assets/fbx.name)
    meta=assets/'Escarpment.fbx.meta'
    if not meta.exists():
        meta.write_text(re.sub('guid: [a-f0-9]{32}','guid: '+uuid.uuid4().hex,(assets/'Autumn.fbx.meta').read_text(),count=1))
print(audit)
