"""Run Blender in background mode from project root with -P passage.py, then -- publish."""
import bpy,bmesh,sys,json,shutil
from math import pi,tau,sin,cos
from mathutils import Vector
from pathlib import Path

here=Path(__file__).resolve().parent
name="CastlePassage"
out=here.parents[3]/"Authoring/Build"/name
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
stone,trim,slate,gold,red,light,wax,ivory="Ashlar Limestone Slate Brass Damask Votive Wax Ivory".split()
palette={}
for key,c in zip((stone,trim,slate,gold,red,light,wax,ivory),
                 ("897365","C5AB8E","463D48","B48649","9B1B22","FF9226","FFF0AA","FBD796")):
    rgb=tuple((v/255)**2.2 for v in bytes.fromhex(c))
    m=bpy.data.materials.new(key)
    palette[key]=m
    m.use_nodes=True
    m.diffuse_color=(*rgb,1)
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=m.diffuse_color
    if key in (light,wax):
        bs.inputs["Emission Color"].default_value=m.diffuse_color
        bs.inputs["Emission Strength"].default_value=4
    if key==gold: bs.inputs["Metallic"].default_value=.5

chunks={}
side=False
def solid(v,f,m):
    vs,fs,ms=chunks.setdefault(part,([],[],[]))
    n=len(vs)
    vs.extend([(y,x,z) for x,y,z in v] if side else v)
    fs.extend([[j+n for j in face] for face in f])
    ms.extend([m]*len(f))

# Cross-section utilities adapted from the Abbey.
def prism(poly,y,d,m=stone):
    n=len(poly)
    solid([(x,a,z) for a in (y-d/2,y+d/2) for x,z in poly],
          [list(range(n)),list(reversed(range(n,2*n)))]+[[i,i+n,(i+1)%n+n,(i+1)%n] for i in range(n)],m)
def block(x,y,z,w,d,h,m=stone):
    prism([(x-w/2,z),(x+w/2,z),(x+w/2,z+h),(x-w/2,z+h)],y,d,m)
def turned(x,y,z,profile,m=trim,n=8,phase=pi/8):
    v=[(x+r*cos(i*tau/n+phase),y+r*sin(i*tau/n+phase),z+h) for h,r in profile for i in range(n)]
    solid(v,[list(reversed(range(n))),list(range(len(v)-n,len(v)))]+
        [[i+k*n,(i+1)%n+k*n,(i+1)%n+(k+1)*n,i+(k+1)*n] for k in range(len(profile)-1) for i in range(n)],m)
def polar(x,z,r,t):
    return x+r*cos(t),z+r*sin(t)
def ring(x,y,z,r,w,d,m=trim,n=32,a=0,b=tau):
    closed=b-a==tau
    angles=[a+(b-a)*i/n for i in range(n+int(not closed))]
    vertices=[(x+u*cos(t),y+v,z+u*sin(t)) for t in angles
              for u,v in [(r,-d/2),(r+w,-d/2),(r+w,d/2),(r,d/2)]]
    faces=[]
    for i in range(n):
        j=(i+1)%len(angles)
        for k in range(4):
            l=(k+1)%4
            faces.append([4*i+k,4*i+l,4*j+l,4*j+k])
    if not closed: faces+=[[0,1,2,3],[4*n+i for i in reversed(range(4))]]
    solid(vertices,faces,m)
def beam(a,b,y,w,d,m=trim):
    v=(Vector(a)-Vector(b)).normalized()
    t=Vector((-v.y,v.x))*w/2
    prism([Vector(a)-t,Vector(b)-t,Vector(b)+t,Vector(a)+t],y,d,m)
def lancet(x,y,z,r,w,d,m=trim,n=8):
    ring(x-r,y,z,2*r,w,d,m,n,0,pi/3)
    ring(x+r,y,z,2*r,w,d,m,n,2*pi/3,pi)

part="Processional paving"
block(0,34.5,-.36,15,31,.29,slate)
for j in range(31):
    for i in range(-5,6):
        block(i*1.25,j+19.5,-.1,1.238,.988,.1,stone if abs(i)!=3 else slate)
for s in (-1,1):
    for x,w,m in [(3.18,.09,gold),(4.28,.09,gold),(3.31,.033,ivory),(4.15,.033,ivory)]:
        block(s*x,34.5,0,w,31,.009,m)
    for j in range(31):
        turned(s*3.74,j+19.5,0,[(0,.32),(.009,.32)],gold,4,0)
        turned(s*3.74,j+19.5,.009,[(0,.23),(.006,.23)],slate,4,0)
        turned(s*3.74,j+19.5,.015,[(0,.1),(.005,.1)],ivory,4,0)

part="Barrel vault"
ring(0,34.5,7,7,.55,31,stone,36,0,pi)
for angle in range(1,18):
    t=angle*pi/18
    ring(0,34.5,7,6.91,.15,31,trim,1,t-.009,t+.009)
for s in (-1,1):
    block(7.42*s,34.5,-.32,.82,31,7.32)
    for z,d,h,m in [(0,1.32,.55,slate),(.55,1.48,.16,trim),(.71,1.25,1.25,stone),
                    (1.96,1.5,.18,trim),(2.14,1.34,.07,gold),(6.7,1.44,.3,trim)]:
        block(7.4*s,34.5,z,d,31,h,m)
    for row in range(9):
        for i in range(21):
            y=19+.75+1.5*i-.75*(row%2)
            a,b=max(19,y-.74),min(50,y+.74)
            block(s*(7.06+.018*sin(y*row)),(a+b)/2,2.21+row*.5,.23,b-a,.485)

for k in range(5):
    y=48.8-7.2*k
    part="Triumphal arches"
    for r,w,d,m in [(6.45,.65,1.25,trim),(6.32,.15,1.37,gold),(6.05,.28,.89,slate),
                    (5.92,.15,.96,trim),(5.85,.08,.61,gold)]:
        ring(0,y,7,r,w,d,m,32,0,pi)
    turned(0,y,12.45,[(0,.08),(.37,.42),(.48,.55),(.67,.53)],gold)
    for s in (-1,1):
        x=s*6.58
        block(x,y,0,.91,.91,7,slate)
        for dx,dy,r in [(0,0,.68),(-.44,.47,.25),(-.44,-.47,.25),(-.56,0,.24)]:
            turned(x+s*dx,y+dy,0,[(0,r*1.3),(.68,r*1.3),(.83,r),(1.06,r),(1.25,r*.82),
                                   (6.24,r*.82),(6.42,r),(6.64,r*1.25),(7,r*1.25)],trim,10)
            if dx:
                for h in (1.28,5.98):
                    turned(x+s*dx,y+dy,h,[(0,r*.84),(.04,r),(.1,r),(.15,r*.84)],gold)
        # Folded acanthus leaves curl out from the neck of the capital.
        for i in range(13):
            t=(i-6)*pi/12
            v=[]
            for h,r,w in [(6.09,.68,.025),(6.51,.82,.128),(6.73,.98,.088),(6.62,1.04,.018)]:
                for j in (-1,0,1):
                    u=r+(.056 if not j else 0)
                    v.append((x-s*.955*(u*cos(t)+w*j*sin(t)),y+.87*(u*sin(t)-w*j*cos(t)),h))
            faces=[[i,i+1,i+4,i+3] for i in (0,1,3,4,6,7)]
            solid(v,faces+[f[::-1] for f in faces],trim)
        for z,d,h,m in [(0,1.88,.44,stone),(.44,1.8,.11,gold),(1.03,1.76,.1,gold),
                        (6.32,1.66,.12,gold),(6.77,1.88,.23,stone),(7,1.93,.1,gold)]:
            block(x,y,z,d,d,h,m)
        # Caged wall lights
        u=5.84*s
        turned(u,y,2.28,[(0,.015),(.16,.096),(.24,.048),(.47,.165),(.64,.26),(.73,.26)],slate)
        turned(u,y,2.89,[(0,.26),(.064,.3),(.09,.27),(.126,.27)],gold)
        turned(u,y,3.01,[(0,.154),(.37,.219),(.72,.18)],light,12)
        turned(u,y,3.72,[(0,.297),(.09,.32),(.18,.19),(.34,.088),(.46,.05)],slate)
        turned(u,y,4.04,[(0,.105),(.07,.105),(.115,.064),(.21,.085),(.42,.009)],gold)
        for h in (3.12,3.61,3.78):
            r=.326 if h>3.7 else .263
            turned(u,y,h,[(0,r),(.033,r)],gold)
        for i in range(8):
            a=tau*i/8
            turned(u+.245*cos(a),y+.245*sin(a),3,[(0,.031),(.22,.019),(.52,.019),(.74,.042)],slate,4)
            for sign in (-1,1):
                v=[]
                for t,h in [(a,3.43),(a+sign*.105,3.56),(a+sign*pi/8,3.65)]:
                    for r,z in [(.23,0),(.264,.024),(.264,-.024)]:
                        v.append((u+r*cos(t),y+r*sin(t),h+z))
                solid(v,[[j+k,j+(k+1)%3,j+3+(k+1)%3,j+3+k] for j in (0,3) for k in range(3)],slate)
        if k==4:continue
        part="Clerestory"
        side=True
        c=y-3.625
        for offset in (-1.3,0,1.3):
            a=c+offset
            z=5.84 if offset else 6.34
            r=.51
            panel=[(a-r,2.53),(a+r,2.53)]
            for i in range(17):
                t=min(i,16-i)*pi/24
                panel.append((a+(1 if i<8 else -1)*r*(2*cos(t)-1),z+2*r*sin(t)))
            prism(panel,s*6.87,.09,wax if offset else light)
            lancet(a,s*6.77,z,r,.12,.27,trim)
            for sign in (-1,1):
                block(a+sign*.57,s*6.77,2.4,.12,.27,z-2.4,trim)
            block(a,s*6.77,2.48,.04,.1,z-2.64,slate)
            for j in range(4):
                block(a,s*6.76,2.7+.77*j,1.04,.11,.046,slate)
            ring(a,s*6.75,z,.38,.052,.13,slate,16)
            for i in range(4):
                px,pz=polar(a,z,.218,i*pi/2)
                ring(px,s*6.73,pz,.127,.037,.097,gold,8)
            for sign in (-1,1):
                lancet(a+sign*.25,s*6.74,z-.84,.226,.051,.115,slate,4)
                for j in range(3):
                    h=3.085+.77*j
                    beam((a,h-.37),(a+sign*.46,h),s*6.761,.03,.06,gold)
                    beam((a,h+.37),(a+sign*.46,h),s*6.761,.03,.06,gold)
            for sign in (-1,1):
                beam((a,z-.32),(a+sign*.5,z-.83),s*6.74,.062,.13,gold)
        block(c,s*6.79,2.27,4.57,.6,.26,trim)
        # Blind arcade beneath the illuminated triplet.
        block(c,s*6.744,.73,5.42,.09,1.19,slate)
        for j in range(9):
            q=c+(j-4)*.68
            turned(q,s*6.64,.71,[(0,.118),(.17,.066),(.71,.066),(.8,.118)],trim,6)
            if j:
                lancet(q-.34,s*6.63,1.45,.28,.089,.18,trim,4)
                prism([(q-.34,1.13),(q-.21,1.36),(q-.34,1.62),(q-.47,1.36)],s*6.68,.06,gold)
        side=False
        part="Triumphal arches"
        part="Standards"
        fy=y+1.07
        x=s*6.23
        block(x,fy,9.14,1.75,.12,.1,gold)
        block(x,y+.82,9.14,.13,.53,.1,gold)
        for i in range(24):
            def cloth(j):
                v=j/12-1
                return (x+.69*v,fy+.062*sin(10*v),5.02+.67*abs(v))
            a,b,h=cloth(i)
            d,e,l=cloth(i+1)
            for off,m in [(0,gold),(.12,red),(.21,gold),(.24,red)]:
                if off and min(i,23-i)<(1 if off<.2 else (2 if off<.24 else 3)):continue
                def panel(u,v,w):
                    return [(u,v+.144*off,w+off),(u,v+.144*off,9.19-off*.48)]
                v=panel(a,b,h)+panel(d,e,l)[::-1]
                solid(v+[(xx,yy-.04,zz) for xx,yy,zz in v],
                      [[0,1,2,3],[4,5,6,7],[0,4,5,1],[2,6,7,3],[0,3,7,4],[1,2,6,5]],m)
        for i in range(8):
            t=i*pi/4
            p=lambda a,r:(x+r*cos(a),7.33+1.75*r*sin(a))
            prism([p(t-.39,.18),p(t,.57 if i%2==0 else .38),p(t+.39,.18),(x,7.33)],fy+.113,.025,ivory)
        ring(x,fy+.113,7.33,.41,.036,.03,gold,24)
        part="Triumphal arches"

for key,(verts,faces,mats) in chunks.items():
    mesh=bpy.data.meshes.new(key)
    mesh.from_pydata(verts,[],faces)
    keys=sorted(set(mats))
    for m in keys:mesh.materials.append(palette[m])
    for face,m in zip(mesh.polygons,mats):face.material_index=keys.index(m)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name="Course")
    for face in mesh.polygons:
        axis=max(range(3),key=lambda j:abs(face.normal[j]))
        for i in face.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv=(p[1 if axis==0 else 0]/3,p[1 if axis==2 else 2]/3)
    obj=bpy.data.objects.new(key,mesh)
    scene.collection.objects.link(obj)

fbx=out/(name+".fbx")
bpy.ops.export_scene.fbx(filepath=str(fbx),axis_forward="-Z",axis_up="Y",apply_scale_options="FBX_SCALE_UNITS",
                         bake_anim=False,object_types={"MESH"},use_triangles=True)
bpy.ops.wm.save_as_mainfile(filepath=str(here/(name+".blend")))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx))
scene=bpy.context.scene
obs=list(scene.objects)
pts=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
bounds=[(min(a),max(a)) for a in zip(*pts)]
tris=sum(len(o.data.polygons) for o in obs)
materials={m.name for o in obs for m in o.data.materials}
assert materials==set(palette) and all(o.data.uv_layers for o in obs)

assert tris<90000 and abs(bounds[1][0]-19)<.01 and abs(bounds[1][1]-50)<.01
assert all(abs(x)>5.5 or z>9 or z<.03 for x,y,z in pts)
audit=dict(triangles=tris,bounds=bounds,slots=sorted(materials),objects=[o.name for o in obs])
(here/"Audit.json").write_text(json.dumps(audit,indent=2))
print(audit)
if sys.argv[-1]=="publish":
    shutil.copyfile(fbx,here.parents[3]/"Assets/ChudSelect/Resources/Titan"/fbx.name)
else:
    scene.world=bpy.data.worlds.new("Day")
    scene.world.color=(1.3,1.42,1.65)
    for i in range(5):
        for s in (-1,1):
            bpy.ops.object.light_add(type="POINT",location=(s*5.21,49-i*7.25,3.45))
            lamp=bpy.context.object.data
            lamp.energy=235
            lamp.color=(1,.46,.19)
            lamp.shadow_soft_size=.46
    bpy.ops.object.camera_add()
    scene.camera=cam=bpy.context.object
    scene.render.engine="CYCLES"
    scene.cycles.samples=5
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.render.resolution_x=960
    scene.render.resolution_y=540
    for shot,y,z,lens in [("Walk",46,2.4,19),("Approach",60,4,32),("Exit",27,2.7,21),("Sconce",43,3.29,26)]:
        cam.location=(.32,y,z)
        if shot=="Sconce": cam.location=(2.85,y,z)
        cam.rotation_euler=(Vector((5.84,41.6,3.36) if shot=="Sconce" else (0,18,4.75))-cam.location).to_track_quat("-Z","Y").to_euler()
        cam.data.lens=lens
        scene.render.filepath=str(here/(shot+".png"))
        bpy.ops.render.render(write_still=True)
