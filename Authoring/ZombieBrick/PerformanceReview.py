# Render authored keys for silhouette and binding review independently of Unity.
import bpy as b
from pathlib import Path
from mathutils import Vector
b.ops.wm.open_mainfile(filepath=str(Path('Authoring/Source/ZombieBrick/Performance.blend').resolve()))
scene=b.context.scene
scene.render.resolution_x=scene.render.resolution_y=352
scene.render.resolution_percentage=100
scene.cycles.samples=3
dest=Path('Authoring/Build/ZombieBrick')
cam=scene.camera
cam.data.ortho_scale=2.82
for clip,frame,spent in [('Waiting',1,0),('Waiting',143,0),('Bashful',60,20),('Hide',22,15),('Inspect',24,10),('Adjust',36,5),('Preen',21,0),('Throw',5,10),('Nya',6,18),('Bound',7,11),('Tab',10,14),('Catastrophe',15,12),('Recall',10,20)]:
 scene.frame_set(scene.timeline_markers[clip].frame+frame)
 b.data.objects['Guts'].scale=(1 if spent==20 else .015,)*3
 for i in range(20):b.data.objects['Brick%02d'%i].hide_render=i<spent
 cam.location=(1.25 if clip!='Bound' else 6,-5,2.6)
 cam.rotation_euler=(Vector((0,0,1.14))-cam.location).to_track_quat('-Z','Y').to_euler()
 scene.render.filepath=str((dest/f'{clip}{frame}.png').resolve())
 b.ops.render.render(write_still=True)
