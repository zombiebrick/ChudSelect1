import bpy as b
from mathutils import Vector
from pathlib import Path
from math import pi
s=b.context.scene
data=b.data.cameras.new('Gills')
camera=b.data.objects.new('Gills',data)
s.collection.objects.link(camera)
s.camera=camera
data.type='ORTHO'
s.render.engine='BLENDER_WORKBENCH'
sh=s.display.shading
sh.color_type='MATERIAL';sh.show_cavity=True;sh.cavity_type='BOTH'
sh.curvature_ridge_factor=1.41;sh.curvature_valley_factor=1.42
sh.show_shadows=True
s.render.resolution_x=1024;s.render.resolution_y=576;s.render.resolution_percentage=100
here=Path(__file__).resolve().parent
items=[o for o in s.objects if o.type=='MESH']
with b.data.libraries.load(str(here.parent/'Claw'/'Claw.blend')) as (src,dst):
 dst.objects=[o for o in src.objects if o=='Chuddle Pincer']
claw=dst.objects[0];s.collection.objects.link(claw)
claw.rotation_euler.z=pi
for title,focus,width,tint in [('Carapace',13,35,(.054,.15,.084)),('Gill',6,18,(.33,.029,.025)),('Audit',13,36,(.35,.026,.013))]:
 for o in items:
  material=o.data.materials[0].name
  o.hide_render=(o.location.x!=0 or (material!='Spur' if title=='Audit' else material!='Slough' if title=='Carapace' else material in ('Spur','Slough')))
 claw.data.materials[0].diffuse_color=(*tint,1)
 camera.location=(focus+14,50,13)
 camera.rotation_euler=(Vector((focus,0,0))-camera.location).to_track_quat('-Z','Y').to_euler()
 data.ortho_scale=width
 s.render.filepath='//'+title+'.png'
 b.ops.render.render(write_still=True)
