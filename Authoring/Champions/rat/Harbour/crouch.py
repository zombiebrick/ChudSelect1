"""Low four-paw gait proof. Run against Flow.blend in background."""
import bpy
from pathlib import Path
from math import sin,cos,tau
from mathutils import Vector
out=Path(__file__).resolve().parent
scene=bpy.context.scene
rig=bpy.data.objects['Rig']
def smooth(a,b,x):return a+(b-a)*x*x*(3-2*x)
source=(out.parent/'stride.py').read_text().split('scene.render.fps=')[0]
source=source.replace('Study_Daniel_Flow','Daniel_CrouchWalk').replace('stance=.38','stance=.36*2/2.04')
source=source.replace('.48','.72').replace('.24-.72','.36-.72').replace('(.185 if rear else .15)', '.113')
exec(source)
scene.render.fps=60
scene.frame_start=1
scene.frame_end=22
for i in range(23):
    t=i/22
    p=tau*t
    hip=-.073-.014*sin(2*p)
    chest=-.092-.014*sin(2*p-.48)
    key('Spine0',.014*sin(p),dz=hip)
    key('Spine1',.025*sin(2*p),dz=(chest-hip)*.45)
    key('Spine2',.023*sin(2*p),dz=(chest-hip)*.55)
    key('Head',.042+.023*sin(2*p),0,.036*sin(p),-.063,chest*.73)
    for s,side in ((-1,'L'),(1,'R')):
        key('Ear'+side,-.45+.061*cos(p*2+s*.24),s*.075,.028*sin(p))
        phase=t+(.5 if s<0 else 0)
        leg('Fore'+side,phase%1,chest,False)
        leg('Rear'+side,(phase+.5)%1,hip,True)
scene.frame_set(1)
cam=scene.camera
look=Vector((0,0,.78))
cam.location=look+Vector((5,-2.5,1.5))
cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=4.12
scene.render.resolution_x=512
scene.render.resolution_y=284
scene.render.resolution_percentage=100
scene.cycles.samples=3
scene.render.image_settings.color_mode='RGB'
scene.render.image_settings.color_depth='8'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CrouchStudy.blend'),copy=True,compress=True)
for i in range(1,23):
    scene.frame_set(i)
    scene.render.filepath=str(out/('Creep%02d.png'%i))
    bpy.ops.render.render(write_still=True)
