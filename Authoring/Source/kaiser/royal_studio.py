import bpy as b
from mathutils import Vector
from pathlib import Path
out=Path('Docs/Champions/kaiser/Previews').resolve()
def studio():
 s=b.context.scene
 s.world=b.data.worlds.new('Night')
 s.world.color=(.128,.15,.181)
 s.render.engine='CYCLES'
 s.cycles.samples=6
 s.cycles.use_denoising=True
 s.render.resolution_percentage=100
 s.render.image_settings.file_format='PNG'
 s.view_settings.look='AgX - Medium High Contrast'
 for pos,power,size,col in [((-3,-4,5),530,3,(1,.78,.59)),((4,-2,3),375,3,(.52,.72,1)),((2,2,4),605,2,(1,.51,.25)),((-3,2,2),310,2,(.31,.68,1))]:
  b.ops.object.light_add(type='AREA',location=pos)
  l=b.context.object
  l.data.energy=power;l.data.size=size;l.data.color=col
  l.rotation_euler=(Vector((0,0,1.65))-l.location).to_track_quat('-Z','Y').to_euler()
 b.ops.mesh.primitive_plane_add(size=550)
 floor=b.context.object
 mat=b.data.materials.new('Slate');mat.diffuse_color=(.018,.027,.047,1);mat.roughness=.52
 mat.use_nodes=True;mat.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.015,.022,.038,1);mat.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.76;floor.data.materials.append(mat)
 b.ops.object.camera_add()
 s.camera=b.context.object
 s.camera.data.type='ORTHO'
def render(name,w=600,h=600,size=4.35,target=(-.12,0,1.65),offset=(3,-10,1.6)):
 s=b.context.scene
 s.camera.location=Vector(target)+Vector(offset)
 s.camera.rotation_euler=(-Vector(offset)).to_track_quat('-Z','Y').to_euler()
 s.camera.data.ortho_scale=size
 s.render.resolution_x=w;s.render.resolution_y=h
 s.render.filepath=str(out/(name+'.png'))
 b.ops.render.render(write_still=True)
if __name__=='__main__':
 studio()
 render('OriginalFace',480,480,1.08,(0,-.2,2.25),(0,-10,0))

