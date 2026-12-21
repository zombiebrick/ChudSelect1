# Blender 5.3. From the project root run blender -b --factory-startup -P Authoring/ZombieBrick/Tab.py
import bpy, math, numpy as np
from pathlib import Path
source=Path('Authoring/Source/ZombieBrick').resolve()
build=Path('Authoring/Build/ZombieBrick/Tab').resolve()
build.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=6
s.cycles.use_denoising=False
s.render.film_transparent=True
s.render.resolution_x=s.render.resolution_y=256
s.render.resolution_percentage=100
s.render.image_settings.color_mode='RGBA'
s.view_settings.view_transform='Standard'
s.render.fps=16
s.frame_start=1
s.frame_end=16
s.render.filepath=str(build/'Tab')
bpy.ops.object.camera_add(location=(0,0,4))
s.camera=bpy.context.object
s.camera.data.type='ORTHO'
s.camera.data.ortho_scale=2
# Follow the folded corner of the printed tab on the material atlas.
m=bpy.data.meshes.new('Creased paper')
points=[(-.48,-.5),(.48,-.5),(.5,-.47),(.5,.373),(.37,.5),(-.48,.5),(-.5,.47),(-.5,-.46)]
m.from_pydata([(x,y,0) for x,y in points],[],[tuple(range(len(points)))])
uv=m.uv_layers.new()
for i,(x,y) in enumerate(points):
 uv.data[i].uv=(.875+.238*x,.375+.238*y)
o=bpy.data.objects.new('Tab',m)
s.collection.objects.link(o)
mat=bpy.data.materials.new('Pickle on paper')
mat.use_nodes=True
nt=mat.node_tree
tex=nt.nodes.new('ShaderNodeTexImage')
tex.image=bpy.data.images.load(str(source/'Atlas.png'))
tex.image.filepath='//Atlas.png'
em=nt.nodes.new('ShaderNodeEmission')
nt.links.new(tex.outputs[0],em.inputs[0])
nt.links.new(em.outputs[0],nt.nodes.get('Material Output').inputs[0])
m.materials.append(mat)
# rise, flip, overshoot, wobble, settle, kick up and fall away
poses=[(-.74,.24,-51,65),(-.43,.55,-33,43),(-.1,.98,-11,26),(.08,1.36,8,-11),(.17,1.26,14,-20),
 (.21,1.18,9,-14),(.18,1.21,0,1),(.14,1.26,-7,10),(.13,1.21,-9,13),(.15,1.16,-5,7),(.17,1.13,2,1),
 (.19,1.11,5,-4),(.23,1.14,7,-10),(.19,.96,1,-22),(-.12,.61,-17,-44),(-.54,.20,-42,-71)]
for i,(y,size,z,tilt) in enumerate(poses,1):
 o.location=(0,y,0)
 o.rotation_euler=(0,math.radians(tilt),math.radians(z))
 o.scale=(size*.9,size,size)
 for key in ['rotation_euler','location','scale']:o.keyframe_insert(data_path=key,frame=i)
s.frame_set(7)
bpy.ops.wm.save_as_mainfile(filepath=str(source/'Tab.blend'),relative_remap=False)
bpy.ops.render.render(animation=True)
grid=np.zeros((1024,1024,4),np.float32)
for i in range(16):
 img=bpy.data.images.load(str(build/f'Tab{i+1:04}.png'))
 tile=np.array(img.pixels[:],dtype=np.float32).reshape(256,256,4)
 bottom,left=(3-i//4)*256,(i%4)*256
 rows,cols=np.nonzero(tile[:,:,3]>.01)
 print(i+1,rows.min(),rows.max(),cols.min(),cols.max())
 assert rows.min()>3 and rows.max()<252 and cols.min()>3 and cols.max()<252
 grid[bottom:bottom+256,left:left+256]=tile
sheet=bpy.data.images.new('TabFlipbook',1024,1024,alpha=True,float_buffer=True)
sheet.colorspace_settings.name='Non-Color'
sheet.pixels.foreach_set(grid.ravel())
sheet.filepath_raw=str(build/'TabFlipbook.png')
sheet.file_format='PNG'
sheet.save()

