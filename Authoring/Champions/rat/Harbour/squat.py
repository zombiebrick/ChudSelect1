"""Two-foot stance proof on the groomed model. Unity drives the final IK live."""
import bpy
from math import radians,cos,sin,sqrt
from mathutils import Vector,Quaternion,Matrix
from pathlib import Path
out=Path(__file__).resolve().parent
scene=bpy.context.scene
rig=bpy.data.objects['Rig']
rig.animation_data_clear()
bones=rig.pose.bones
for b in bones:
    b.matrix_basis=Matrix.Identity(4)
    b.rotation_mode='QUATERNION'
cam=scene.camera
look=Vector((0,0,1.27))
cam.location=look+Vector((4,-2.8,1.1))
cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=3.55
scene.render.resolution_x=416
scene.render.resolution_y=368
scene.render.resolution_percentage=100
scene.cycles.samples=4
scene.render.image_settings.color_mode='RGB'
scene.render.image_settings.color_depth='8'
def rot(deg):return Quaternion((1,0,0),radians(deg))
def update():bpy.context.view_layer.update()
def pose(b,q):
    basis=b.bone.matrix_local.to_quaternion()
    b.rotation_quaternion=basis.inverted()@q@basis
for frame,u in ((1,0),(7,.5),(13,1),(23,1),(29,.5),(35,0)):
    scene.frame_set(frame)
    body=bones['Body']
    pitch=-63.3+19*u
    pose(body,rot(pitch))
    body.location=body.bone.matrix_local.to_3x3().inverted()@Vector((0,.08+.095*u,.604-.388*u))
    pose(bones['Head'],rot(-.9*pitch))
    pose(bones['RatTail0'],rot(-pitch))
    update()
    for side,s in [('L',-1),('R',1)]:
        for rear in [True,False]:
            label=('Rear' if rear else 'Fore')+side
            upper,shin,paw=[bones[label+x] for x in ('','Shin','Paw')]
            a=upper.head.copy()
            ab=shin.bone.head_local-upper.bone.head_local
            bc=paw.bone.head_local-shin.bone.head_local
            goal=Vector((s*(.375+.065*u),.32+.061*u,.105)) if rear else a+Vector((s*(.22-.04*u),-.12-.19*u,-.8+.18*u))
            pole=Vector((0,-1,0)) if rear else Vector((s*.3,1,0))
            axis=(goal-a).normalized()
            d=min((goal-a).length,ab.length+bc.length-.001)
            along=(ab.length_squared+d*d-bc.length_squared)/(2*d)
            elbow=axis*along+(pole-pole.project(axis)).normalized()*sqrt(max(0,ab.length_squared-along*along))
            pose(upper,rot(-pitch)@ab.rotation_difference(elbow))
            pose(shin,ab.rotation_difference(elbow).inverted()@bc.rotation_difference(axis*d-elbow))
            pose(paw,bc.rotation_difference(axis*d-elbow).inverted()@rot(0 if rear else 74))
            update()
            if rear:assert (paw.head-goal).length<.012,(paw.head,goal)
    for b in bones:
        if b.name in ('Body','Head','RatTail0') or b.name.startswith(('Fore','Rear')):
            for prop in ('location','rotation_quaternion'):b.keyframe_insert(prop,frame=frame,group=b.name)
    if frame in (1,7,13):
        scene.render.filepath=str(out/('Squat%02d.png'%frame))
        bpy.ops.render.render(write_still=True)
scene.frame_start=1
scene.frame_end=35
scene.render.fps=60
scene.frame_set(13)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'UprightCrouch.blend'),copy=True,compress=True)
