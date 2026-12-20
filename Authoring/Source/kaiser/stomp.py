"""Build a non-looping 60 Hz practice action from the existing Warden, preserving Vigil."""
import bpy as b, json, numpy as np
from pathlib import Path
from math import radians, sin, cos, acos, atan2, hypot
from mathutils import Quaternion, Vector
root=Path(__file__).resolve().parent
assert Path(b.data.filepath).name=='03-Warden.blend'
scene=b.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
mesh=next(o for o in scene.objects if o.type=='MESH')
bones=rig.pose.bones
rig.animation_data.action.use_fake_user=True
rig.animation_data_clear()
for p in bones:p.matrix_basis.identity()
scene.render.fps=60
scene.frame_start=1
scene.frame_end=79
b.context.preferences.filepaths.save_version=0
mace=np.array([list(v.co) for v in mesh.data.vertices if any(mesh.vertex_groups[w.group].name=='Mace' for w in v.groups)])
origin=np.array(bones['Mace'].bone.head_local)
def rot(x=0,y=0,z=0):
    return Quaternion((0,0,1),radians(z)) @ Quaternion((0,1,0),radians(y)) @ Quaternion((1,0,0),radians(x))
def pose(name,q,offset=None):
    p=bones[name]
    basis=p.bone.matrix_local.to_quaternion()
    turn=basis.inverted() @ q @ basis
    if turn.dot(p.rotation_quaternion)<0:turn.negate()
    p.rotation_mode='QUATERNION'
    p.rotation_quaternion=turn
    p.keyframe_insert(data_path='rotation_quaternion',frame=f)
    if offset is not None:
        p.location=basis.inverted() @ Vector(offset)
        p.keyframe_insert(data_path='location',frame=f)
# frame, hip compression, boot lift, trunk, twist, upper arm, elbow, mace pitch, off arm, cloak
keys=[
 (1,0,0,0,0,0,0,0,0,0),
 (10,.09,0,12,10,-16,-12,16,20,-6),
 (24,.01,.24,-14,-12,-108,-32,-23,-46,-9),
 (31,.025,.31,-18,-17,-130,-23,-32,-54,-14),
 (36,.055,.16,-3,-6,-120,-16,-8,-39,-18),
 (39,.125,0,20,4,-92,-9,40,-10,-36),
 (42,.19,0,41,9,-59,-6,101,26,-51),
 (43,.20,0,44,10,-54,-5,110,30,-55),
 (48,.18,0,40,9,-59,-7,110,24,-60),
 (55,.16,0,36,7,-58,-8,110,21,-35),
 (65,.09,0,18,4,-41,-17,63,9,-13),
 (75,.01,0,-3,-2,-4,-3,-4,-3,-4),
 (79,0,0,0,0,0,0,0,0,0)]
def sample(f):
    for a,c in zip(keys,keys[1:]):
        if f<=c[0]:
            t=(f-a[0])/(c[0]-a[0])
            if a[0]<31 or a[0]>=43:t=t*t*(3-2*t)
            return np.array(a[1:])*(1-t)+np.array(c[1:])*t
def tip(q):
    return ((mace-origin)@np.array(q.to_matrix()).T)[:,2].min()+bones['Hand-1'].head.z
audit=[]
for f in range(1,80):
    d,h,pitch,tw,arm,elbow,angle,off,cape=sample(f)
    w=min(1,(f-1)/12,(79-f)/13)
    pose('Body',rot(pitch*.42,0,tw*.45),(0,0,-d))
    pose('Spine',rot(pitch*.58,0,tw*.55))
    pose('Helm',rot(-pitch*.73,0,-tw*.7))
    pose('Cape',rot(cape))
    pose('Hem',rot(-cape*.34))
    pose('Arm1',rot(off,22*w))
    pose('Elbow1',rot(-17*w))
    pose('Arm-1',rot(arm-pitch,-12*w))
    pose('Elbow-1',rot(elbow))
    for side in ['-1','1']:
        lift=h if side=='1' else 0
        advance=lift*.65
        span=.86-d-lift
        lean=atan2(advance,span)
        bend=acos(hypot(span,advance)/(2*hypot(.43,.06)))-atan2(.06,.43)
        pose('Hip'+side,Quaternion((1,0,0),-bend-lean),(0,0,-d))
        pose('Knee'+side,Quaternion((1,0,0),2*bend))
        pose('Foot'+side,Quaternion((1,0,0),lean-bend))
    b.context.view_layer.update()
    # Solve the actual lowest weighted spike against the floor, not the pivot.
    def weapon(a):return rot(0,19*w) @ rot(a)
    if 43<=f<=55:
        low,high=45,130
        for _ in range(19):
            mid=(low+high)/2
            if tip(weapon(mid))>.012:low=mid
            else:high=mid
        angle=low
    if f==55: release=angle
    if 55<f<65: angle+=(release-110)*(65-f)/10
    world=weapon(angle)
    parent=bones['Elbow-1']
    delta=parent.matrix.to_quaternion() @ parent.bone.matrix_local.to_quaternion().inverted()
    pose('Hand-1',delta.inverted() @ world)
    b.context.view_layer.update()
    audit.append([f,round(float(tip(world)),4),round(bones['Foot1'].head.z-bones['Foot1'].bone.head_local.z,4),round(bones['Foot-1'].head.z-bones['Foot-1'].bone.head_local.z,4)])
print('clearance',audit[38:45],min(a[1] for a in audit))
rig.animation_data.action.name='Warden_Stomp'
scene.timeline_markers.new('Boot plant',frame=39)
scene.timeline_markers.new('Impact',frame=43)
scene.frame_set(43)
(root/'Stomp.json').write_text(json.dumps(audit))
b.ops.wm.save_as_mainfile(filepath=str(root/'04-Stomp.blend'))
assert min(a[1] for a in audit)>=-.002 and max(abs(a[3]) for a in audit)<.007
assert abs(audit[42][1]-.012)<.002 and audit[30][2]>.29
b.ops.export_scene.fbx(filepath=str(root/'Stomp.fbx'),object_types={'ARMATURE'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
exec((root/'studio.py').read_text().split("if __name__")[0])
studio()
scene.cycles.samples=3
for f in [31,43,65]:
    scene.frame_set(f)
    render('Stomp'+str(f),560,448,6.8,(-.38,-.65,2.18),(-9,-4,1.6))


import sys
if '--movie' in sys.argv:
    scene.render.resolution_x=720
    scene.render.resolution_y=576
    scene.render.image_settings.media_type='VIDEO'
    scene.render.ffmpeg.format='MPEG4'
    scene.render.ffmpeg.codec='H264'
    scene.render.fps=30
    scene.render.filepath=str(out/'Stomp.mp4')
    b.ops.render.render(animation=True)

