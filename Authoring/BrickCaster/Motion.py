"""Append four editable takes after Sculpt.py, then run Export.ps1."""
import bpy
from math import radians, sin, cos, pi
from mathutils import Euler, Vector
from pathlib import Path

scene=bpy.context.scene
assert Path(bpy.data.filepath).name=='Brickmancer.blend'
rig,=[o for o in scene.objects if o.type=='ARMATURE']
rig.hide_set(False)
scene.frame_end=600
for frame,label in [(391,'Candy • Catch'),(512,'Step • L contact'),(545,'Dash • L contact'),
                    (570,'Kick off'),(580,'Float'),(588,'Contact'),(591,'Absorb'),(600,'Recover')]:
    if label not in scene.timeline_markers:scene.timeline_markers.new(label,frame=frame)

# Keys are in character space at each rest pivot. Store them in bone axes.
def pose(name,x=0,y=0,z=0):
    b=rig.pose.bones[name]
    basis=b.bone.matrix_local.to_3x3()
    turn=Euler(tuple(map(radians,(x,y,z)))).to_matrix()
    b.rotation_quaternion=(basis.transposed() @ turn @ basis).to_quaternion()
    b.keyframe_insert(data_path='rotation_quaternion',frame=f,group=name)

def torso(lean,tilt,turn,lift,sway=0):
    b=rig.pose.bones['Spine']
    b.location=b.bone.matrix_local.to_3x3().transposed() @ Vector((sway,0,lift))
    b.keyframe_insert(data_path='location',frame=f,group='Spine')
    pose('Spine',lean,tilt,turn)

def arm(s,upper,lower,wrist):
    suffix='.L' if s==1 else '.R'
    for joint,(x,y,z) in zip(('UpperArm','Forearm','Hand'),(upper,lower,wrist)):
        pose(joint+suffix,x,y*s,z*s)

def legs(s,hip,knee,foot,open_angle=0):
    suffix='.L' if s==1 else '.R'
    pose('Thigh'+suffix,hip,-s*open_angle)
    pose('Shin'+suffix,knee)
    pose('Foot'+suffix,foot,s*open_angle)

# A double scoop, watching one brick rise, then the opposite knee dips.
for f in range(391,512,2):
    t=(f-391)*pi/60
    scoop=max(0,sin(t))**4
    glance=max(0,-sin(t))**6
    torso(2-5*scoop+6*glance,-4*sin(t),6*sin(t-.3),.008*sin(2*t),.014*sin(t))
    pose('Head',5+8*glance-10*scoop,12*sin(t-.5),13*cos(t-.4))
    for s in (-1,1):
        lift=scoop if s>0 else glance
        arm(s,(-4-18*lift, -7*lift, 6*sin(t+s)),
             (-3-21*lift+7*sin(t+s),-8*lift, -14*lift),
             (7+24*lift,8*sin(2*t+s),-4))
        legs(s,0,0,0)

# Hip flexion, knee, shoe pitch and upper arm on contact, load, pass and lift.
walk=[(-29,9,9,36),(-23,20,3,29),(-12,25,-13,11),
      (6,14,-12,-11),(18,12,-6,-30),(7,44,-21,-25),(-21,51,-17,-4),(-35,29,-1,22)]
dash=[(-47,18,15,60),(-33,49,-16,40),(6,22,-17,3),
      (29,13,6,-33),(32,56,-29,-56),(8,96,-55,-49),(-47,102,-29,-12),(-63,62,7,39)]
for start,step,table,run in [(512,4,walk,0),(545,3,dash,1)]:
    for k in range(9):
        f=start+k*step
        t=k*pi/4
        torso(6+10*run+2*sin(2*t),-3*sin(t),(10+4*run)*cos(t),-(.008+.007*run)*sin(2*t))
        pose('Head',-3-8*run+2*sin(2*t-.4),2*sin(t),-8*cos(t))
        for s in (-1,1):
            hip,knee,foot,swing=table[(k+(4 if s<0 else 0))%8]
            legs(s,hip,knee,foot)
            # Rest forearms already point forward. Ease elbows on the backswing.
            arm(s,(swing-6,-2-4*run,-9),
                 (48-25*run-.33*swing,5,-8),(6,-8,2))

# One coordinated airborne silhouette. Foot contact followed by fast compression
# and a slower shoulder recovery keeps the landing readable on a single frame.
for f,lean,twist,lift,left,right,front,back in [
    (570,16, 6,-.016,(-30,48,-18),(-24,38,-14), 26, 41),
    (574, 5,11, .012,(-59,68,  8),(  9,31,  5),-57, 45),
    (580,-5,14, .018,(-78,94,  2),( 19,72,-27),-95, 32),
    (585, 4, 8, .008,(-43,49,  4),( 11,37,-14),-60, 14),
    (588,11, 4, .000,(-17,14,  3),(  6,12,-18),-18, 25),
    (591,24, 0,-.029,(-43,74,-31),(-32,67,-35), 34, 42),
    (596,11,-4,-.008,(-19,31,-12),(-15,29,-14), 11, 16),
    (600, 2, 0, .000,(  0, 0,  0),(  0, 0,  0),  0,  0)]:
    span=max(0,1-abs(580-f)/10)
    torso(lean,7*span,twist,lift)
    pose('Head',-lean*.7,-10*span,-twist*.8)
    legs(1,*left,7*span)
    legs(-1,*right,10*span)
    arm(-1,(front,-18*span,0),(14*span,-9*span,-15*span),(6*span,0,0))
    arm(1,(back,-45*span,10*span),(59*span,18*span,11*span),(10*span,0,0))

scene.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
