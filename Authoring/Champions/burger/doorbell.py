"""Render Ben's weighted scalp, original face and curls from the current rig."""
import bpy as b,bmesh
from pathlib import Path
from mathutils import Vector as V
from math import radians,sin,cos
folder=Path(__file__).resolve().parents[3]/'Library'
scene=b.context.scene
obj=b.data.objects['BenEveryday']
for o in scene.objects:o.hide_render=o!=obj
obj.hide_set(False)
obj.modifiers.clear()
obj.shape_key_clear()
m=bmesh.new();m.from_mesh(obj.data)
weights=m.verts.layers.deform.active
head=obj.vertex_groups['Head'].index
bmesh.ops.delete(m,geom=[v for v in m.verts if v[weights].get(head,0)<.5],context='VERTS')
m.to_mesh(obj.data);m.free()
lo,hi=map(V,(obj.bound_box[0],obj.bound_box[6]))
center=(lo+hi)*.5
print('bounds',lo,hi,center)
scene.render.engine='CYCLES'
scene.cycles.samples=6;scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
scene.render.resolution_x=scene.render.resolution_y=352;scene.render.resolution_percentage=100
scene.world=b.data.worlds.new('Alley')
scene.world.color=(.095,.092,.086)
for p,w,c in [((-.52,-.72,.14),7,(1,.88,.7)),((.5,-.53,-.1),3,(.68,.83,1)),((-.42,.4,.58),10,(1,.72,.59)),((.33,.52,.14),6,(.72,.8,1))]:
    b.ops.object.light_add(type='AREA',location=center+V(p))
    o=b.context.object;o.rotation_euler=(center-o.location).to_track_quat('-Z','Y').to_euler()
    o.data.energy=w;o.data.size=.85;o.data.color=c
b.ops.object.camera_add()
cam=scene.camera=b.context.object
cam.data.lens=28
for i in range(11):
    u=min(1,i/7)
    yaw=radians(-8+u*5+max(0,i-7)*2)
    cam.location=center+V((sin(yaw),-cos(yaw),.025-.14*u))*(.60+.42*u)
    cam.data.lens=28+22*u
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(folder/('RingHead%d.png'%i))
    b.ops.render.render(write_still=True)
