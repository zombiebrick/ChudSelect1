"""Blender 5.3 -b -P ritual_grafts.py [-- --publish]. Authored branching bark for Heartwood."""
from pathlib import Path
import bpy,struct,io,math,sys,numpy as np
from math import sin,cos,pi
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
root=Path(__file__).resolve().parents[3]
out=root/'Authoring/Source/pickle'
resources=root/'Assets/ChudSelect/Champions/pickle/Resources'
f=io.BytesIO((resources/'BriarForms.bytes').read_bytes())
def num():return struct.unpack('<i',f.read(4))[0]
def arr(n,w,fmt='<f4'):
    return np.frombuffer(f.read(n*w*np.dtype(fmt).itemsize),fmt).reshape(n,w)
bones=num()
for i in range(bones):
    f.read(f.read(1)[0]+4)
    for stride in (12,16,12):f.read(stride*num())
for i in range(2):f.read(num())
n=num()
p=arr(n,3);normal=arr(n,3);color=arr(n,3);uv=arr(n,2)
ids=arr(n,4,'B');weights=arr(n,4)
tri=[arr(num(),1,'<i').reshape(-1,3) for _ in range(3)]
# Project onto the published face island, avoiding the hood and the helmet lip.
portrait=BVHTree.FromPolygons(p.tolist(),tri[1].tolist(),all_triangles=True)
head=BVHTree.FromPolygons(p.tolist(),np.vstack(tri[:2])[np.all(ids[np.vstack(tri[:2]),0]==26,axis=1)].tolist(),all_triangles=True)
def skin(x,y):
    for tree in (portrait,head):
        hit=tree.ray_cast(V((x,y,.45)),V((0,0,-1)),.45)[0]
        if hit is not None:return hit
    raise ValueError((x,y))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
mat=bpy.data.materials.new("Heartwood Bark")
mat.use_nodes=True
nodes=mat.node_tree.nodes
links=mat.node_tree.links
attr=nodes.new('ShaderNodeVertexColor');attr.layer_name='Rind'
noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=78
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.63
links.new(attr.outputs['Color'],mix.inputs[1]);links.new(noise.outputs['Fac'],mix.inputs[2])
links.new(mix.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
output=io.BytesIO()
output.write(b'GRF2')
def begin():
    global verts,faces,serial
    verts=[];faces=[];serial=0
def branch(path,radius,start,end,facial=False,sides=9,shade=1):
    global serial
    serial+=1
    axis=V((1,0,0))
    seed=serial*2.39996
    total=len(path)-1
    dist=0
    for j,q in enumerate(path):
        t=j/total
        if j:dist+=(q-path[j-1]).length
        tangent=(path[min(j+1,total)]-path[max(0,j-1)]).normalized()
        if abs(tangent.dot(axis))>.98:axis=V((0,1,0)) if abs(tangent.y)<.9 else V((0,0,1))
        normal=tangent.cross(axis).normalized()
        axis=normal.cross(tangent).normalized()
        ring=len(verts)
        envelope=(1-t*.99)**.48*(1+.114*sin(seed+18*t)+.061*cos(seed+41*t))
        for k in range(sides):
            a=2*pi*k/sides+seed+.52*sin(4*t+seed)
            ridge=1+.17*sin(4*a+seed)+.087*cos(3*a-t*6)
            spoke=axis*cos(a)+normal*sin(a)
            point=q+spoke*(radius*envelope*ridge)
            grain=V((5+radius*2*cos(a),dist*(3.4 if facial else 1.1),seed+radius*2*sin(a)))
            level=shade*(1+.23*sin(3*a+t*4)+.22*cos(5*a-seed)+.15*sin(21*t+seed))
            moss=.5+.5*cos(8*t+seed)
            rgb=(level*(.22-.11*moss),level*(.086+.072*moss),level*.029)
            sap=(.32 if facial else .15)*(.55+.45*sin(seed+12*t)) if k==1 else .006
            verts.append((*point,*q,*grain,*rgb,sap,start+t*(end-start)))
            if j:
                a=ring+k;b=ring+(k+1)%sides
                faces.extend([(a-sides,b-sides,a),(a,b-sides,b)])
def finish(name,hidden=False):
    data=np.asarray(verts,dtype='<f4')
    order=np.asarray(faces,dtype='<i4')
    assert len(data)<65535 and np.isfinite(data).all() and order.max()<len(data)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(data[:,[0,2,1]]*[1,-1,1],[],faces)
    assert not mesh.validate()
    mesh.materials.append(mat)
    mesh.color_attributes.new(name='Rind',type='FLOAT_COLOR',domain='POINT').data.foreach_set('color',data[:,9:13].flatten())
    mesh.attributes.new('GrowthTick','FLOAT','POINT').data.foreach_set('value',data[:,13].flatten())
    mesh.attributes.new('GrowthCenter','FLOAT_VECTOR','POINT').data.foreach_set('vector',(data[:,[3,5,4]]*[1,-1,1]).astype('<f4').flatten())
    mesh.attributes.new('BarkGrain','FLOAT_VECTOR','POINT').data.foreach_set('vector',data[:,6:9].flatten())
    obj=bpy.data.objects.new(name,mesh);scene.collection.objects.link(obj);obj.hide_set(hidden)
    output.write(struct.pack('<ii',len(data),order.size));output.write(data.tobytes());output.write(order[:,[0,2,1]].tobytes())
    print(name,serial,'roots',len(data),'points',len(faces),'triangles',data[:,13].min(),data[:,13].max())
    return obj
begin()
# Interpolate the exact portrait UVs back to the bind-space skin. Growth
# starts just inside the open mouth, not on the underside of the jaw.
def landmark(x,y):
    for triangle in tri[1]:
        matrix=np.vstack((uv[triangle].T,[1,1,1]))
        if abs(np.linalg.det(matrix))<1e-10:continue
        bary=np.linalg.solve(matrix,[x,y,1])
        if min(bary)>=-1e-6:return V(bary@p[triangle])
    raise ValueError((x,y))
mouth=landmark(.47,.211)
eyes=[landmark(.219,.727),landmark(.721,.727)]
print('Mouth and eyes',mouth,*eyes)
assert abs(mouth.y-1.739)<.002 and abs(mouth.x)<.002
assert all(.068<abs(q.x)<.074 and abs(q.y-1.889)<.002 for q in eyes)
def runner(keys,side,start,end,r,phase,lip=False,over=0):
    samples=[]
    for j in range((len(keys)-1)*5+1):
        u=j/5
        i=min(len(keys)-2,int(u))
        a,b,c,d=[V(keys[max(0,min(len(keys)-1,k))]) for k in (i-1,i,i+1,i+2)]
        t=u-i
        x,y=(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)*.5
        x+=.0018*sin(phase+j*.82)
        # Pull the outside edge in along the rounded lower jaw and brow.
        width=.122-.068*max(0,min(1,(1.75-y)/.079))-.062*max(0,min(1,(y-1.934)/.063))
        pt=skin(max(-width,min(width,x))*side,y)
        pt.z+=r*(.44+.19*sin(j*.71+phase))+.0025+over
        if lip:
            # A raised loop clears the lower lip before attaching to the cheek.
            pt.z+=.041*math.exp(-((j-5)/3.5)**2)-.024*math.exp(-(j/2.6)**2)
        samples.append(pt)
    branch(samples,r,start,end,True,10,1.24)
for side in (-1,1):
    delay=1.4 if side>0 else 0
    for i,(start,end,r,keys) in enumerate([
        (65,92,.017,[(.009,mouth.y),(.031,1.735),(.059,1.752),(.086,1.78),(.112,1.829),(.109,1.882),(.083,1.925),(.047,1.955),(.019,1.997)]),
        (67,84,.012,[(.015,1.741),(.028,1.712),(.013,1.686),(.044,1.678),(.085,1.702),(.099,1.76)]),
        (71,91,.012,[(.055,1.747),(.054,1.804),(.032,1.838),(.015,1.88),(.046,1.911),(.073,1.931)]),
        (74,87,.008,[(.087,1.783),(.098,1.812),(.076,1.852),(.034,1.857)]),
        (77,93,.011,[(.109,1.832),(.122,1.879),(.106,1.947),(.091,1.969)]),
        (85,98,.012,[(.082,1.924),(.036,1.932),(.001,1.91),(-.015,1.94)]),
        (86,99,.007,[(.045,1.95),(.068,1.97),(.064,1.993)]),
        (79,93,.009,[(.028,1.876),(.012,1.881),(.005,1.863)])
    ]):
        if i==1 and side<0:keys[2:4]=[(.046,1.69),(.079,1.699)]
        if i==3 and side<0:keys=[(.089,1.789),(.077,1.83),(.069,1.856),(.049,1.864)]
        runner(keys,side,start+delay,end,r,side*.67+i,i<2)
    # Smaller forks cross the nose, brow and mouth in the opposite direction.
    # Anchor low first, then bridge the eyes only in the final moments.
    for i in range(10):
        y=1.694+i*.031
        close=91 if i in (6,7) else 80+i*1.1
        keys=[]
        for j in range(6):
            t=j/5
            x=.111*(1-t)-.035*t+.008*sin(t*pi*2+i)
            bend=.021*sin(t*pi*1.5+side*i*.91)+.008*sin(t*9+i+side)
            keys.append((x,min(1.988,max(1.674,y+bend))))
        runner(keys,side,close+delay,100+(i%3),.024+.003*sin(i),i*2+side,False,.004)
    # Long vertical interlocks close the spaces between the horizontal runners.
    for i in range(5):
        x=.011+i*.024
        keys=[(x+.011*sin(j*1.7+side*i),1.682+j*.038) for j in range(9)]
        if i%2:keys.reverse()
        runner(keys,side,87+i+delay,102,.021+.002*cos(i),i*.9+side,False,.012)
finish('Heartwood • Jaw and brow')
begin()
# Intertwined crown and rootstock, woven clockwise and anticlockwise. The two
# growth fronts meet across the shoulders. Struts split from existing knots.
for i in range(32):
    phase=i*2.39996
    side=(-1)**i
    downward=i>=22
    path=[]
    for j in range(41):
        t=j/40
        u=1-t if downward else t
        a=phase+side*(2.16*u+.12*sin(phase+11*u))
        envelope=max(.015,sin(pi*(.1+.9*u)))**.48
        radius=envelope*(.876+.061*sin(i+13*u))+.05*cos(phase+17*u)
        y=-.12+1.93*u+.053*sin(phase+9*u)
        path.append(V((radius*cos(a),y,.24+.22*u+radius*sin(a))))
    start=(104+i%5 if downward else 105+i%7)
    end=125+i%8
    branch(path,.124 if downward else .167,start,end)
    for j in [11,24]:
        origin=path[j];outward=V((origin.x,0,origin.z-.34)).normalized()
        across=V((outward.z,0,-outward.x))
        fork=[origin+outward*.17*sin(t*pi*.82)+across*side*(.27*t+.06*sin(t*6))+V((0,(.46*t-.10*sin(t*4))*(-1 if downward else 1),0)) for t in np.linspace(0,1,14)]
        branch(fork,.076,start+(end-start)*j/40,end+1,False,7,1.16)
shell=finish('Heartwood • Interlocked cocoon')
# Fit a second pose on the same woven topology. Broad shoulders flare from
# the original hips, then fold around the socket where the relic exits.
with (resources/'HeartwoodV2.bytes').open('rb') as h:
    h.seek(4+16*16)
    nv,nt=struct.unpack('<ii',h.read(8))
    trunk=np.frombuffer(h.read(nv*72),'<f4').reshape(nv,18)[:,:3]
    idx=np.frombuffer(h.read(nt*12),'<i4').reshape(nt,3)
reference=bpy.data.meshes.new('Warden bind')
reference.from_pydata(trunk[:,[0,2,1]]*[1,-1,1],[],idx[:,::-1].tolist())
guide=bpy.data.objects.new(reference.name,reference)
scene.collection.objects.link(guide)
guide.hide_render=True
guide.hide_set(True)
shell.shape_key_add(name='Cradle')
locked=shell.shape_key_add(name='Sternum')
def fit(v):
    x,y,z=v[:3]
    h=y-.9
    front=z-.34-.12*h
    width=1.23+.27*h
    y=2.88+.82*h+.14*x*x
    z=.39+.76*front-.19*x*x
    x=x*width+.065*sin(h*4)
    # Splay front strands around the blade's diagonal exit.
    u=x-.21*(z-.72)
    v=y-2.96+.54*(z-.72)
    s=max(0,min(1,(front-.16)/.5))*max(0,1-math.hypot(u,v)/.55)
    a=math.atan2(v,u)
    return x+.18*s*cos(a),y+.18*s*sin(a),z+.08*s
seat=np.asarray([fit(v) for v in verts],dtype='<f4')
assert np.isfinite(seat).all()
locked.data.foreach_set('co',(seat[:,[0,2,1]]*[1,-1,1]).astype('<f4').flatten())
for frame,value in [(163,0),(189,1)]:
    locked.value=value
    locked.keyframe_insert(data_path='value',frame=frame)
output.write(seat.tobytes())
tree=BVHTree.FromPolygons(trunk.tolist(),idx.tolist(),all_triangles=True)
touch=sum(tree.find_nearest(V(q.tolist()))[3]<.045 for q in seat)
print('Warden socket contact vertices within 45 mm:',touch)
assert touch>600
# Front-facing bind-space reference for inspecting root contact in the editable source.
used,index=np.unique(tri[1],return_inverse=True)
mesh=bpy.data.meshes.new('Portrait reference')
mesh.from_pydata(p[used][:,[0,2,1]]*[1,-1,1],[],index.reshape(-1,3).tolist())
scene.collection.objects.link(bpy.data.objects.new(mesh.name,mesh))
scene.render.fps=60
scene.frame_start=1;scene.frame_end=216
payload=output.getvalue()
(out/'RitualGrafts.bytes').write_bytes(payload)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'RitualGrafts.blend'),compress=True)
if '--publish' in sys.argv:
    (resources/'RitualGrafts.bytes').write_bytes(payload)
    assert (resources/'RitualGrafts.bytes').read_bytes()==payload


