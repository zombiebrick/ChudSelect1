"""Author a 4 metre fractured strip. Runtime stretches only the longitudinal axis."""
from pathlib import Path
import bpy, random, struct, sys, math
base=Path(__file__).resolve().parent
out=base.parents[2]/'Assets/ChudSelect/Frontend/Match/Resources/FaultTear.bytes'
if '--export' not in sys.argv:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rng=random.Random(182)
    rand=rng.uniform
    verts=[];faces=[];tone=[]
    def face(points,value):
        ids=list(range(len(verts),len(verts)+len(points)))
        verts.extend(points)
        faces.append(ids)
        tone.append(value)
    def segment(a,b,width,tip,z):
        x,y=a;u,v=b
        t=math.atan2(v-y,u-x)
        c,s=math.sin(t),-math.cos(t)
        face([(x-c*width,y-s*width,z),(x+c*width,y+s*width,z),
              (u+c*tip,v+s*tip,z),(u-c*tip,v-s*tip,z)],.008)
    # Dark recessed branching seams underneath counter-tilted split paving.
    route=[(rand(-.17,.17) if 0<i<17 else 0,i*4/17) for i in range(18)]
    for i,(a,b) in enumerate(zip(route,route[1:])):
        segment(a,b,.145,.148,.044)
        for side in [-1,1]:
            if i%3==(1 if side>0 else 2):
                x,y=a
                for n in range(5):
                    u=x+side*rand(.13,.33); v=y+rand(-.13,.21)
                    segment((x,y),(u,v),.054-.009*n,.045-.009*n,.032)
                    x,y=u,v
            for k in (0,1):
                x,y=a;u,v=b
                w=rand(.43,.69) if not k else rand(.75,1.08)
                if k and rand(0,1)<.35:continue
                lo=.075 if not k else .63
                h=rand(.18,.42) if not k else rand(.07,.17)
                points=[(x+side*lo,y+.012,h),(x+side*w,y+.047,.037),
                        (u+side*w*.89,v-.043,.034),(u+side*lo,v-.017,h*.73)][::side]
                face(points,rand(.54,1))
                for j,p in enumerate(points):
                    q=points[j-1]
                    face([p,q,(*q[:2],.01),(*p[:2],.01)],.14)
    mesh=bpy.data.meshes.new('Fissure')
    mesh.from_pydata(verts,[],faces);mesh.update()
    attr=mesh.attributes.new('Tone','FLOAT','FACE')
    for f,t in zip(attr.data,tone): f.value=t
    obj=bpy.data.objects.new('Torn paving',mesh);bpy.context.collection.objects.link(obj)
    bpy.ops.wm.save_as_mainfile(filepath=str(base/'FaultTear.blend'))
mesh=bpy.data.objects['Torn paving'].data
mesh.calc_loop_triangles()
buf=bytearray()
for tri in mesh.loop_triangles:
    assert tri.area>0
    for j in reversed(tri.vertices):
        x,y,z=mesh.vertices[j].co
        assert abs(x)<2 and -.5<y<4.5 and 0<z<.5
        buf.extend(struct.pack('<4f',x,z,y,mesh.attributes['Tone'].data[tri.polygon_index].value))
assert 350<len(buf)//48<1000
out.write_bytes(buf)
print(len(buf)//48,'triangles')
