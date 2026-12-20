"""Blender 5.3. Generate a sculptable broken paving mesh and export its triangles."""
import bpy,math,random,struct,sys
from pathlib import Path
from mathutils import Vector
base=Path(__file__).resolve().parent
out=base.parents[2]/'Assets/ChudSelect/Frontend/Match/Resources/FaultGround.bytes'
if '--export' not in sys.argv:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rnd=random.Random(381)
    rand=rnd.uniform
    verts=[]; faces=[]; shades=[]
    def face(ids,tone):
        faces.append(ids);shades.append(tone)
    def slab(points,top,tone):
        start=len(verts);n=len(points)
        for pt,z in zip(points,top): verts.append((*pt,z))
        for pt in points: verts.append((*pt,.009))
        face(list(range(start,start+n)),tone)
        for i in range(n):
            a=start+i;b=start+(i+1)%n
            face([b,a,a+n,b+n],.17*tone)
    N=23
    def ring(r,warp,offset=0):
        return [Vector((math.cos(a),math.sin(a)))*rand(r-warp,r+warp)
                for a in [(i+offset+rand(-.17,.17))*math.tau/N for i in range(N)]]
    rings=[ring(.36,.08),ring(1.02,.16,.32),ring(1.88,.22),ring(2.41,.29,.25),ring(3.17,.43)]
    # Dark recessed bed visible in seams. Raised inward-facing rim, crushed core.
    for i in range(N):
        a=len(verts);verts.extend([(0,0,.016),(*rings[3][i-1],.016),(*rings[3][i],.016)])
        face([a,a+1,a+2],.024)
    for k in range(4):
        for j in range(N):
            if k==3 and rand(0,1)<.42:continue
            pts=[rings[k][j-1],rings[k+1][j-1],rings[k+1][j],rings[k][j]]
            center=sum(pts,Vector((0,0)))/4
            inset=rand(.87,.96) if k<3 else rand(.42,.86)
            pts=[center+(p-center)*inset for p in pts]
            lo,hi=[(.028,.06),(.055,rand(.11,.24)),(rand(.24,.55),.08),(.12,.034)][k]
            top=[max(.025,z*rand(.8,1.24)) for z in (lo,hi,hi,lo)]
            slab(pts,top,rand(.6,1.12)*[.19,.56,1,.78][k])
    for i in range(76):
        a=rand(0,math.tau);r=rand(.25,4.1);s=rand(.045,.24)
        origin=Vector((math.cos(a),math.sin(a)))*r
        pts=[origin+Vector((math.cos(t),math.sin(t)))*s*rand(.6,1.25) for t in [a+j*math.tau/5 for j in range(5)]]
        slab(pts,[rand(.04,s+.1) for _ in pts],rand(.38,.94))
    # Branching fissures radiating beyond the displaced blocks.
    for j in range(16):
        a=j*math.tau/16
        p=Vector((math.cos(a),math.sin(a)))*1.85
        n=rnd.randint(5,11)
        for i in range(n):
            t=a+rand(-.83,.83)
            d=Vector((math.cos(t),math.sin(t)))
            q=p+d*rand(.22,.49)
            w=Vector((-d.y,d.x))*.074*(1-i/n)
            idx=len(verts)
            verts.extend([(*(p-w),.038),(*(q-w*.8),.038),(*(q+w*.8),.038),(*(p+w),.038)])
            face([idx,idx+1,idx+2,idx+3],.008)
            p=q
    mesh=bpy.data.meshes.new('Broken basalt')
    mesh.from_pydata(verts,[],faces);mesh.update()
    attr=mesh.attributes.new('Tone','FLOAT','FACE')
    for f,tone in zip(attr.data,shades):f.value=tone
    obj=bpy.data.objects.new('Fault basin',mesh);bpy.context.collection.objects.link(obj)
    bpy.ops.wm.save_as_mainfile(filepath=str(base/'FaultGround.blend'))
mesh=bpy.data.objects['Fault basin'].data
mesh.calc_loop_triangles()
data=bytearray()
for tri in mesh.loop_triangles:
    tone=mesh.attributes['Tone'].data[tri.polygon_index].value
    for idx in reversed(tri.vertices):
        x,y,z=mesh.vertices[idx].co
        assert abs(x)<7 and abs(y)<7 and -.01<=z<1
        data.extend(struct.pack('<4f',x,z,y,tone))
assert 500<len(data)//48<4000
out.write_bytes(data)
print('Fault basin',len(data)//48,'triangles')
