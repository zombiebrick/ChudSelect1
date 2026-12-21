"""Expand both outfits in Ben_19_Lean.blend, retaining the rig and face."""
import bpy as b, sys
from pathlib import Path
from math import exp, sin, cos, radians
from mathutils import Vector as V
here=Path(__file__).resolve().parent
root=here.parents[2]
docs=root/'Docs/Champions/burger/Previews'
scene=b.context.scene
rig=b.data.objects['BenRig']
base,alt=[b.data.objects[k] for k in ('BenEveryday','BenGlider')]
def smooth(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)
for o in (base,alt):
    keys=o.data.shape_keys.key_blocks
    for key in list(keys)[1:]:key.value=0
    big=keys['Feast']
    for v in o.data.vertices:
        p=big.data[v.index].co
        x,y,z=v.co
        group=o.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name
        if group in ('Body','Chest','Spine'):
            # Continuous barrel, with a rounded overhang and tapered shoulders.
            r=exp(-((z-1.415)/.405)**2)*smooth((2.06-z)/.28)
            p.x=x*(1+1.92*r)
            p.y=y*(1+(1.46 if y<0 else 2.06)*r)
            p.z=z-.055*r
        elif group.startswith(('Hip','Knee')):
            leg=smooth((z-.25)/.75)
            p.x*=1+.39*leg
            p.y*=1+.44*leg
        elif group.startswith(('Arm','Glove','Clavicle')):
            p.x+=(.205 if x>0 else -.205)*smooth((z-1.24)/.49)
    big.value=0
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_20_Banquet.blend'),copy=True)
rig.animation_data.action=b.data.actions['BEN_Idle']

scene.render.engine='CYCLES';scene.cycles.samples=5 if '--quick' in sys.argv else 10
scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
scene.render.resolution_percentage=60 if '--quick' in sys.argv else 100
scene.world=b.data.worlds.new('Softbox');scene.world.color=(.19,.205,.25)
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def light(p,e,size,c):
 b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=e;o.data.size=size;o.data.color=c
 o.rotation_euler=(V((0,0,1.32))-o.location).to_track_quat('-Z','Y').to_euler()
light((-3,-4,5),510,3.3,(1,.86,.75));light((4,-2,3),290,3,(.65,.81,1));light((1,2,4),470,2.4,(.8,.91,1))
b.ops.mesh.primitive_plane_add(size=200);floor=b.context.object
m=b.data.materials.new('Slate');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.043,.06,.087,1);floor.data.materials.append(m)
b.ops.object.camera_add();cam=scene.camera=b.context.object;cam.data.type='ORTHO'
def render(name,yaw=17,frameNo=1,width=800,height=1040,span=3.04,center=(0,-.06,1.32),elev=.205):
 scene.frame_set(frameNo);scene.render.resolution_x=width;scene.render.resolution_y=height
 cam.location=V(center)+V((sin(radians(yaw)),-cos(radians(yaw)),elev))*8
 cam.rotation_euler=(V(center)-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.ortho_scale=span;scene.render.filepath=str(docs/(name+'.png'));b.ops.render.render(write_still=True)
def show(coat):
 base.hide_render=coat;alt.hide_render=not coat


for o in (base,alt):
 show(o==alt)
 o.data.shape_keys.key_blocks["Feast"].value=1
 render('Banquet'+o.name,27,1,660,780,3.3)
 render('Profile'+o.name,89,1,660,780,3.3)
