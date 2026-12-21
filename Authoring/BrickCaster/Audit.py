"""Round-trip the published ZBC1 buffer against the editable Blender file."""
import io, struct, math
from pathlib import Path
import bpy
from mathutils import Vector,Quaternion,Matrix

source=Path("Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/Caster")
f=io.BytesIO((source/'Skin.bytes').read_bytes())
def read(fmt):
    record=struct.Struct('<'+fmt)
    return record.unpack(f.read(record.size))
magic,n,v,ix,frames=read('4s4i')
assert magic==b'ZBC1' and n==65 and frames==600 and ix%3==0
names=[];parents=[];bind=[]
for i in range(n):
    names.append(f.read(read("B")[0]).decode('ascii'))
    p,*tr=read("i3f")
    assert -1<=p<i
    parents.append(p)
    bind.append(Vector(tr))
assert len(set(names))==n
verts=[]
surface=set()
for i in range(v):
    record=read("3f3f4f4fBBH")
    assert all(math.isfinite(x) for x in record)
    assert abs(Vector(record[3:6]).length-1)<.01
    assert 0<=record[-3]<n and 0<=record[-2]<n
    surface.add(int(record[8]))
    verts.append(Vector(record[:3]))
assert surface==set(range(8))
assert abs(min(p.y for p in verts))<.001
indices=read('%dH'%ix)
assert set(indices)==set(range(v))
for side in range(2):
    k=read('i')[0]
    assert 0<k<v
    for j in range(k):
        i,*d=read('H3f')
        assert i<v and Vector(d).length<.04
rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
rig.hide_set(False)
caster,=[o for o in bpy.context.scene.objects if o.type=='MESH']
samples=(1,32,66,87,120,180,225,238,276,325,351,390,391,428,511,512,520,535,545,569,580,591,600)
maxError=0
axis=Matrix(((1,0,0),(0,0,1),(0,-1,0)))
for frame in range(1,frames+1):
    mats=[]
    if frame in samples:bpy.context.scene.frame_set(frame)
    for i,name in enumerate(names):
        tr=bind[i].copy()
        if name=='Spine':tr+=Vector(read('3f'))
        x,y,z,w=read('4h')
        rot=Quaternion((w,x,y,z))
        assert abs(rot.magnitude-32767)<1.1
        mat=Matrix.Translation(tr) @ rot.normalized().to_matrix().to_4x4()
        if parents[i]>=0:mat=mats[parents[i]]@mat
        mats.append(mat)
        if frame in samples:
            pos=axis@rig.pose.bones[name].matrix.translation
            if name=='Head' or name.startswith("Hair."):
                pos+=mats[names.index('Spine')].to_3x3()@Vector((0,-.017,0))
            maxError=max(maxError,(mat.translation-pos).length)
    for name in ['Ripple.R','Ripple.L']:
        value=read('B')[0]/255
        if frame in samples:
            assert abs(caster.data.shape_keys.key_blocks[name].value-value)<.002
assert not f.read(1) and maxError<.0001,maxError
print('PASS ZBC1',v,'vertices',ix//3,'triangles',n,'bones',frames,'frames',len(samples),'pose comparisons, peak pivot error',round(maxError*1000,5),'mm')
