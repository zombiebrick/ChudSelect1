"""Blender 5.3 headless. The shallow ford flows along X at Unity z=-79."""
from pathlib import Path
source=Path(__file__).with_name('relics.py')
exec(compile(source.read_text(encoding='utf8').split('def turret(')[0],str(source),'exec'))
blend=here.parent/'Source/AramProps/Ford2.blend'
rand=random.uniform
pick=random.choice
if '--existing' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(blend))
else:
    for side in [-1,1]:
        for i in range(94):
            x=rand(-16,16)
            z=sin(x*.45)*.46+side*(2.92+.39*sin(.78*x)+rand(-.36,.36))
            p=X*x-Y*z
            r=rand(.091,.32) if abs(x)<6 else rand(.168,.69)
            h=r*rand(.34,.82)
            n=7;angle=rand(0,tau)
            shape=[xy(angle+j*tau/n)*r*rand(.81,1.19) for j in range(n)]
            baseColor=pick(['484745','79756a','544f4b','4e5544','6c7154'])
            tube([[p+o*f+Z*(z+r*rand(-.068,.068))+X*z*.32 for o in shape] for z,f in [(-.161,.68),(.022,1),(h*.65,.89),(h,.58)]],baseColor)
            if abs(x)>6 and i%4==0: colors[-1]=pick(['aab258','879451','5b7437'])
            if abs(x)<6 or i%3:continue
            for j in range(8):
                v=xy(rand(0,tau))
                w=Z.cross(v)
                base=p+v*rand(.1,.57)
                h=rand(.38,1.13)
                tip=base+v*rand(.26,.69)+Z*h
                mid=base.lerp(tip,.42)+Z*rand(.14,.28)-v*.09
                stem=pick(['567546','72834a','a0a74e','3d693f'])
                tube([[pt-w*r,pt+v*r*.33,pt+w*r] for pt,r in [(base-Z*.038,.043),(mid,.05),(tip,.002)]],stem)
                if j%5==0:
                    axis=(Z+.25*v).normalized()
                    peak=base+axis*(h+.43)
                    rod(base,peak,.018,.012,'77924d',4)
                    rod(peak-axis*.25,peak,.039,.029,'754323',6)
    for i in range(43):
        p=X*pick([-1,1])*rand(6.2,12)-Y*rand(-2,2)
        drum(p+Z*.033,rand(.078,.25),.021,pick(['759340','516531','879557']),8)
        if i%4==0:
            for j in range(6):rod(p+Z*.063,p+xy(j*tau/6)*.12+Z*.16,.045,.006,'f4ceca',5)
    finish('ford',O)
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
m=bpy.data.objects['ford'].data
m.calc_loop_triangles()
count=len(m.loop_triangles)
print(count,bpy.data.objects["ford"].dimensions)
assert 0<count<21000 and 30<bpy.data.objects['ford'].dimensions.x<35
buf=bytearray(struct.pack('<I',count))
for tri in m.loop_triangles:
    buf.extend(bytes.fromhex(m.materials[tri.material_index].name)+bytes([0]))
    for i in tri.vertices:
        x,y,z=m.vertices[i].co
        buf.extend(struct.pack('<fff',x,z,-y))
(here/'ford.json').write_text(json.dumps(dict(triangles=count,dimensions=list(bpy.data.objects['ford'].dimensions))))
if '--publish' in sys.argv:(resources/'ford.bytes').write_bytes(buf)
