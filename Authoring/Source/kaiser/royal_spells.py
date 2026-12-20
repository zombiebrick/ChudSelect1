"""Blender -b -noaudio 13-Warden.blend -P royal_spells.py. Pose keys are in spell ticks."""
from pathlib import Path
from math import *
from mathutils import Vector as V, Quaternion as Q, Matrix as M
import bpy, numpy as np, struct, json
root=Path(__file__).resolve().parent
scene=bpy.context.scene
rig=bpy.data.objects['Regalia']
bones=rig.data.bones
weapon=bpy.data.objects['Kingsbane']
steel=np.array([tuple(v.co) for v in weapon.data.vertices])
# Read only the skeleton header for the matching Unity joint order.
with (root/'RoyalWardenMotion.bytes').open('rb') as f:
    count,_=struct.unpack('<ii',f.read(8))
    names=[f.read(f.read(1)[0]).decode() for _ in range(count)]
assert set(names)==set(bones.keys())
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def rot(x=0,y=0,z=0):
    return Q(Z,radians(z))@Q(Y,radians(y))@Q(X,radians(x))
def curve(t,*keys):
    # Shape-preserving Hermite interpolation at authored extremes.
    def slope(i):
        a,b=keys[i:i+2]
        return (V(b[1:])-V(a[1:]))/(b[0]-a[0])
    def tangent(i):
        if i==0 or i==len(keys)-1:return V(keys[0][1:])*0
        return V([2*p*q/(p+q) if p*q>0 else 0 for p,q in zip(slope(i-1),slope(i))])
    for i,(a,b) in enumerate(zip(keys,keys[1:])):
        if t<=b[0]:
            h=b[0]-a[0];u=max(0,(t-a[0])/h)
            return V(a[1:]).lerp(V(b[1:]),u*u*(3-2*u))+h*u*(1-u)*((1-u)*tangent(i)-u*tangent(i+1))
    return V(keys[-1][1:])
def setpose(k,h,q):
    joints[k]=(V(h),q.normalized())
def attach(k,q=Q(),shift=V()):
    parent=bones[k].parent
    h,r=joints[parent.name]
    setpose(k,h+r@(bones[k].head_local-parent.head_local+shift),r@q)
def link(first,second,start,target,pole):
    a,b=[bones[k].tail_local-bones[k].head_local for k in (first,second)]
    ray=target-start
    d=ray.length
    assert d<a.length+b.length,(first,d,frame)
    ray.normalize()
    run=(d*d+a.length_squared-b.length_squared)/(2*d)
    middle=start+ray*run+(pole-ray*ray.dot(pole)).normalized()*sqrt(a.length_squared-run*run)
    setpose(first,start,a.rotation_difference(middle-start))
    setpose(second,middle,b.rotation_difference(target-middle))
    return middle
def socket(k):
    parent=bones[k].parent
    h,r=joints[parent.name]
    return h+r@(bones[k].head_local-parent.head_local)
def cast(t,ward):
    joints.clear()
    setpose('Root',V(),Q())
    if ward:
        # Knees gather, spine uncurls under the ascending head, then buckles AFTER contact.
        hips=curve(t,(0,0,0,1.697),(5,.118,.076,1.55),(14,-.044,-.028,1.734),
                   (20,-.08,-.04,1.488),(23,-.107,.074,1.329),(29,-.065,.043,1.495),
                   (36,.062,.017,1.683),(42,0,0,1.697))
        pitch,twist,nod=curve(t,(0,6,-6,1),(5,14,-15,6),(14,-7,9,-17),(17,-3,11,-13),
                       (22,29,3,27),(27,16,4,6),(34,3,-12,-8),(42,6,-6,1))
        lead=curve(t,(0,-.672,-.73,1.711),(5,-.61,-.959,1.77),(11,-.295,-1.125,2.633),
                   (15,-.139,-.952,3.217),(17,-.106,-.929,3.14),(20,-.1,-.955,2.45),
                   (23,-.1,-.955,2.247),(26,-.1,-.955,2.35),(31,-.214,-1.03,2.752),
                   (37,-.613,-1,2.154),(42,-.672,-.73,1.711))
        elevation,azimuth,slide,gap=curve(t,(0,-19,-5,0,1.17),(5,4,-19,.09,1.09),
            (10,52,-12,.44,.78),(15,99,1,.634,.77),(20,90,0,.63,.68),
            (26,90,0,.53,.62),(31,76,-8,.35,.75),(38,-9,-9,.053,1.11),(42,-19,-5,0,1.17))
        reach,openhand=0,0
        loose=V()
        flare,extend=curve(t,(0,0,0),(7,6,.11),(15,-13,.19),(22,19,.235),(29,13,.168),(42,0,0))
    else:
        # Free hand arcs out, claws open, forearm supinates to gather and pulls into the sternum.
        hips=curve(t,(0,0,0,1.697),(7,-.142,.045,1.539),(16,.156,-.128,1.568),
                   (22,.157,-.097,1.515),(29,-.062,.089,1.721),(35,-.019,.034,1.633),(39,0,0,1.697))
        pitch,twist,nod=curve(t,(0,6,-6,1),(6,17,16,7),(15,19,-31,0),(22,23,-32,4),
                   (29,-9,18,-18),(34,2,4,-6),(39,6,-6,1))
        lead=curve(t,(0,-.672,-.73,1.711),(7,-.887,-.956,1.752),(16,-1.08,-1.04,1.84),
                   (23,-1.076,-1.01,1.796),(29,-.91,-.941,1.99),(34,-.786,-.943,1.859),(39,-.672,-.73,1.711))
        elevation,azimuth,slide,gap=curve(t,(0,-19,-5,0,1.17),(7,-5,-5,.12,1.13),
            (16,6,-21,.37,1.09),(23,2,-22,.37,1.09),(30,-16,1,.096,1.12),(39,-19,-5,0,1.17))
        loose=curve(t,(0,.43,-.82,2.1),(7,.97,-.82,2.31),(16,.66,-1.786,2.655),
                    (21,.478,-1.836,2.718),(28,.139,-.717,2.553),(31,.172,-.651,2.562),
                    (35,.652,-.864,2.175),(39,.43,-.82,2.1))
        reach,openhand=curve(t,(0,0,0),(4,.56,.38),(8,1,.668),(15,1,1),(21,1,.93),
                        (26,1,.04),(30,1,.05),(34,.73,.44),(39,0,0))
        flare,extend=curve(t,(0,0,0),(7,13,.132),(17,-11,.205),(23,-8,.184),(29,12,.093),(39,0,0))
    setpose('Body',hips,rot(0,hips.x*16,twist*.31))
    attach('Spine',rot(.45*pitch,0,.31*twist))
    attach('Chest',rot(.55*pitch,-hips.x*28,.38*twist))
    attach('Neck',rot(-.51*pitch,0,-.33*twist))
    attach('Helm',rot(-.49*pitch+nod,3*openhand,-.59*twist))
    attach('Gaze');attach('Eclipse');attach('Visor')
    for j,key in enumerate(('Cape','CapeMid','CapeEnd')):
        attach(key,rot((-.76*pitch if not j else 0)+flare*.55,0,-twist*.23))
    for j,key in enumerate(('Tabard','TabardMid','TabardEnd')):
        attach(key,rot((hips.z-1.72)*(44 if not j else 7)))
    for side in (-1,1):
        s=str(side)
        foot=V((side*.39,-side*.144,.18))
        link('Hip'+s,'Knee'+s,socket('Hip'+s),foot,V((side*.27,-1,0)))
        setpose('Foot'+s,foot,rot(0,0,side*12))
        attach('Toe'+s)
        attach('Clavicle'+s,shift=V((-side*.27*extend,-extend,.041*openhand)))
        attach('Guard'+s,rot(flare*.42,side*flare*.55))
        attach('Infernal'+s);attach('Mantle'+s,rot(0,side*flare*.7))
    turn=rot(0,elevation-90,azimuth)
    axis=turn@Z
    floor=-float((steel@np.array(turn.to_matrix()[2])).min())
    if ward and 20<=t<=26:slide=lead.z-floor
    def limit(a,p):return a+(p-a).normalized()*min(1.202,(p-a).length)
    for i in range(12):
        if not reach:lead=limit(socket('Arm1'),lead-axis*gap)+axis*gap
        lead=limit(socket('Arm-1'),lead)
        lead.z=max(lead.z,floor+slide*axis.z)
    origin=lead-axis*slide
    setpose('Mace',origin,turn);attach('Bell');attach('Impact')
    for side in (-1,1):
        s=str(side)
        h=socket('Arm'+s)
        release=reach if side==1 else 0
        palm=lead if side<0 else limit(h,(lead-axis*gap).lerp(loose,release))
        pole=V((1.2*side,.49,-.86))
        elbow=link('Arm'+s,'Elbow'+s,h,palm,pole)
        back=(elbow-palm).normalized()
        across=back.cross(axis).normalized()
        hold=M((across,axis.cross(across),axis)).transposed().to_quaternion()
        outward=back.cross(Z).normalized()
        free=M((outward,back,outward.cross(back))).transposed().to_quaternion()@rot(0,openhand*41-13)
        setpose('Hand'+s,palm,hold.slerp(free,release))
        for j in range(5):
            key='Digit'+s+'_'+str(j)
            fan=openhand if side==1 else 0
            attach(key,rot((1.5-j)*9*fan,0,(36 if j<4 else -32)*fan))
            attach(key+'Tip',rot(0,0,(51 if j<4 else -24)*fan))
    return origin.z-floor

joints={}
raw=bytearray(struct.pack('<ii',count,2))
for name in names:raw+=bytes([len(name)])+name.encode()
report={}
for clip,duration in [('Gate',42),('Drain',39)]:
    act=bpy.data.actions.new('Spell_'+clip)
    act.use_fake_user=True
    rig.animation_data.action=act
    raw+=bytes([len(clip)])+clip.encode()+struct.pack('<i',duration+1)
    heights=[];previous={};angles=[];error=0;drift=0
    for frame in range(duration+1):
        heights.append(cast(frame,clip=='Gate'))
        if frame==20:contact=joints['Mace'][0].copy()
        if clip=='Gate' and 20<=frame<=26:drift=max(drift,(joints['Mace'][0]-contact).length)
        for name in names:
            head,q=joints[name]
            raw+=struct.pack('<7f',*head,q.x,q.y,q.z,q.w)
            if frame: angles.append((degrees(2*acos(min(1,abs(q.dot(previous[name]))))),name,frame))
            previous[name]=q.copy()
            joint=bones[name]
            world=M.Translation(head)@q.to_matrix().to_4x4()@joint.matrix_local.to_quaternion().to_matrix().to_4x4()
            pb=rig.pose.bones[name]
            parent=joint.parent
            if parent:
                ph,pq=joints[parent.name]
                rest=parent.matrix_local.to_quaternion()
                pw=M.Translation(ph)@(pq@rest).to_matrix().to_4x4()
                local=joint.convert_local_to_pose(world,joint.matrix_local,parent_matrix=pw,parent_matrix_local=parent.matrix_local,invert=True)
            else:local=joint.convert_local_to_pose(world,joint.matrix_local,invert=True)
            loc,orientation,_=local.decompose()
            if orientation.dot(pb.rotation_quaternion)<0:orientation.negate()
            pb.rotation_mode='QUATERNION';pb.rotation_quaternion=orientation;pb.location=loc
            for prop in ('location','rotation_quaternion'):pb.keyframe_insert(data_path=prop,frame=frame+1,group=name)
        scene.frame_set(frame+1)
        for k in names:error=max(error,(rig.pose.bones[k].head-joints[k][0]).length)
    print(clip,'floor',np.round(heights,3),'max rotation',sorted(angles,reverse=True)[:7],'error',error,'drift',drift,flush=True)
    report[clip]=dict(height=heights,maxAngle=max(angles),error=error,drift=drift)
    assert min(heights)>-.001 and error<.0001
    if clip=='Gate':assert max(heights[20:27])<.001 and drift<.001
scene.frame_start=1;scene.frame_end=43;scene.render.fps=60
rig.animation_data.action=bpy.data.actions['Spell_Gate']
scene.frame_set(21)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'RoyalSpells.blend'))
(root/'RoyalSpells.bytes').write_bytes(raw)
(root/'RoyalSpells.json').write_text(json.dumps(report,indent=2))


