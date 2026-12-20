"""Blender 5.3, -- PASS. Preview in this folder. -- 10 publish exports after topology checks."""
import bpy as b,bmesh,sys,json
from pathlib import Path
from math import *
from mathutils import Vector as V,noise
from mathutils.bvhtree import BVHTree
d=Path(__file__).parent
stage=int(sys.argv[sys.argv.index('--')+1])
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
sc=b.context.scene
colors=dict(Jade="336557",Verdigris="49816A",Kelp="1b3934",Obsidian="191723",Ivory="FBD796",Honey="F4A83C",Lantern="fff129",Brass="B48649",Moss="819046")
verts=[]; faces=[]; tags=[]
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def span(rows,mat):
    n=len(rows[0]); start=len(verts)
    for j,row in enumerate(rows):
        k=len(verts); verts.extend(row)
        if j:
            for i in range(n):
                a=k+i; c=k+(i+1)%n
                faces.append((a-n,c-n,c,a));tags.append(mat)
    faces.extend([tuple(reversed(range(start,start+n))),tuple(range(k,k+n))]); tags.extend([mat,mat])
def egg(p,r,mat,pow=.85,rot=0):
    def f(x):return copysign(abs(x)**pow,x)
    rows=[]
    for j in range(25):
        t=(j+.01)*pi/24.02-pi/2
        row=[]
        for i in range(48):
            a=i*tau/48
            x,y,z=f(cos(t)*cos(a))*r[0],f(cos(t)*sin(a))*r[1],f(sin(t))*r[2]
            row.append(V(p)+V((x*cos(rot)-z*sin(rot),y,x*sin(rot)+z*cos(rot))))
        rows.append(row)
    span(rows,mat)
def ridge(path,mat,ref=Y):
    rows=[]
    for j,pt in enumerate(path):
        t=(V(path[min(j+1,len(path)-1)][:3])-V(path[max(0,j-1)][:3])).normalized()
        u=t.cross(ref).normalized(); v=t.cross(u)
        rows.append([V(pt[:3])+u*pt[3]*cos(a*pi/12)+v*pt[-1]*sin(a*pi/12) for a in range(24)])
    span(rows,mat)
egg((0,-4,-3),(39,26,18),'Kelp')
egg((0,-4,3),(38,26,17),'Jade')
egg((0,14,-2),(21,14,16),'Jade',.73)
egg((0,18,-11),(13,9,7),'Kelp',.73)
for s in [-1,1]:
    def curve(path,mat,ref=Y):ridge([(x*s,y,z,*r) for x,y,z,*r in path],mat,ref)
    egg((s*24,5,1),(11,16,12),'Verdigris',.77,-s*.35)
    curve([(12,15,6,3),(20,14,15,2),(28,13,23,1.5),(36,12,28,1)],'Kelp')
    curve([(34,12,27,.75),(37,12,29,2),(40,12,30,1.6),(44,12,32,.09)],'Lantern')
    curve([(28,0,1,7),(39,1,4,4),(50,0,11,.12)],'Jade')
    if stage>=2:
        egg((s*7.6,26.2,0),(6.4,2.3,3.5),'Kelp')
        egg((s*7.3,27.5,.1),(5.1,1.8,2.5),'Ivory')
        egg((s*6.7,28.5,.1),(2.6,1.4,2.5),'Honey')
        egg((s*6.7,29.4,0),(1.45,1,1.85),'Obsidian')
        egg((s*6,30.23,.86),(.55,.45,.58),'Lantern')
        curve([(1,28,2.4,1),(6,28.9,3.1,2.3),(12,27,5,2.5),(18,24,9,.1)],'Kelp')
        curve([(1,27.7,-6,1.5),(6,27,-6.8,1.2),(11,26,-10,.1)],'Obsidian')
        curve([(0,27,-9,.66),(5,26.5,-9,.56),(10,25,-10,.1)],'Moss')
if stage>=2:
    ridge([(0,26,3,1),(0,28,0,1.8),(0,31,-4,3.9,2.1),(0,31,-5.6,4,1.7),(0,29,-6,1)],'Verdigris')
if stage>=3:
    for s in [-1,1]:
        frame=[]
        for i in range(81):
            a=tau*i/80
            x=8+6.8*copysign(abs(cos(a))**.34,cos(a))
            z=3.7*copysign(abs(sin(a))**.34,sin(a))+.1*(x-8)
            frame.append((s*x,31.3-.11*x,z,1.0 if z>1 else .77))
        ridge(frame,'Obsidian')
        ridge([(s*14.5,29.8,2.4,1.2),(s*19,24,2.2,.9),(s*21,14,1,.9)],'Obsidian',Z)
    ridge([(-2,31,2,1),(0,31.5,2.6,.9),(2,31,2,1)],'Obsidian')
if stage>=4:
    for s in [-1,1]:
        for i in range(4):
            y=12-8*i
            x=31+sin(pi*i/4)*5
            ridge([(s*(x-5),y,-4,6,7),(s*(x+1),y,-4,5,5),(s*(x+4),y,-6,3.7),(s*(x+10),y-1,-14,2.9),(s*(x+11),y+2,-25,1.3),(s*(x+10),y+3,-30,.12)],'Kelp')
            egg((s*(x+1),y,-5),(6,5,6),'Jade',.77,s*.25)
            ridge([(s*x,y,-3,4),(s*(x+7),y,-1,2.3),(s*(x+10),y,2,.1)],'Moss')
        for i in range(3):
            egg((s*(15+9*i),2-i*2,12-i*2),(9,18,9),['Jade','Verdigris','Jade'][i],.72,-s*(.22+.15*i))
        ridge([(s*13,20,6,4),(s*19,18,10,4.4),(s*26,16,11,3.7),(s*35,13,15,.09)],'Jade')
        ridge([(s*16,22,-9,3.4),(s*20,22,-6,4.2),(s*25,21,-2,3.3),(s*31,18,1,.15)],'Verdigris')
    egg((0,0,14),(12,18,8),'Verdigris',.67)
if stage>=5:
    for s in [-1,1]:
        for i in range(3):
            ridge([(s*(3+i*5),23-i,6,2.6),(s*(6+i*5),17-i,14,3.9),(s*(9+i*5),7-i,24-i*1.5,.12)],'Jade')
        for i in range(4):
            egg((s*(15+2.5*i),24-i*1.3,-6+i*2),(1,1.8,1.2),'Brass')
        for i in range(3):
            egg((s*(21+i*5),14-i*.6,16+i*4.4),(2.3-i*.24,2.45-i*.2,2-i*.15),'Moss')
        ridge([(s*28,14,2,4),(s*36,12,6,4.5),(s*43,9,11,2.6),(s*47,7,17,.1)],'Verdigris')
        ridge([(s*24,19,1,2),(s*31,18,5,2.4),(s*40,15,8,.1)],'Moss')
if stage>=7:
    for s in [-1,1]:
        ridge([(s*1,26,4,1.2),(s*4,25,7,2.5),(s*8,20,13,3.2),(s*13,16,17,.1)],'Verdigris')
        ridge([(s*7,24,6,1),(s*11,22,10,2.6),(s*19,17,16,.1)],'Jade')
        ridge([(s*1,29,2,1),(s*7,29,3.6,2),(s*14,27,6,.1)],'Kelp')
        ridge([(s*10,26,-5,1),(s*15,25,-4,2.1),(s*21,22,0,.2)],'Moss')
        ridge([(s*7,24,-11,2),(s*10,23,-14,2.4),(s*9,24,-19,.15)],'Verdigris')
        ridge([(s*12,23,-10,2),(s*14,22,-14,1.8),(s*13,23,-17,.1)],'Moss')
        ridge([(s*14,29.9,2,.8),(s*14.9,29.7,1.9,.8),(s*15.2,29,2,.7)],'Brass')
    ridge([(0,25,4,1.1),(0,24,9,3),(0,20,12,2),(0,16,15,.15)],'Moss')
#DETAIL
me=b.data.meshes.new("Chuddle");me.from_pydata(verts,[],faces)
ob=b.data.objects.new('Chuddle',me);sc.collection.objects.link(ob)
b.context.view_layer.objects.active=ob;ob.select_set(True)
for k,h in colors.items():
    m=b.data.materials.new(k)
    m.diffuse_color=tuple((c/255)**2.2 for c in bytes.fromhex(h))+(1,)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=m.diffuse_color
    if k=='Lantern':
        p.inputs['Emission Color'].default_value=m.diffuse_color
        p.inputs['Emission Strength'].default_value=2
    me.materials.append(m)
for p,m in zip(me.polygons,tags):p.material_index=list(colors).index(m)
if stage>=6:
    me.remesh_voxel_size=.32 if stage<9 else .24
    me.use_remesh_preserve_attributes=True
    b.ops.object.voxel_remesh()
    me=ob.data
    def mod(kind,**kw):
        f=ob.modifiers.new(kind,kind)
        for k,v in kw.items():setattr(f,k,v)
        b.ops.object.modifier_apply(modifier=f.name)
    mod('SMOOTH',iterations=3,factor=.55)
    mod('DECIMATE',ratio=min(.95,51000/len(me.vertices)),use_collapse_triangulate=True)
    bm=bmesh.new();bm.from_mesh(me)
    unseen=set(bm.verts);groups=[]
    while unseen:
        q=[unseen.pop()]
        for v in q:
            for e in v.link_edges:
                w=e.other_vert(v)
                if w in unseen:unseen.remove(w);q.append(w)
        groups.append(q)
    groups.sort(key=len,reverse=True)
    print('Islands',list(map(len,groups)))
    for g in groups[1:]:bmesh.ops.delete(bm,geom=g,context='VERTS')
    print('nonmanifold',sum(not e.is_manifold for e in bm.edges))
    bm.to_mesh(me);bm.free();me.update()
    print('materials',set(p.material_index for p in me.polygons))
    for p in me.polygons:p.use_smooth=True
if stage>=8:
    for v,n in zip(me.vertices,[t.normal.copy() for t in me.vertices]):
        x,y,z=v.co
        if y<19 or abs(x)>19:
            v.co+=n*(noise.fractal(v.co*.62,1.2,2,3)*.135+noise.noise(v.co*.21)*.22)
    uv=me.uv_layers.new(name='Crust')
    for p in me.polygons:
        axis=max(range(3),key=lambda i:abs(p.normal[i]))
        for i in p.loop_indices:
            co=me.vertices[me.loops[i].vertex_index].co
            uv.data[i].uv=(co[(axis+1)%3]/9,co[(axis+2)%3]/9)
    ob.shape_key_add(name='Basis')
    blink,watch,feel=[ob.shape_key_add(name=k) for k in ('Blink','Watch','Feelers')]
    blink,watch,feel=[me.shape_keys.key_blocks[k] for k in ('Blink','Watch','Feelers')]
    blink.value=watch.value=feel.value=0
    watch.slider_min=-1
    def sat(t):return max(0,min(1,t))
    for i,v in enumerate(me.vertices):
        x,y,z=v.co; a=abs(x)
        if 2.6<a<12.5 and y>26 and abs(z)<3.1:
            f=sat((3.1-abs(z))*1.5)*sat(y-26)*sat(12.5-a)*sat(a-2.6)
            if stage==11:f*=1-sat((y-29)*2)*sat((abs(z)-1.7)*2)
            blink.data[i].co.z*=1-.94*f
            watch.data[i].co.x+=1.1*f*sat((y-28)*.85)
        if a>18 and z>16:
            f=sat((z-16)/15)**1.5
            feel.data[i].co.y+=5*f
            feel.data[i].co.z-=3*f
    for k in me.shape_keys.key_blocks:print(k.name,k.value)
    if stage in (8,11):blink.value=1; feel.value=1
    if stage==9:watch.value=1
    b.context.view_layer.update()
if stage==10:
    audit=dict(vertices=len(me.vertices),triangles=len(me.polygons),groups=list(map(len,groups)),materials=list(colors),targets=[k.name for k in me.shape_keys.key_blocks],size=list(ob.dimensions))
    assert len(groups)==1 and len(me.vertices)<62000 and len(set(p.material_index for p in me.polygons))==9
    bm=bmesh.new();bm.from_mesh(me)
    audit['bad_edges']=sum(not e.is_manifold for e in bm.edges)
    assert not audit['bad_edges']
    bm.free()
    (d/'audit.json').write_text(json.dumps(audit,indent=2))
    b.ops.wm.save_as_mainfile(filepath=str(d/'Shell.blend'),compress=True)
    if 'publish' in sys.argv:
        out=d.parents[3]/'Assets/ChudSelect/Resources/Titan/Shell.fbx'
        out.parent.mkdir(exist_ok=True)
        b.ops.export_scene.fbx(filepath=str(out),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_mesh_modifiers=False)

sc.render.engine='CYCLES';sc.cycles.samples=1
sc.render.resolution_x=720;sc.render.resolution_y=448
sc.world=b.data.worlds.new("Sky");sc.world.color=(.34,.31,.36)
b.ops.object.camera_add(location=(24,198,-10));cam=b.context.object
cam.rotation_euler=(V((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=58;sc.camera=cam
for loc,power,c in [((.8,.8,1),4,(1,.8,.55)),((-.7,-1,.6),6,(1,.6,.3))]:
    b.ops.object.light_add(type='SUN',location=loc)
    sun=b.context.object;sun.rotation_euler=(-V(loc)).to_track_quat('-Z','Y').to_euler()
    sun.data.energy=power;sun.data.color=c
sc.render.filepath=str(d/f'pass{stage:02}.png')
b.ops.render.render(write_still=True)







