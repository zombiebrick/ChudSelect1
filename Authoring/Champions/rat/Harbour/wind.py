"""Static pose, animated free tips only. Reproduce CoatPosition in Blender."""
import bpy,numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin,cos,tau
out=Path(__file__).resolve().parent/'Wind'
out.mkdir(exist_ok=True)
scene=bpy.context.scene
scene.frame_set(1)
dan=bpy.data.objects['Daniel']
evaluated=dan.evaluated_get(bpy.context.evaluated_depsgraph_get())
mesh=bpy.data.meshes.new_from_object(evaluated)
pelt=bpy.data.objects.new('Wind proof',mesh)
scene.collection.objects.link(pelt)
pelt.matrix_world=dan.matrix_world.copy()
dan.hide_render=True
base=np.empty(len(mesh.vertices)*3,dtype=np.float32)
mesh.vertices.foreach_get('co',base)
base=base.reshape((-1,3))
world=base+np.array(pelt.matrix_world.translation)
tip=np.zeros(len(base))
paint=mesh.color_attributes['Color'].data
for l in mesh.loops: tip[l.vertex_index]=1-paint[l.index].color[3]
assert (tip>.1).sum()>24000
cam=scene.camera
cam.location=(2.45,1.62,2.1)
cam.rotation_euler=(Vector((0,-.27,1.13))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=2.34
scene.render.resolution_x=512
scene.render.resolution_y=300
scene.cycles.samples=3
scene.cycles.seed=13
scene.render.image_settings.color_mode='RGB'
scene.render.image_settings.color_depth='8'
maxd=0
for i in range(40):
    t=i*tau/40
    gust=.77+.34*sin(t)+.21*sin(3*t+.7)
    flow=np.array([gust,.13*sin(2*t),.42*sin(2*t-.3)])
    # Match Gust.shader using Blender Z as up and Y as game Z.
    seconds=t/2.51
    phase=world@np.array([12.4,-8.2,18.5])-5.8*seconds
    flutter=np.sin(phase*2.12+world[:,1]*12+seconds*2.3)
    current=np.sin(t-8.3*world[:,0])+.42*np.sin(phase)
    bend=np.zeros_like(world)+flow*.006
    bend[:,0]+=.007*current+.005*flutter
    bend[:,2]+=.001+.003*np.sin(phase+.6)+.002*flutter
    bend[:,1]+=.006*np.cos(phase*.71)+.004*flutter
    bend*=np.minimum(1,.021/np.sqrt(.00001+(bend*bend).sum(axis=1)))[:,None]
    delta=bend*tip[:,None]
    maxd=max(maxd,np.linalg.norm(delta,axis=1).max())
    assert np.all(delta[tip==0]==0)
    mesh.vertices.foreach_set('co',(base+delta).astype(np.float32).ravel())
    mesh.update()
    scene.render.filepath=str(out/('frame%02d.png'%(i+1)))
    bpy.ops.render.render(write_still=True)
print('Max displacement',maxd,'Pinned',(tip==0).sum(),'Tips',(tip>0).sum())
