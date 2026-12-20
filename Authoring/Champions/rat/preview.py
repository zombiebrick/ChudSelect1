import bpy, sys, json
from pathlib import Path
from mathutils import Vector, Quaternion
from math import sin, cos, tau, radians
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parents[1]))
from nape import refine_nape,smooth
from groom import groom
stage=sys.argv[-1]
assert stage in ('base','study','flow')
scene=bpy.context.scene
obj=bpy.data.objects['Daniel']
rig=bpy.data.objects['Rig']
mesh=obj.data
refine_nape(obj)
groom(obj)
rig.animation_data.action=bpy.data.actions['RAT_Scurry']
scene.frame_set(1)
sys.path.insert(0,str(here))
if stage!='base':
    exec((here/'sculpt.py').read_text())
    cards=sculpt(stage=='flow')
    if stage=='flow':
        exec((here/'stride.py').read_text())
    else:
        rig.animation_data_clear()
        for side in 'LR':
            rig.pose.bones['Ear'+side].rotation_quaternion=Quaternion((1,0,0),-.32)
# EDIT
scene.render.engine = 'CYCLES'
scene.cycles.samples = 6
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 3
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.world = bpy.data.worlds.new("Studio")
scene.world.color = (.32, .36, .48)
target = Vector((0, 0, .72))
for location, energy, color in [
        ((-3, -4, 5), 550, (1, .81, .64)),
        ((2, 3, 4), 720, (.58, .79, 1)),
        ((4, -4, 3), 350, (1, .91, .8))]:
    bpy.ops.object.light_add(type='AREA', location=location)
    light = bpy.context.object
    light.rotation_euler = (target - light.location).to_track_quat('-Z', 'Y').to_euler()
    light.data.energy = energy
    light.data.size = 4
    light.data.color = color
floor = min((obj.matrix_world @ v.co).z for v in mesh.vertices)
bpy.ops.mesh.primitive_plane_add(size=100, location=(0, 0, floor - .01))
mat = bpy.data.materials.new('Slate')
mat.diffuse_color = (.048, .069, .102, 1)
bpy.context.object.data.materials.append(mat)
bpy.ops.object.camera_add(location=(6, -5, 3.25))
cam = scene.camera = bpy.context.object
cam=scene.camera=bpy.context.object
cam.data.type='ORTHO'
def render(tag,offset,target,width,w,h):
 cam.location=Vector(target)+Vector(offset)
 cam.rotation_euler=(-Vector(offset)).to_track_quat('-Z','Y').to_euler()
 cam.data.ortho_scale=width
 scene.render.resolution_x=w
 scene.render.resolution_y=h
 scene.render.filepath=str(here/(stage+'_'+tag+'.png'))
 bpy.ops.render.render(write_still=True)
render('face',(4,-5,2.5),(0,-.82,1.13),1.95,640,480)
render('side',(6,0,1),(0,-.19,.87),3.35,720,432)

if stage=='flow':
    bpy.ops.wm.save_as_mainfile(filepath=str(here/'Flow.blend'),copy=True)
    scene.cycles.samples=2
    scene.render.image_settings.color_mode='RGB'
    scene.render.image_settings.color_depth='8'
    for f in range(1,25):
        scene.frame_set(f)
        render('run%02d'%f,(6,-1.8,1.25),(0,-.1,.78),3.65,480,270)
