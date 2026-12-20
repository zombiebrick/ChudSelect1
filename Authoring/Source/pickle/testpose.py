import bpy,numpy as np, math
from mathutils import Vector,Quaternion
bpy.ops.wm.open_mainfile(filepath='Authoring/Source/pickle/04-Broccosloan.blend')
o=bpy.data.objects['Broccosloan']
idx=np.array([v.index for v in o.data.vertices if any(g.group==o.vertex_groups['FloretCaster'].index for g in v.groups)])
s=bpy.context.scene
b=bpy.data.objects['BriarRig'].pose.bones['FloretCaster']
for i in range(0,240,4):
 s.frame_set(i)
 a=i*math.tau/240
 x,y,z=[math.radians(v) for v in [-14+10*math.sin(2*a-1.25),32+3*math.sin(a-.45),-50+5*math.sin(3*a)]]
 b.rotation_quaternion=Quaternion((1,0,0),x)@Quaternion((0,0,1),y)@Quaternion((0,-1,0),z)
 b.keyframe_insert('rotation_quaternion',frame=i)
 m=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
 v=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',v);v=v.reshape(-1,3)[idx]
 print(i,v[:,2].min(),v[:,2].max())
cam=s.camera;cam.location=(-2,-8,3.3);cam.rotation_euler=(Vector((-1.37,0,1.2))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=5.5
s.frame_set(20)
s.render.resolution_x=800;s.render.resolution_y=500
s.render.filepath=bpy.path.abspath('//../../../Docs/Champions/pickle/Previews/Pose.png')
bpy.ops.render.render(write_still=True)
