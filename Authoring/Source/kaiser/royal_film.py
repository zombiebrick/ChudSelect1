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
frames=root/'RoyalFilm';frames.mkdir(exist_ok=True)
s.render.resolution_x=864;s.render.resolution_y=720
from mathutils import Vector
n=0

for clip,length,count in [('Vigil',30,30),('ShoulderUp',32,32),('Walk',38,38),('Walk',38,38),('ShoulderDown',32,32),('Fault',40,54),('Fault',40,84),('Crown',46,46),('Masked',30,30)]:
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 for i in range(count):
  f=i*length/count
  s.frame_set(int(f)+1,subframe=f%1)
  t=i/count
  carry=(1 if clip=='Walk' else t if clip=='ShoulderUp' else 1-t if clip=='ShoulderDown' else 0)
  yaw=.17-.7*carry
  target=Vector((-.66+.56*carry,0,1.95+.39*carry));size=6.12+.51*carry+.66*sin(carry*pi)
  if clip=='Fault':
   yaw=1.36 if count==84 else -.69
   size=9.35
   target=Vector((-.31,-.775,3.025))
  offset=Vector((sin(yaw)*10,-cos(yaw)*10,1.56))
  s.camera.location=target+offset;s.camera.rotation_euler=(-offset).to_track_quat('-Z','Y').to_euler()
  s.camera.data.ortho_scale=size
  s.render.filepath=str(frames/('%04d.png'%n))
  b.ops.render.render(write_still=True);n+=1


