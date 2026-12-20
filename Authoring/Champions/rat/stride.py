# In-place diagonal run. Solve sagittal leg lengths analytically for level paws.
from math import atan2,acos,hypot,pi
from mathutils import Euler,Matrix
for a in bpy.data.actions: a.use_fake_user=True
rig.animation_data_clear()
rig.animation_data_create().action=bpy.data.actions.new('Study_Daniel_Flow')
bones=rig.pose.bones
for b in bones:
    b.matrix_basis=Matrix.Identity(4)
    b.rotation_mode='QUATERNION'

def key(name,x=0,y=0,z=0,dy=0,dz=0):
    b=bones[name]
    q=b.bone.matrix_local.to_quaternion()
    b.location=q.inverted() @ Vector((0,dy,dz))
    b.rotation_quaternion=q.inverted() @ Euler((x,y,z)).to_quaternion() @ q
    for path in ('location','rotation_quaternion'):
        b.keyframe_insert(data_path=path,frame=i+1,group=name)

def leg(name,t,drop,rear):
    a,b,c=[bones[name+s].bone.head_local for s in ('','Shin','Paw')]
    ab,bc=b-a,c-b
    l=hypot(ab.y,ab.z)
    m=hypot(bc.y,bc.z)
    # Constant velocity stance, Hermite return with matched endpoint speed.
    stance=.38
    if t<stance:
        travel=.48*(t/stance-.5)
        lift=0
    else:
        u=(t-stance)/(1-stance)
        travel=.24-.48*smooth(0,1,u)+.48*(1-stance)/stance*u*(1-u)*(1-2*u)
        lift=(.185 if rear else .15)*sin(pi*u)**2
    dy=c.y-a.y+travel
    dz=c.z-a.z+lift-drop
    d=hypot(dy,dz)
    assert abs(l-m)<d<l+m,(name,t,d,l+m)
    direction=atan2(dy,-dz)
    bend=(-1 if rear else 1)*acos((d*d+l*l-m*m)/(2*d*l))
    upper=direction+bend
    lower=atan2(dy-l*sin(upper),-dz-l*cos(upper))
    x=upper-atan2(ab.y,-ab.z)
    y=lower-atan2(bc.y,-bc.z)
    key(name,x,dz=drop)
    key(name+'Shin',y-x)
    key(name+'Paw',-y-.28*lift)

scene.render.fps=60
scene.render.fps_base=1
scene.frame_start=1
scene.frame_end=24
for i in range(25):
    t=i/24
    p=tau*(t-.19)
    chest=-.046-.04*cos(2*p)
    hip=-.049-.041*cos(2*p-.88)
    key('Spine0',.024*sin(2*p-.8),dz=hip)
    key('Spine1',-.04*sin(2*p-.5),dz=(chest-hip)*.45)
    key('Spine2',.014*sin(2*p),dz=(chest-hip)*.55)
    key('Head',.044*sin(2*p-.65),.034*sin(p),.037*cos(p),-.033*sin(2*p),chest*.68)
    for s,side in ((-1,'L'),(1,'R')):
        lag=2*p-1.3+s*.24
        key('Ear'+side,-.205+.16*cos(lag)+s*.05*sin(p),s*(.09+.045*sin(lag)),.055*sin(p+s))
        phase=t+(.5 if s<0 else 0)
        leg('Fore'+side,phase%1,chest,False)
        leg('Rear'+side,(phase+.43)%1,hip,True)
scene.frame_set(1)
