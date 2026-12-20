from pathlib import Path
import bpy
from mathutils import Vector
root=Path(__file__).resolve().parents[3]
bpy.ops.wm.open_mainfile(filepath=str(root/'Authoring/Source/pickle/12-Hollow.blend'))
s=bpy.context.scene;s.render.threads_mode='FIXED';s.render.threads=2
s.render.resolution_x=520;s.render.resolution_y=404;s.cycles.samples=3
arm=bpy.data.objects['BriarRig']
cam=s.camera
for name,t,offset,height,size in [('Rest',40,.62,1.25,5.7),('Haul',9,.9,1.26,5.6),('Leap',15,.8,1.27,5.8),('Heave',34,0,2.57,7.7),('Heave',42,-1.2,1.23,5.9),('Heave',79,-1.2,1.24,6.1),('Heave',126,-1.2,1.23,5.9)]:
    arm.animation_data.action=bpy.data.actions['Burden '+name]
    s.frame_set(t)
    cam.location=(-8,-4 if name=='Rest' else -1,3)
    cam.rotation_euler=(Vector((0,offset,height))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=size
    s.render.filepath=str(root/'Docs/Champions/pickle/Previews'/('Burden'+name+str(t)+'.png'))
    bpy.ops.render.render(write_still=True)
