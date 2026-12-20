"""Two-state gilt crystal rail for Crick's eight-beat C portrait. Blender 5.3."""
import bpy
from pathlib import Path
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
src=Path(__file__).resolve().parent
scene=bpy.context.scene
scene.world=bpy.data.worlds.new("Blue hour")
scene.world.color=(.11,.14,.22)
def material(name,color,m,rough,emit=0):
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    node=mat.node_tree.nodes.get('Principled BSDF')
    for name,value in [('Base Color',(*color,1)),('Metallic',m),('Roughness',rough),('Emission Color',(*color,1)),('Emission Strength',emit)]:node.inputs[name].default_value=value
    return mat
gold=material('Old gold',(.83,.41,.099),.81,.26,.12)
edge=material('Electrum',(.90,.63,.3),.78,.215,.18)
iron=material('Obsidian',(.015,.021,.034),.62,.35)
azure=material('Blue glass',(.014,.12,.24),.62,.22)
lit=material('Aurora',(.024,.52,1),.67,.165,1.68)
star=material('Starlight',(.59,.93,1),.24,.12,4.3)
def relief(name,poly,z,depth,paint,bevel=.01):
    k=len(poly)
    vs=[(x,y,h) for h in [z,z+depth] for x,y in poly]
    faces=[list(reversed(range(k))),list(range(k,k*2))]+[(i,(i+1)%k,(i+1)%k+k,i+k) for i in range(k)]
    geo=bpy.data.meshes.new(name);geo.from_pydata(vs,[],faces);geo.update()
    assert not geo.validate()
    ob=bpy.data.objects.new(name,geo);scene.collection.objects.link(ob);geo.materials.append(paint)
    b=ob.modifiers.new('Chamfer','BEVEL');b.width=bevel;b.segments=2
def gem(x,y,z,w,h,mat):
    relief('Lozenge',[(x,y-h),(x+w,y),(x,y+h),(x-w,y)],z,.045,mat,.014)
def stem(x,z,w,h,mat):
    relief('Stem',[(x-w,-h),(x+w,-h),(x+w,h),(x-w,h)],z,.032,mat)
for on,x in enumerate([-.3125,.3125]):
    stem(x,0,.137,4.415,iron)
    stem(x,.04,.102,4.08,azure if not on else lit)
    stem(x,.078,.052,4.08,iron if not on else star)
    for s in [-1,1]:
        stem(x+s*.141,.04,.025,4.11,gold)
        for t in [-1,1]:
            poly=[(x+s*a,t*b)for a,b in [(.089,3.83),(.255,4.58),(.102,4.395),(.059,4.20)]]
            relief("Pinion",poly if s*t>0 else poly[::-1],.10,.055,edge,.018)
        gem(x,s*4.31,.105,.207,.588,gold)
        gem(x,s*4.31,.155,.153,.451,iron)
        gem(x,s*4.31,.205,.11,.316,edge)
        gem(x,s*4.31,.258,.066,.192,lit if on else azure)
    for i in range(-4,5):
        gem(x,i,.14,.182,.127,iron)
        gem(x,i,.19,.16,.095,gold)
    for i in range(-4,4):
        gem(x,i+.5,.101,.241,.386,gold)
        gem(x,i+.5,.148,.206,.314,iron)
        gem(x,i+.5,.201,.146,.275,lit if on else azure)
        gem(x,i+.5,.253,.068,.168,star if on else edge)
for x,y,z,w,power,color in [(-3,2,4,6,445,(1,.81,.56)),(3,-2,3,4,274,(.54,.83,1))]:
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    obj=bpy.context.object;obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
    obj.data.shape='RECTANGLE';obj.data.size=w;obj.data.size_y=10;obj.data.energy=power;obj.data.color=color
bpy.ops.object.camera_add(location=(0,0,8))
scene.camera=bpy.context.object
scene.camera.data.type='ORTHO';scene.camera.data.ortho_scale=10
scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.max_bounces=2
scene.render.film_transparent=True;scene.render.resolution_percentage=100
scene.render.resolution_x=256;scene.render.resolution_y=2048
scene.render.filepath=str(src/'Refined/MogReliquary.png')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'MogReliquary.blend'))
bpy.ops.render.render(write_still=True)
print('Checked',len(scene.objects),'objects')
