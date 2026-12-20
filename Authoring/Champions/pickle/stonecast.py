"""Build the Warden's throwing stone in Blender. Export vertex sap and strata."""
import bpy, bmesh, random, math, struct
from mathutils import Vector
from pathlib import Path
rng=random.Random(883)
root=Path(__file__).resolve().parents[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bm=bmesh.new()
bmesh.ops.create_icosphere(bm,subdivisions=3,radius=.73)
for v in bm.verts:
    x,y,z=v.co
    v.co=Vector((x*1.16+y*.14,y*.88,min(.57,z)+x*.12))*rng.uniform(.90,1.11)
bm.normal_update()
pos=[];faces=[];colors=[]
def tri(a,b,c,color):
    i=len(pos)
    faces.append((i,i+1,i+2))
    pos.extend((a,b,c))
    colors.extend([color]*3)
for f in bm.faces:
    mid=f.calc_center_median()
    base=[v.co.copy() for v in f.verts]
    upper=[p.lerp(mid,.075)*1.075 for p in base]
    lit=rng.random()<.28 and abs(mid.z)<.5
    moss=mid.z>.19 and rng.random()<.8
    shade=rng.uniform(.63,1.24)
    tone=(.078,.13,.022) if moss else (.112,.084,.057)
    tri(*upper,tuple(t*shade for t in tone)+(0,))
    for i in range(3):
        a,b=base[i-1],base[i]
        d,c=upper[i-1],upper[i]
        tri(a,b,c,(.067,.04,.022,.7 if lit else .0))
        tri(c,d,a,(.049,.032,.021,.18 if lit else 0))
bm.free()
# Twisted exposed root bindings with tapered broken ends.
for branch in range(5):
    start=rng.uniform(-1,1)
    rot=branch*1.25
    for j in range(17):
        t=j/16
        theta=start+3*t
        direction=Vector((math.sin(theta)*math.cos(rot),math.sin(theta)*math.sin(rot),math.cos(theta)))
        side=Vector((-math.sin(rot),math.cos(rot),0))
        center=direction*.797+side*(.09*math.sin(7*t+branch))
        radius=.084*(1-t**1.6)+.006
        ring=[]
        for k in range(6):
            a=k*math.pi/3+.4*t
            v=center+radius*(math.cos(a)*side+math.sin(a)*direction)
            ring.append(Vector((v.x*1.16+v.y*.14,v.y*.88,v.z+v.x*.12)))
        if j:
            for k in range(6):
                col=(.119,.051,.019,.04 if k==2 else 0)
                tri(prev[k-1],prev[k],ring[k],col)
                tri(ring[k],ring[k-1],prev[k-1],col)
        prev=ring
mesh=bpy.data.meshes.new("Sap fissures")
mesh.from_pydata(pos,[],faces)
mesh.update()
attr=mesh.color_attributes.new(name="Strata",type="FLOAT_COLOR",domain="POINT")
for item,c in zip(attr.data,colors):item.color=c
obj=bpy.data.objects.new("Stonecast",mesh)
bpy.context.collection.objects.link(obj)
bpy.context.scene.render.fps=60
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/pickle/Stonecast.blend'))
assert len(pos)<65535 and all(p.length<1.6 for p in pos)
with (root/'Assets/ChudSelect/Champions/pickle/Resources/Stonecast.bytes').open('wb') as out:
    out.write(struct.pack('<i',len(pos)))
    for v,c in zip(pos,colors):out.write(struct.pack('<7f',v.x,v.z,v.y,*c))
print('Stonecast triangles',len(faces))