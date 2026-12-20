"""Blender -b -noaudio --factory-startup -P mog_ascension.py -- publish"""
import bpy as b, random, struct, sys
from math import sin,cos,tau,pi
from mathutils import Vector as V, Quaternion as Q
from pathlib import Path
root=Path(__file__).resolve().parent
out=root.parents[2]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/MogAscension.bytes'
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
    points=[];faces=[];colors=[]
    frost=(.42,1,1.5,.83)
    pearl=(1.45,1.8,2,.97)
    def strip(rows):
        last=None
        for row in rows:
            j=len(points)
            for p,c in row:points.append(p);colors.append(c)
            if last!=None:
                for i in range(len(row)-1):faces.extend([(last+i,last+i+1,j+i),(j+i,last+i+1,j+i+1)])
            last=j
    # Mirror the paired reliquaries. Each pinion trails the primary.
    for hand in (-1,1):
        for rank in range(2):
            for i in range(10):
                delay=.014*i+.06*rank
                open=ramp((t-delay)/.28)
                close=ramp((t-.51-delay)/.27)
                length=(2.42-.109*i)*open*(1-close)*(1-.39*rank)
                a=1.44-open*(.68+i*.123)+close*(.8+i*.055)
                rows=[]
                for j in range(8):
                    u=j/7
                    angle=a-.27*sin(u*pi)
                    x=.39+length*u*cos(angle)
                    z=.12-.07*i+length*u*sin(angle)
                    center=V((hand*x,.28+i*.012-.17*rank,z))
                    w=.107*length*sin(pi*u)**.73
                    row=[]
                    for v,col in [(-1,shadow),(-.82,gold),(-.69,steel),(0,pearl),(.73,frost),(1,ice)]:
                        row.append((center+w*V((-hand*v*sin(angle),-.26*(1-abs(v)),v*cos(angle))),col))
                    rows.append(row)
                strip(rows)
    # Two offset halo rings and twelve gilded lancets.
    flare=ramp((t-.405)/.12)*(1-ramp((t-.56)/.36))
    gate=ramp(t/.19)*(1-ramp((t-.745)/.24))
    def axis(a):return V((cos(a),0,sin(a)))
    for i in range(12):
        a=i*tau/12+t*1.63
        for side in (-1,1):
            rows=[]
            for j in range(8):
                v=a+j*.034*side
                r=.74+gate*.39+flare*.42-.14*sin(j*pi/7)
                rows.append([(axis(v)*(r+d*gate)+V((0,.47,0)),col) for d,col in [(-.034,gold),(0,pearl),(.023,ice)]])
            strip(rows)
        radius=gate*(.43 if i%3 else .75)
        anchor=axis(a)*(1.12+.42*flare)+V((0,.45,0))
        strip([[(anchor+radius*(axis(a)*u+axis(a+pi/2)*v*w),col) for v,col in [(-1,gold),(0,pearl),(1,ice)]] for u,w in [(-.20,0),(.32,.21),(1,0)]])
    for i in range(44):
        a=i*tau/44
        v=axis(a);k=axis(a+pi/2)
        p=v*(.38+1.42*ramp((t-.43)/.4))+V((0,.16,0))
        r=flare*(.37+1.51*sin(i*1.23)**4)
        strip([[(p+r*(v*u+k*w*s),col) for s,col in [(-1,ice),(0,white),(1,gold)]] for u,w in [(0,0),(.19,.054),(1,0)]])
    return points,faces,colors
frames=[pose(k/30) for k in range(31)]
v,tri,c=frames[0]
assert all(f==tri and colors==c for _,f,colors in frames)
mesh=b.data.meshes.new('Rime enamel')
mesh.from_pydata(v,[],tri)
obj=b.data.objects.new('Seraph of the eighth seal',mesh)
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
s.frame_set(15)
s.display.shading.color_type='VERTEX'
s.display.shading.light='FLAT'
b.context.preferences.filepaths.save_version=0
if __name__=='__main__':
    b.ops.wm.save_as_mainfile(filepath=str(root/'MogAscension.blend'))
    out.write_bytes(data)
b.ops.object.camera_add(location=(0,-8,0))
cam=s.camera=b.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=6.6
s.render.resolution_x=s.render.resolution_y=360
s.render.engine='BLENDER_WORKBENCH'
for f in (8,13,17,21,25):
    s.frame_set(f)
    s.render.filepath=str(root.parents[2]/'Library'/('ascend%d.png'%f))
    b.ops.render.render(write_still=True)

