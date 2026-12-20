"""Studio hero views with an eye-level soft bounce to open up the crown shadows."""
import bpy
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[3]
for label in ['Brocclk','Broccosloan']:
    big=label=='Brocclk'
    bpy.ops.wm.open_mainfile(filepath=str(root/('Authoring/Source/pickle/06-'+label+'.blend')))
    s=bpy.context.scene
    s.render.threads_mode='FIXED';s.render.threads=2
    s.frame_set(100 if big else 20)
    bpy.ops.object.light_add(type='AREA',location=(0,-3,1.28))
    fill=bpy.context.object
    fill.data.energy=86 if big else 30
    fill.data.size=2.4
    fill.data.color=(1,.92,.75)
    fill.rotation_euler=(Vector((0,0,1.75))-fill.location).to_track_quat('-Z','Y').to_euler()
    cam=s.camera
    if big:
        cam.location=(-2.25,-9,2.1)
        cam.rotation_euler=(Vector((0,-.3,1.31))-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale=3.98
    s.render.resolution_x=1050 if big else 1350
    s.render.resolution_y=900 if big else 845
    s.cycles.samples=12
    s.render.filepath=str(root/('Docs/Champions/pickle/Previews/'+label+'-beauty.png'))
    bpy.ops.render.render(write_still=True)
