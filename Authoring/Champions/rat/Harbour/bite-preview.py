"""Compare the procedural muzzle and head offsets in the standalone groom file."""
import bpy
from mathutils import Vector, Quaternion
from math import radians
from pathlib import Path
out=Path(__file__).resolve().parent
scene=bpy.context.scene
rig=bpy.data.objects['Rig']
rig.animation_data_clear()
for b in rig.pose.bones: b.matrix_basis.identity()
cam=scene.camera
look=Vector((0,-.96,1.04))
cam.location=look+Vector((4,-1.55,.55))
cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=1.96
scene.render.resolution_x=460
scene.render.resolution_y=340
scene.render.resolution_percentage=100
scene.cycles.samples=4
scene.render.image_settings.color_mode='RGB'
scene.render.image_settings.color_depth='8'
def ramp(t,a,b):
    u=max(0,min(1,(t-a)/(b-a)))
    return u*u*(3-2*u)
for i in range(1,20):
    age=(i-1)/60
    t=age
    if i>=10: t=.15+.145*max(0,min(1,(age-.20)/.095))
    if i in (11,12,13):
        (out/('Snap%02d.png'%i)).write_bytes((out/'Snap10.png').read_bytes())
        continue
    stretch=ramp(t,.078,.12)*(1-ramp(t,.12,.15))
    squash=0 if i<10 else 1-ramp(t,.15,.222)
    muzzle=rig.pose.bones['Muzzle']
    head=rig.pose.bones['Head']
    chest=rig.pose.bones['Spine2']
    wide=ramp(t,0,.092)*(1-ramp(t,.113,.15))
    snap=ramp(t,.093,.15)*(1-ramp(t,.177,.293))
    pull=ramp(t,.169,.215)*(1-ramp(t,.215,.295))
    head.rotation_mode=muzzle.rotation_mode='QUATERNION'
    head.rotation_quaternion=Quaternion((1,0,0),radians(12*snap-8*wide-4*pull))
    muzzle.rotation_quaternion=Quaternion((1,0,0),radians(-1.4*wide+.65*snap-.45*pull))
    bpy.data.objects['Daniel'].data.shape_keys.key_blocks['Snarl'].value=ramp(t,0,.085)*(1-ramp(t,.119,.168))
    d=Vector((0,-(.155*snap-.059*wide-.042*pull),.055*wide-.081*snap))
    height=1+.054*stretch-.076*squash
    head.scale=(height**-.5,height,height**-.5)
    head.location=head.bone.matrix_local.to_3x3().inverted()@(d+Vector((0,-.055*stretch,-.027*squash)))
    chest.location=chest.bone.matrix_local.to_3x3().inverted()@(d*.51)
    scene.render.filepath=str(out/('Snap%02d.png'%i))
    bpy.ops.render.render(write_still=True)
