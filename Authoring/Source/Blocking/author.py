"""Cinematic strikes. Run Blender -b --factory-startup -P Authoring/Source/Blocking/author.py"""
import bpy as b, struct, json, math, sys
from pathlib import Path
from mathutils import Quaternion, Vector, Euler
from math import radians, sin, pi, atan2, acos, hypot
root=Path(__file__).resolve().parent
source=root.parent
b.context.preferences.filepaths.save_version=0
def turn(x,y=0,z=0):
    return Euler(tuple(map(radians,(x,y,z)))).to_quaternion()
def pose(name,q,dz=0):
    p=bones[name]
    basis=p.bone.matrix_local.to_quaternion()
    local=basis.inverted() @ q @ basis
    if p.rotation_quaternion.dot(local)<0:local.negate()
    p.rotation_mode='QUATERNION'
    p.rotation_quaternion=local
    p.keyframe_insert(data_path='rotation_quaternion',frame=f,group=name)
    if name in ('Body','Hip1','Hip-1'):
        p.location=basis.inverted() @ Vector((0,0,dz))
        p.keyframe_insert(data_path='location',frame=f,group=name)
    if name not in order:order.append(name)
def world(name,q):
    parent=bones[name].parent
    delta=parent.matrix.to_quaternion() @ parent.bone.matrix_local.to_quaternion().inverted()
    pose(name,delta.inverted() @ q)
def sample(keys):
    for a,c in zip(keys,keys[1:]):
        if f<=c[0]:
            u=(f-a[0])/(c[0]-a[0])
            if a[0] not in (32,38):u=u*u*(3-2*u)
            return [x+(y-x)*u for x,y in zip(a[1:],c[1:])]
def rat():
    # Fold into the haunches, spring jaws-first, chatter against the edge, recoil.
    pitch,lift,look,jaw,arm,ear,tw=sample([
        (0,-61,.59,0,4,1,0,0),(13,-44,.28,6,8,32,15,8),
        (25,-58,.37,-18,32,42,-17,13),(32,-46,.46,-23,48,-15,-34,7),
        (38,-24,.42,-17,57,-47,-50,3),(43,-18,.32,-5,22,-41,-49,0),
        (47,-24,.37,-10,29,-22,-26,-5),(55,-22,.34,-2,19,-31,-33,6),
        (68,-19,.32,-5,21,-35,-42,-4),(74,-21,.35,-8,32,-30,-45,-7),
        (83,-72,.57,-30,47,46,-9,-13),(95,-46,.35,9,9,11,24,5),
        (108,-61,.59,0,4,1,0,0)])
    pose('Body',turn(pitch,0,tw),lift)
    pose('Head',turn(look-pitch,tw*.4,-tw*.8))
    pose('Jaw',turn(jaw))
    snarl=b.data.objects['Daniel'].data.shape_keys.key_blocks['Snarl']
    snarl.value=min(1,max(0,(jaw-6)/32))
    snarl.keyframe_insert(data_path='value',frame=f)
    pose('Muzzle',turn(-jaw*.13))
    for k,s in [('L',-1),('R',1)]:
        pose('Ear'+k,turn(ear,s*ear*.42))
        pose('Whiskers'+k,turn(jaw*.15,0,s*jaw*.38))
        pose('Fore'+k,turn(arm-pitch+tw*s, -s*22))
        pose('Fore'+k+'Shin',turn(-20+arm*.22))
        pose('Fore'+k+'Paw',turn(36-arm*.66,0,s*18))
        # Counter-rotate the hind chain through the spring.
        hip=.74+lift+.707*sin(radians(pitch))
        a=hypot(.318,.312)
        c=hypot(.424,.323)
        leg=max(.14,hip-.105)
        bend=acos(max(-1,min(1,(a*a+leg*leg-c*c)/(2*a*leg))))
        ankle=acos(max(-1,min(1,(c*c+leg*leg-a*a)/(2*c*leg))))
        pose('Rear'+k,turn(45.55-pitch-math.degrees(bend)))
        pose('Rear'+k+'Shin',turn(math.degrees(bend+ankle)-98.25))
        pose('Rear'+k+'Paw',turn(52.7-math.degrees(ankle)))
def bake(label):
    data=bytearray(struct.pack('<ii',109,len(order)))
    for name in order:data+=bytes([len(name)])+name.encode()
    points=[]
    for i in range(109):
        scene.frame_set(i)
        body=bones['Body']
        data+=struct.pack('<f',body.head.z-body.bone.head_local.z)
        for name in order:
            p=bones[name]
            q=p.matrix.to_quaternion() @ p.bone.matrix_local.to_quaternion().inverted()
            assert abs(q.magnitude-1)<.001
            data+=struct.pack('<4f',q.x,q.y,q.z,q.w)
        p=bones['SocketMouth' if label=='Gnash' else 'Mace']
        points.append(list(p.head))
    assert (Vector(points[29])-Vector(points[43])).length>.14
    (root/(label+'.bytes')).write_bytes(data)
    (root/(label+'.json')).write_text(json.dumps(dict(joints=order,trajectory=points)))
for label in ('Gnash',):
    bite=label=='Gnash'
    if '--rebake' in sys.argv:
        b.ops.wm.open_mainfile(filepath=str(root/(label+'.blend')))
        scene=b.context.scene
        rig=next(o for o in scene.objects if o.type=='ARMATURE')
        bones=rig.pose.bones
        order=json.loads((root/(label+'.json')).read_text())['joints']
        assert scene.frame_end==108 and scene.render.fps==60
        bake(label)
        continue
    b.ops.wm.open_mainfile(filepath=str(source/('Daniel21.blend' if bite else 'kaiser/03-Warden.blend')))
    scene=b.context.scene
    rig=next(o for o in scene.objects if o.type=='ARMATURE')
    rig.animation_data_clear()
    bones=rig.pose.bones
    for p in bones:p.matrix_basis.identity()
    scene.frame_start=0;scene.frame_end=108;scene.render.fps=60;scene.render.fps_base=1
    order=[]
    for f in range(109):
        rat()
    rig.animation_data.action.name='Block_'+label
    scene.timeline_markers.new('Contact',frame=43)
    scene.timeline_markers.new('Rebound',frame=74)
    scene.frame_set(43)
    b.ops.wm.save_as_mainfile(filepath=str(root/(label+'.blend')))
    bake(label)



