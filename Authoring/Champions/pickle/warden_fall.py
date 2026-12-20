"""Blender 5.3 -b --factory-startup -P warden_fall.py [-- --publish].
Bakes the fall on the existing Storm oak armature. Terrain corrections run in Unity.
"""
import bpy, math, struct, sys
from mathutils import Matrix, Vector as V
from pathlib import Path
root=Path(__file__).resolve().parents[3]
src=root/'Authoring/Source/pickle'
dst=root/'Assets/ChudSelect/Champions/pickle/Resources'
bpy.ops.wm.open_mainfile(filepath=str(src/'HeartwoodV2.blend'))
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
rig=bpy.data.objects['Storm oak rig']
rig.animation_data.action=None
basis=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
bones=list(rig.data.bones)
# Order by the skinned mesh contract, not Blender's depth first traversal.
pivots=(dst/'HeartwoodV2.bytes').read_bytes()
parent=[];bind=[];joints=[]
for i in range(16):
    par,*p=struct.unpack_from('<i3f',pivots,4+i*16)
    parent.append(par);bind.append(V(p))
    bone=min(bones,key=lambda b:(b.head_local-basis@V(p)).length)
    assert (bone.head_local-basis@V(p)).length<.0001
    joints.append(rig.pose.bones[bone.name])
def rot(x,a='X'):return Matrix.Rotation(math.radians(x),3,a)
def smooth(a,b,t):
    k=max(0,min(1,(t-a)/(b-a)))
    return k*k*(3-2*k)
def key(t,keys):
    for (a,*v),(b,*w) in zip(keys,keys[1:]):
        if t<=b:return [x+(y-x)*smooth(a,b,t) for x,y in zip(v,w)]
    return keys[-1][1:]
def solve(p,r,i,goal,pole,end):
    a=bind[i+1]-bind[i];b=bind[i+2]-bind[i+1]
    delta=goal-p[i];axis=delta.normalized()
    d=min(a.length+b.length-.002,max(.12,delta.length))
    u=(d*d+a.length_squared-b.length_squared)/(2*d)
    elbow=axis*u+(pole-axis*axis.dot(pole)).normalized()*math.sqrt(max(0,a.length_squared-u*u))
    r[i]=a.rotation_difference(elbow).to_matrix()
    r[i+1]=b.rotation_difference(axis*d-elbow).to_matrix()
    r[i+2]=end
    p[i+1]=p[i]+elbow;p[i+2]=p[i]+axis*d
def frame(t):
    p=bind.copy();r=[Matrix.Identity(3) for _ in p]
    # Chest contracts around the core, then the spine recoils. Hips hit first.
    height,z,lean,spine,neck,tilt=key(t,[
      (0,1.42,0,0,0,0,0),(14,1.26,-.06,6,11,26,-3),
      (27,1.39,-.08,1,5,9,2),(43,1.43,-.28,-6,-10,-17,3),
      (59,1.34,-.65,-19,-20,-34,7),(73,.99,-1.13,-41,-35,-28,10),
      (81,.46,-1.56,-70,-51,-30,9),(85,.57,-1.64,-75,-62,-50,5),
      (89,.51,-1.68,-84,-83,-71,-4),(94,.46,-1.67,-81,-91,-94,3),
      (99,.48,-1.66,-83,-82,-70,1),(105,.46,-1.66,-83,-87,-84,-1),
      (112,.46,-1.66,-83,-86,-81,0)])
    p[0]=V((.12*smooth(34,80,t),height,z))
    r[0]=rot(lean)
    r[1]=rot(lean*.45+spine*.55)
    r[2]=rot(tilt,'Z')@rot(spine)
    r[3]=rot(neck)@rot(24*smooth(70,101,t),'Y')
    for j in [1,2,3,4,7,10,13]:
        a=parent[j];p[j]=p[a]+r[a]@(bind[j]-bind[a])
    for side,i,j in [(1,4,10),(-1,7,13)]:
        w=t-(0 if side>0 else 9)*smooth(15,76,t)
        x,y,z,pitch,roll=key(w,[
          (0,2.09,1.38,.46,0,0),(13,1.35,2.14,1.14,-58,35),
          (24,1.21,2.7,1.55,-85,54),(39,1.58,3.12,1.36,-110,67),
          (56,2.46,3.38,.68,-130,45),(72,2.97,2.86,-.78,-91,75),
          (82,3.15,1.85,-2.31,-53,78),(90,3.17,.45,-3.76,15,93),
          (94,3.14,.66,-3.91,24,105),(99,3.18,.46,-4,18,96),
          (110,3.18,.46,-4.04,16,98)])
        pole=V((side*.47,-.35-smooth(25,83,t),-1))
        solve(p,r,i,V((side*x,y,z)),pole,rot(side*roll,'Z')@rot(pitch))
        h=smooth(53,84,t)
        kick=smooth(73,87,t)*(1-smooth(87,100,t))
        foot=bind[j+2]+V((.25*side*h,.08*h+kick*(.38+.16*side),(-.59+.13*side)*h))
        solve(p,r,j,foot,V((side*.38,h,1-h)),rot(-69*h+18*kick)@rot(23*h*side,'Y'))
    return p,r
s.render.fps=60;s.frame_start=0;s.frame_end=112
payload=bytearray(struct.pack('<ii',16,113))
previous={};peak=(0,0,0)
for t in range(113):
    p,r=frame(t)
    payload+=struct.pack('<3f',*p[0])
    for i,pb in enumerate(joints):
        rest=pb.bone.matrix_local.to_3x3()
        local=r[parent[i]].transposed()@r[i] if i else r[i]
        q=local.to_quaternion()
        payload+=struct.pack('<4f',q.x,q.y,q.z,q.w)
        q=(rest.transposed()@basis@local@basis.transposed()@rest).to_quaternion()
        if i in previous:
            if previous[i].dot(q)<0:q.negate()
            peak=max(peak,(math.degrees(previous[i].rotation_difference(q).angle),t,i))
        previous[i]=q.copy()
        pb.rotation_quaternion=q
        pb.keyframe_insert('rotation_quaternion',frame=t)
        if i==0:
            pb.location=rest.transposed()@basis@(p[0]-bind[0])
            pb.keyframe_insert('location',frame=t)
    if t in (24,43,81,90,99,112):
        print('Frame',t,'Chest',p[2],'Hands',p[6],p[9])
print('Peak joint delta',peak)
assert peak[0]<44 and len(payload)==8+113*(12+16*16)
rig.animation_data.action.name='Heartless oak'
s.frame_set(92)
bpy.ops.wm.save_as_mainfile(filepath=str(src/'HeartwoodFall.blend'))
(src/'HeartwoodFall.bytes').write_bytes(payload)
if '--publish' in sys.argv:(dst/'HeartwoodFall.bytes').write_bytes(payload)
