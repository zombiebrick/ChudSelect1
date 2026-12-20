from pathlib import Path
import bpy as b,sys
from math import cos,sin,pi
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from studio import studio,render,out
s=b.context.scene
rig=next(o for o in s.objects if o.type=='ARMATURE')
studio()
s.render.engine='BLENDER_WORKBENCH'
s.display.render_aa='8'
sh=s.display.shading;sh.light='STUDIO';sh.color_type='VERTEX'
sh.show_cavity=True;sh.cavity_type='WORLD';sh.show_shadows=True
sh.show_specular_highlight=True
s.view_settings.view_transform='Standard'
s.view_settings.look='None'
s.world.color=(.055,.064,.084)
floor=next(o for o in s.objects if o.name=='Plane')
floor.hide_render=False
s.view_settings.exposure=.85
s.display.shadow_shift=.11
sh.show_object_outline=False
s.display.light_direction=(.27,.45,.82)
sh.show_cavity=True
sh.curvature_ridge_factor=1.2
frames=root/'Film';frames.mkdir(exist_ok=True)
s.render.resolution_x=864;s.render.resolution_y=720
from mathutils import Vector
n=0
for clip,length,count in [('Walk',38,38),('Fault',40,48),('Crown',46,36),('Masked',90,16),('Unhelm',46,36)]:
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 for i in range(count):
  f=i*length/count
  s.frame_set(int(f)+1,subframe=f%1)
  d=i/count
  yaw=(.47-d*.89 if clip=='Walk' else -1.05 if clip=='Fault' else .25)
  target=Vector((-.18,-.708 if clip=='Fault' else 0,2.886 if clip=='Fault' else 2.106))
  offset=Vector((sin(yaw)*10,-cos(yaw)*10,1.2))
  s.camera.location=target+offset;s.camera.rotation_euler=(-offset).to_track_quat('-Z','Y').to_euler()
  s.camera.data.ortho_scale=7.93 if clip=='Fault' else 5.82
  s.render.filepath=str(frames/('%04d.png'%n))
  b.ops.render.render(write_still=True);n+=1

