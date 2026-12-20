"""Blender -b -noaudio --factory-startup -P can_burst.py -- publish"""
import bpy as b, random, struct, sys
from math import sin,cos,tau,pi
from mathutils import Vector as V, Quaternion as Q
from pathlib import Path
root=Path(__file__).resolve().parent
out=root.parents[2]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/CanBurst.bytes'
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.frame_end=31
s.render.fps=30
white=(2.3,2.8,3.4,1)
ice=(.07,.81,2.0,.88)
gold=(2.2,.79,.11,1)
steel=(.28,.45,.62,.95)
shadow=(.018,.062,.17,.95)
foam=(.74,1.38,1.82,.85)
def sat(x):return min(1,max(0,x))
def ramp(x):return sat(x)**2*(3-2*sat(x))
def radial(a):return V((cos(a),sin(a),0))
Z=V((0,0,1))
def pose(t):
    rng=random.Random(172)
    points=[];faces=[];colors=[]
    def vertex(v,c):
        points.append(v);colors.append(c)
    def quad(i,j,k,l):faces.extend([(i,j,k),(k,l,i)])
    # Gold-edged broken crown, flaring outwards with its lower rim folded under.
    for i in range(14):
        a=i*tau/14
        radius=.31+1.7*(1-(1-sat(t/.39))**3)
        h=rng.uniform(.11,.58)*ramp(1-t/.42)
        j=len(points)
        for u in range(7):
            d=radial(a+.061*u+t*.86)
            ridge=(1-abs(u-3)/3)**2
            p=d*radius+Z*(sin(a*3)*.15-.24*t)
            vertex(p-d*h*.64,ice)
            vertex(p+Z*h*(.14+ridge),gold)
            vertex(p+d*.14*h+Z*h*(.27+ridge),white)
            if u:
                k=j+3*u
                for m in (k,k+1):quad(m-3,m,m+1,m-2)
    # Each claw signs a separate slightly hooked, torn slash across the front arc.
    for i in range(3):
        f=t-.023*i
        tip=.16+.84*(1-(1-sat(f/.165))**2)
        tail=ramp((f-.13)/.33)
        for j in range(17):
            u=tail+(tip-tail)*j/16
            c=V(((i-1)*.39+.74-1.37*u+.19*sin(u*pi*2),-.58-.51*sin(pi*u),1.47-2.77*u+.11*(1-i)))
            w=.156*sin(pi*j/16)**.72*ramp((f+.015)/.036)*(1-tail)*rng.uniform(.81,1.19)
            for x,y,col in [(-1.5,0,shadow),(-.95,-.1,ice),(-.35,-.6,white),(.53,-.52,white),(.83,0,gold),(1.02,.07,shadow)]:
                vertex(c+V((x,y,-.35*x))*w,col)
                k=len(points)-1
                if j and x!=-1.5:quad(k-7,k-6,k,k-1)
    # Short radial spears, alternating banners of fire and frost.
    for i in range(25):
        d=(radial(i*2.4)+Z*rng.uniform(-.8,1.6)).normalized()
        w=d.cross(Z).normalized()
        f=sat(t/rng.uniform(.11,.32))
        l=rng.uniform(1.3,2.95)
        j=len(points)
        for u in range(3):
            r=l*(f+(.05,.16,.49)[u]*(1-f)+.36*sin(pi*f)*u*.5)
            p=d*r
            for k in range(-1,2):
                vertex(p+w*(.126*k*(u==1)*(1-f)**2),white if not k else (gold if i%3 else ice))
            if u:
                for m in range(j+3*u,j+3*u+2):quad(m-3,m,m+1,m-2)
    # Bent enamel flakes and faceted foam droplets separating into ballistic arcs.
    for i in range(118):
        d=radial(i*2.4)
        liquid=i>35
        life=rng.uniform(.37,.99)
        f=sat(t/life)
        p=d*(.19+rng.uniform(.86,3.6)*(1-(1-f)**2))
        p+=Z*(t*rng.uniform(1.25,7.8)-7.4*t*t)
        radius=rng.uniform(.02,.081) if liquid else rng.uniform(.09,.195)
        radius*=1-ramp((f-.39)/.59)
        q=Q((d+Z).normalized(),rng.uniform(-15,16)*t+i)
        j=len(points)
        if liquid:
            for u in [Z,-Z,*(radial(k*pi/2) for k in range(4))]:
                vertex(p+q@u*radius,white if u.z>0 else foam)
            for k in range(4):
                a=j+2+k;b=j+2+(k+1)%4
                faces.extend([(j,a,b),(j+1,b,a)])
        else:
            for k in range(3):
                for side in (-1,1):
                    vertex(p+q@V((side*.58,.56*(k==1),1.5*(k-1)))*radius,
                           steel if k==1 else gold if i%4==0 else white)
                if k:quad(j+2*k-2,j+2*k-1,j+2*k+1,j+2*k)
    return points,faces,colors
frames=[pose(k/30) for k in range(31)]
v,tri,c=frames[0]
assert all(f==tri and colors==c for _,f,colors in frames)
mesh=b.data.meshes.new('Rime enamel')
mesh.from_pydata(v,[],tri)
obj=b.data.objects.new('Shattered halo',mesh)
s.collection.objects.link(obj)
attr=mesh.color_attributes.new('Enamel','FLOAT_COLOR','POINT')
for j,color in enumerate(c):attr.data[j].color=color
obj.shape_key_add(name='First contact')
for k,(vertices,_,_) in enumerate(frames[1:],1):
    key=obj.shape_key_add(name='Beat %02d'%k,from_mix=False)
    for i,p in enumerate(vertices):key.data[i].co=p
    for frame,w in ((k,0),(k+1,1),(k+2,0)):
        key.value=w
        key.keyframe_insert(data_path='value',frame=frame)
data=bytearray(struct.pack('<iii',len(v),len(tri)*3,len(frames)))
for f in tri:data+=struct.pack('<3H',*f)
for col in c:data+=struct.pack('<4f',*col)
for k,(vertices,_,_) in enumerate(frames):
    s.frame_set(k+1)
    result=obj.evaluated_get(b.context.evaluated_depsgraph_get()).data
    assert max((p.co-v).length for p,v in zip(result.vertices,vertices))<.0001
    for p in result.vertices:
        x,y,z=p.co
        assert max(abs(x),abs(y),abs(z))<9
        data+=struct.pack('<3f',x,z,y)
print('PASS',len(v),len(tri),len(frames),len(data))
s.frame_set(5)
s.display.shading.color_type='VERTEX'
s.display.shading.light='FLAT'
b.context.preferences.filepaths.save_version=0
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(root/'CanBurst.blend'))
    out.write_bytes(data)
b.ops.object.camera_add(location=(1,-8,3))
cam=s.camera=b.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=6.8
s.render.resolution_x=s.render.resolution_y=360
s.render.engine='BLENDER_WORKBENCH'
for f in (3,6,11,18):
    s.frame_set(f)
    s.render.filepath=str(root.parents[2]/'Library'/('burst%d.png'%f))
    b.ops.render.render(write_still=True)

