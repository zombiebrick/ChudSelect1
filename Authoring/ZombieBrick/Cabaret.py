"""Render the four-second Pickle Tab cameo from the project root using
blender -b -P Authoring/ZombieBrick/Cabaret.py -- [--test] [--read].
--read uses the editable Cabaret.blend instead of rebuilding its keys.
"""
import bpy as b
from pathlib import Path
from mathutils import Vector
from math import radians,pi,sin,cos
import sys,uuid,re,subprocess
src=Path('Authoring/Source/ZombieBrick').resolve()
target=Path('Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick')
read='--read' in sys.argv
test='--test' in sys.argv
rig=src/'ZombieBrick.blend'
if '--copy' in sys.argv: rig=Path('Library/CabaretRig.blend').resolve()
b.context.preferences.filepaths.save_version=0
b.ops.wm.open_mainfile(filepath=str(src/'Cabaret.blend' if read else rig))
s=b.context.scene
nodes=b.data.objects
def key(o,k,f,v):
    setattr(o,k,v)
    o.keyframe_insert(k,frame=f)
def rot(name,*keys):
    for f,x,y,z in keys:
        key(nodes[name],'rotation_euler',f,tuple(map(radians,(x,y,z))))
def puff(name,pos,dim,mat,bevel=.1):
    b.ops.mesh.primitive_cube_add(location=pos)
    obj=b.context.object
    obj.name=name
    obj.dimensions=dim
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.data.materials.append(mat)
    m=obj.modifiers.new('Padded seams','BEVEL')
    m.width=bevel
    m.segments=5
    for p in obj.data.polygons:p.use_smooth=True
    obj.parent=bed
    return obj
def cloth(name,color):
    mat=b.data.materials.new(name)
    mat.use_nodes=True
    sock=mat.node_tree.nodes.get('Principled BSDF').inputs
    sock['Base Color'].default_value=(*color,1)
    sock['Sheen Weight'].default_value=.33
    return mat
def heart(name,pos,r,mat):
    verts=[]
    faces=[]
    for j in range(13):
        a=(j-6)*pi/12
        for i in range(48):
            t=i*pi/24
            verts.append((r*cos(a)*sin(t)**3,r*.53*sin(a),r*cos(a)*(13*cos(t)-5*cos(2*t)-2*cos(3*t)-cos(4*t))/16))
            k=j*48+i
            l=j*48+(i+1)%48
            if j:faces.append((k,l,l-48,k-48))
    m=b.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    obj=b.data.objects.new(name,m)
    s.collection.objects.link(obj)
    obj.location=pos
    for p in m.polygons:p.use_smooth=True
    obj.data.materials.append(mat)
    return obj
if not read:
    s.render.engine='CYCLES'
    s.cycles.samples=22
    s.cycles.use_denoising=True
    s.render.use_persistent_data=True
    s.render.resolution_x=s.render.resolution_y=256
    s.render.resolution_percentage=100
    s.render.image_settings.color_mode='RGBA'
    s.render.image_settings.file_format='PNG'
    s.render.film_transparent=True
    s.render.fps=16
    s.frame_start=1
    s.frame_end=64
    s.timeline_markers.clear()
    for obj in nodes:
        if obj.animation_data:obj.animation_data_clear()
    cam=s.camera
    cam.data.type='ORTHO'
    cam.data.ortho_scale=2.95
    cam.location=(0,-6,2.3)
    cam.rotation_euler=(Vector((0,0,1.18))-cam.location).to_track_quat('-Z','Y').to_euler()
    for f,z in [(1,2.3),(32,2.3),(37,2.52),(41,2.3)]:
        key(cam,'location',f,(0,-6,z))
    for pos,color,power in [((1,-3,2.6),(1,.84,.86),140),((-1,2,3),(.92,.25,1),260)]:
        b.ops.object.light_add(type='AREA',location=pos)
        ob=b.context.object
        ob.data.energy=power
        ob.data.size=2.5
        ob.data.color=color
        ob.rotation_euler=(Vector((0,0,1))-ob.location).to_track_quat('-Z','Y').to_euler()
    rose=cloth('Raspberry velour',(.68,.02,.16))
    cream=cloth('Vanilla piping',(1,.54,.32))
    pink=cloth('Candy floss',(1,.19,.42))
    b.ops.object.empty_add()
    bed=b.context.object
    bed.name='Sugarplum chaise'
    puff('Chaise',(0,0,.32),(2.56,1.3,.38),rose,.18)
    puff('Piping',(0,0,.38),(2.58,1.31,.08),cream,.038)
    puff('Quilt',(0,0,.49),(2.61,1.34,.25),pink,.12)
    for i in range(-4,5):
        puff('Button',(.242*i,-.636,.255),(.073,.052,.073),cream,.025)
    for i,x in enumerate((-.89,.92)):
        o=heart('Bonbon',(x,.33,1.02-i*.16),.48-i*.1,rose)
        o.parent=bed
        o.rotation_euler=(radians(-8),radians(-19+i*35),0)
    for f,z in [(1,-4),(33,-4),(36,0)]:
        key(bed,'location',f,(0,0,z))
    for f,v in [(1,.0001),(33,.0001),(38,1),(41,.91),(44,1.04),(48,1)]:
        key(bed,'scale',f,(min(v,1) if f<=38 else 1,1,v))
    for n in 'Hip Chest Head ArmL ElbowL HandL ArmR ElbowR HandR LegL KneeL FootL LegR KneeR FootR Jaw EyeL EyeR LidL LidR EarL EarR Bangs Scarf Cape Heart Guts'.split():
        nodes[n].rotation_mode='YXZ'
        nodes[n].rotation_euler=(0,0,0)
    for f,name in [(1,'Step'),(9,'Switch'),(17,'Hop'),(26,'Paw!'),(33,'Flop'),(41,'Squash'),(49,'Vogue'),(55,'Kiss')]:
        s.timeline_markers.new(name,frame=f)
    for f,x,z,bank,turn in [(1,0,.61,0,0),(5,-.23,.82,-8,19),(9,-.12,.57,6,0),(13,.22,.81,9,-20),(17,.09,.56,-5,0),(21,0,.79,0,7),(25,0,.52,0,0),(28,.03,.69,-5,-8),(31,.03,.66,-6,-8),(33,.13,.55,9,-5),(37,.18,1.19,-36,5),(41,.29,.81,-84,0),(44,.27,1.07,-69,0),(49,.31,.94,-80,0),(56,.31,.98,-76,0),(64,.31,.94,-80,0)]:
        key(nodes['Hip'],'location',f,(x,0,z))
        rot('Hip',(f,0,bank,turn))
    rot('Chest',(1,5,4,0),(5,-8,-9,7),(9,11,6,0),(13,-7,10,-6),(17,12,0,0),(21,-8,0,0),(25,15,0,0),(28,4,-6,0),(33,12,8,0),(38,-7,-8,0),(41,4,7,0),(46,0,22,0),(51,0,14,0),(58,0,18,0),(64,0,14,0))
    rot('Head',(1,-7,0,0),(6,-4,6,-17),(10,-8,-6,0),(14,-4,-6,17),(18,-9,0,0),(22,2,11,0),(26,-12,0,0),(28,-7,19,12),(33,-9,5,0),(38,1,14,0),(42,-7,27,0),(49,-9,39,0),(55,-6,23,6),(60,-10,35,0),(64,-9,39,0))
    for side,d in [('R',1),('L',-1)]:
        def pair(bone,*poses): rot(bone+side,*[(f,x,y*d,z*d) for f,x,y,z in poses])
        a,c=(5,13) if d==1 else (13,5)
        pair('Arm',(1,-17,18,0),(a,-31,112,0),(9,-10,29,0),(c,-22,15,0),(17,-28,14,0),(21,-24,118,0),(25,-21,7,0),(28,-81,12,7),(31,-70,10,7),(33,-28,15,0),(37,-37,87,0),(41,-67 if d==1 else -21,142 if d==1 else 35,0),(48,-24,137 if d==1 else 7,0),(54,-31,131 if d==1 else 32,0),(60,-29,136 if d==1 else 85,0),(64,-23,137 if d==1 else 70,0))
        pair('Elbow',(1,-67,0,0),(a,-47,0,0),(9,-95,0,0),(c,-101,0,0),(17,-80,0,0),(21,-45,0,0),(25,-110,0,0),(28,-34,0,0),(31,-58,0,0),(37,-30,0,0),(41,-20,0,0),(48,-74,0,0),(55,-103,0,0),(60,-29,0,0),(64,-48,0,0))
        pair('Hand',(1,-6,1,0),(5,9,3,0),(9,16,1,0),(13,11,4,0),(23,15,0,0),(26,25,0,0),(28,28,0,0),(31,34,0,0),(37,-19,0,0),(48,8,0,0),(55,25,0,0),(60,-9,0,0),(64,-4,0,0))
        pair('Leg',(1,-12,7,0),(a,-47,31,0),(9,-28,6,0),(c,0,8,0),(17,-25,7,0),(21,-36,23,0),(25,-30,7,0),(28,0,13,0),(33,-18,7,0),(37,-45,28,0),(41,0,0,0),(48,-24 if d<0 else 0,41 if d<0 else -4,0),(57,-12 if d<0 else 0,28 if d<0 else -6,0),(64,-24 if d<0 else 0,41 if d<0 else -4,0))
        pair('Knee',(1,21,0,0),(a,69,0,0),(9,45,0,0),(c,5,0,0),(17,40,0,0),(21,76,0,0),(25,54,0,0),(28,2,0,0),(33,39,0,0),(37,55,0,0),(41,5,0,0),(48,22 if d<0 else 0,-64 if d<0 else 0,0))
        pair('Ear',(1,0,0,0),(5,-14,12,0),(9,21,-17,0),(13,-15,18,0),(18,19,-8,0),(22,-19,17,0),(26,18,-14,0),(30,-13,11,0),(38,-16,11,0),(42,23,-22,0),(47,-16,13,0),(52,0,0,0),(55,8,17,0),(60,0,0,0))
        for f in [9,17,25,41]+([54] if d<0 else []):
            pair('Lid',(f-1,0,0,0),(f,76,0,0),(f+1,72,0,0),(f+3,0,0,0))
    for i in range(3):
        obj=heart('Mwah',(-.08,-.82,1.65),.17-i*.03,rose if i!=1 else pink)
        for f,sc,x,z in [(52+i*2,.0001,-.17,1.61),(56+i*2,1.12,.14+i*.1,1.91-i*.08),(64,.65,.84+i*.09,2.29-i*.26)]:
            key(obj,'scale',f,(sc,)*3)
            key(obj,'location',f,(x,-.86,z))
            key(obj,'rotation_euler',f,(0,(x-.26)*.9,0))
    gleam=cloth('Lemon glint',(1,.83,.26))
    bsdf=gleam.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Emission Color'].default_value=(1,.88,.43,1)
    bsdf.inputs['Emission Strength'].default_value=2
    for i in range(2):
        star=puff('Twinkle',(-.30,-.93,1.73),(.04,.04,.29 if i==0 else .21),gleam,.018)
        star.parent=None
        for f,sc in [(51,.001),(54,1.3),(57,.65),(59,.001)]:
            key(star,'scale',f,(sc,)*3)
            key(star,'rotation_euler',f,(0,(f-53)*.27+i*pi/2,0))
    s.frame_set(1)
    if not test:b.ops.wm.save_as_mainfile(filepath=str(src/'Cabaret.blend'))
for f in ([5,28,37,41,54,60] if test else range(1,65)):
    s.frame_set(f)
    s.render.filepath=str(Path(f'Library/Cabaret{f:02}.png').resolve())
    b.ops.render.render(write_still=True)


if not test:
    # Assemble without a second film transform. Pillow runs under system Python.
    pack = """
from PIL import Image
import sys
sheet=Image.new('RGBA',(2048,2048))
for i in range(64):
    with Image.open(f'Library/Cabaret{i+1:02}.png') as im:
        assert im.size==(256,256) and im.mode=='RGBA'
        sheet.paste(im,((i%8)*256,(i//8)*256))
sheet.save(sys.argv[1])
"""
    atlas=target/'Cabaret.png'
    staged=Path('Library/Cabaret.png')
    subprocess.run(['py','-c',pack,str(staged)],check=True)
    meta=atlas.with_suffix('.png.meta')
    if not meta.exists():
        txt=(target/'TabFlipbook.png.meta').read_text()
        meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,txt,count=1))
    staged.replace(atlas)


