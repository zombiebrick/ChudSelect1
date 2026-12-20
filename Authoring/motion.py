"""Generate in-place body clips in a disposable copy of Daniel, then validate FBX."""
import bpy
from math import sin, cos, pi, radians
from mathutils import Euler, Matrix, Vector
from pathlib import Path
import shutil
import sys

here = Path(__file__).resolve().parent
stage = here / 'Build'
stage.mkdir(exist_ok=True)
fbx = stage / 'Motion.fbx'
scene = bpy.context.scene
rig = bpy.data.objects['Rig']
scene.render.fps = 50
scene.render.fps_base = 1
bones = rig.pose.bones
parents = {b.name: b.parent.name if b.parent else None for b in bones}
rig.animation_data_clear()
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
rig.animation_data_create()
for bone in bones:
    bone.matrix_basis = Matrix.Identity(4)
    bone.rotation_mode = 'QUATERNION'


def pose(name, pitch=0, roll=0, yaw=0, offset=(0, 0, 0)):
    # Author offsets in the rest model's coordinate system, independent of bone roll.
    b = bones[name]
    local = b.bone.matrix_local.to_quaternion()
    delta = Euler(tuple(map(radians, (pitch, roll, yaw)))).to_quaternion()
    b.rotation_quaternion = local.inverted() @ delta @ local
    b.location = local.inverted() @ Vector(offset)
    b.keyframe_insert(data_path='rotation_quaternion', frame=frame, group=name)
    b.keyframe_insert(data_path='location', frame=frame, group=name)


def pulse(t, center, radius):
    return .5 + .5*cos(pi*min(1, abs(t-center)/radius))


def idle(t):
    # Two breaths per loop. Fore and rear chains remain at bind pose.
    phase = 4*pi*t
    breath = sin(phase) + .12*sin(phase*2)
    sniff = pulse(t,.34,.04) + .78*pulse(t,.42,.035)
    glance = pulse(t,.365,.17) - .55*pulse(t,.78,.115)
    pose('Spine0', -.5*breath, offset=(0,0,.007*breath))
    pose('Spine1', -.8*breath)
    pose('Spine2', .7*breath)
    pose('Head', -1.6*sin(phase-.4)-2*sniff, -2*glance, 7*glance,
         (0,-.011*breath,.023*breath))
    pose('Muzzle', -.8*sniff)
    for side, sign in [('L', -1), ('R', 1)]:
        twitch = pulse(t, .63+.024*sign, .035)
        pose('Ear'+side, 2*breath + 13*twitch, sign*(4*sniff+8*twitch), sign*3*glance)
        pose('Whiskers'+side, 3*sniff, 0, sign*(4*sniff+breath))


def jump(t):
    crouch = pulse(t,.075,.075) + 1.3*pulse(t,.925,.075)
    spring = pulse(t,.21,.125)
    tuck = pulse(t,.5,.32)
    reach = pulse(t,.795,.135)
    rise = .06*spring - .09*crouch + .035*tuck
    pitch = -8*spring - 4*tuck + 8*reach
    pose('Spine0', pitch*.35, offset=(0,0,rise*.45))
    pose('Spine1', pitch*.3)
    pose('Spine2', pitch*.25)
    pose('Head', pitch*1.1 + 4*crouch, offset=(0,0,rise-.009*pitch))
    for side, sign in [('L', -1), ('R', 1)]:
        pose('Ear'+side, -16*spring - 8*tuck + 9*reach + 7*crouch, sign*6*tuck)
        # Counter-rotate shins to compress limbs without stretching the mesh.
        pose('Fore'+side, -23*spring + 32*tuck - 27*reach, sign*4*tuck)
        pose('Fore'+side+'Shin', -55*tuck + 8*reach)
        pose('Fore'+side+'Paw', 25*tuck + 14*spring + 22*reach)
        pose('Rear'+side, 30*spring - 39*tuck - 15*reach, -sign*6*tuck)
        pose('Rear'+side+'Shin', 68*tuck + 15*reach)
        pose('Rear'+side+'Paw', -47*spring - 18*tuck)


def sweep(t):
    # Coil pelvis into the tail side. Head and shoulders catch up a beat later.
    hips = pulse(t,.25,.25) - 1.2*pulse(t,.583,.333)
    chest = pulse(t,.333,.333) - 1.25*pulse(t,.667,.333)
    dip = pulse(t,.5,.5)
    pose('Spine0', 0,-9*hips, 10*hips, (.055*hips,0,-.05*dip))
    pose('Spine1', 3*dip, 6*hips, -15*hips)
    pose('Spine2', 0, 5*chest, -6*chest)
    pose('Head', 5*dip, 9*chest, -17*chest, (-.045*chest,0,-.08*dip))
    for side, sign in [('L', -1), ('R', 1)]:
        pose('Ear'+side, -10*dip, sign*4*dip, 8*hips)


clips = {'RAT_Idle': (idle, 200), 'RAT_Jump': (jump, 40), 'RAT_Sweep': (sweep, 12)}
for name, (animate, length) in clips.items():
    for bone in bones:
        bone.matrix_basis = Matrix.Identity(4)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for i in range(0, length+1, 2 if name == 'RAT_Idle' else 1):
        frame = i+1
        animate(i/length)

rig.animation_data.action = bpy.data.actions['RAT_Idle']
scene.frame_start, scene.frame_end = 1, 201
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(stage / 'Motion.blend'), copy=True)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'ARMATURE'},
    axis_forward='-Z', axis_up='Y', global_scale=1, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=False,
    add_leaf_bones=False, use_armature_deform_only=False, primary_bone_axis='Y',
    secondary_bone_axis='X', bake_anim=True, bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx))
scene = bpy.context.scene
rig = scene.objects['Rig']
bones = rig.pose.bones
assert len(scene.objects) == 1 and parents == {b.name: b.parent.name if b.parent else None for b in bones}
assert len(bpy.data.actions) == 3
for a in bpy.data.actions:
    name = a.name.split('|')[-1]
    first, last = map(round, a.frame_range)
    assert last-first == clips[name][1] and scene.render.fps == 50
    rig.animation_data.action = a
    static = ['Body'] + [f'RatTail{i}' for i in range(18)]
    if name != 'RAT_Jump':
        static += ['ForeLPaw','ForeRPaw','RearLPaw','RearRPaw']
    samples = []
    for f in range(first, last+1):
        scene.frame_set(f)
        for key in static:
            assert (bones[key].head - bones[key].bone.head_local).length < .0001, key
            assert bones[key].matrix_basis.to_quaternion().angle < .001, key
        samples.append(bones['SocketMouth'].head.copy())
    travel = max((v-samples[0]).length for v in samples)
    assert travel > .04 and (samples[0]-samples[-1]).length < .001
    print(a.name, (last-first)/50, 's, muzzle displacement', travel)
if '--publish' in sys.argv:
    destination = here.parent / 'Assets/ChudSelect/Art/Rat/Resources/Motion.fbx'
    destination.parent.mkdir(exist_ok=True, parents=True)
    shutil.copyfile(fbx, destination)
