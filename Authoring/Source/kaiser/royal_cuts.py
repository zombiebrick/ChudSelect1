from pathlib import Path
import bpy as b,sys
from math import cos,sin,pi
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from royal_studio import studio,render,out
s=b.context.scene
rig=next(o for o in s.objects if o.type=='ARMATURE')
studio()
s.render.engine='BLENDER_WORKBENCH'
s.display.render_aa='8'
sh=s.display.shading;sh.light='STUDIO';sh.color_type='VERTEX'
sh.show_cavity=True;sh.cavity_type='WORLD';sh.show_shadows=True
sh.show_specular_highlight=False
s.view_settings.view_transform='Standard'
s.view_settings.look='None'
s.world.color=(.055,.064,.084)
floor=next(o for o in s.objects if o.name=='Plane')
floor.hide_render=False
s.view_settings.exposure=.79
s.display.shadow_shift=.11
sh.show_object_outline=False
s.display.light_direction=(.27,.45,.82)
sh.show_cavity=True
sh.curvature_ridge_factor=1.2
frames=root/'RoyalCuts';frames.mkdir(exist_ok=True)
s.render.resolution_x=864;s.render.resolution_y=720
from mathutils import Vector
n=0

for clip in ('SweepL','SweepR'):
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 for i in range(25):
  s.frame_set(1+i)
  target=Vector((-.25,-.84,1.85))
  offset=Vector((3,-10,3.1))
  s.camera.location=target+offset;s.camera.rotation_euler=(-offset).to_track_quat('-Z','Y').to_euler()
  s.camera.data.ortho_scale=8.17
  s.render.filepath=str(frames/('%04d.png'%n))
  b.ops.render.render(write_still=True);n+=1
