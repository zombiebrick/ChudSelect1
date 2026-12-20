import bpy as b,sys
from math import *
from mathutils import Vector as V, Matrix
from pathlib import Path
scene=b.context.scene
docs=Path(__file__).resolve().parents[3]/'Docs/Champions/burger/Previews'
rig=b.data.objects['BenRig']
rig.animation_data_clear()
other=rig.copy();other.data=rig.data.copy();scene.collection.objects.link(other)
coat=b.data.objects['BenGlider'];coat.parent=other;coat.modifiers[0].object=other;coat.hide_render=False;coat.hide_set(False)
rig.location.x=-.85;other.location.x=.85
for actor,angles in [(rig,{'Arm1':-93,'Glove1':-47,'Glove-1':12,'Arm-1':-10}),(other,{'Hip1':-44.72,'Hip-1':-44.72,'Knee1':86,'Knee-1':86,'Foot1':-41.28,'Foot-1':-41.28,'Body':21,'Head':-14})]:
 for q in actor.pose.bones:
  mat=q.bone.matrix_local.to_3x3()
  q.matrix_basis=(mat.inverted()@Matrix.Rotation(radians(angles.get(q.name,0)),3,'X')@mat).to_4x4()
b.context.view_layer.update()
other.location.z=.137-min(other.pose.bones[k].head.z for k in ['Foot1','Foot-1'])
rig.rotation_euler.z=-.45;other.rotation_euler.z=.52
# Orthographic turntable studio. No edits to the saved models after this point.
scene.render.engine='CYCLES';scene.cycles.samples=5 if '--quick' in sys.argv else 6
scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
scene.render.resolution_percentage=100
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

render('PoseCheck',0,1,980,750,4.05,elev=.16)


