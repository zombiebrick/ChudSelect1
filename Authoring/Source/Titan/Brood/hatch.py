import bpy as b,bmesh,sys,json
from pathlib import Path
from mathutils import Vector as V
from math import *
d=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
verts=[];colors=[];faces=[];tags=[]
jade=(.045,.42,.27,1)
edge=(.38,.68,.23,1)
ink=(.022,.052,.062,1)
tooth=(1,.79,.36,1)
fire=(1,.85,.032,0)
red=(.48,.047,.035,1)
def strip(rows,n=10,tag=''):
    start=len(verts)
    for j,(x,y,z,w,h,c) in enumerate(rows):
        for i in range(n):
            t=tau*i/n
            verts.append((x+w*cos(t),y,z+h*sin(t)))
            colors.append((*[r*(.74+.26*sin(t)) for r in c[:3]],c[3]));tags.append(tag)
            a=start+j*n+i;k=start+j*n+(i+1)%n
            if j:faces.append((a,k,k-n,a-n))
    faces.extend([tuple(range(start,start+n)),tuple(reversed(range(len(verts)-n,len(verts))))])
def rod(points,c,tag='',tip=None):
    # local frames follow the leg, rather than the longitudinal axis
    base=len(verts)
    strip([(x,y,z,r,r,tip if tip and i>=len(points)-2 else c) for i,(x,y,z,r) in enumerate(points)],7,tag)
    for j,p in enumerate(points):
        axis=V(points[min(j+1,len(points)-1)][:3])-V(points[max(j-1,0)][:3])
        rot=V((0,1,0)).rotation_difference(axis.normalized()).normalized()
        origin=V(p[:3])
        for i in range(base+j*7,base+(j+1)*7):
            verts[i]=tuple(origin+rot@(V(verts[i])-origin))
for j in range(5):
    y=.25-j*.205;r=.4-.046*j;z=.39-.024*j
    strip([(0,y+t,z,r*a,r*h,c) for t,a,h,c in [(-.234,.85,.62,edge),(-.207,1.12,.84,edge),(-.168,1.17,.93,jade),(-.06,.95,.81,jade),(.024,.84,.67,ink)]],12)
    rod([(0,y-.114,z+r*.68,.075),(0,y-.305,z+r*1.13,.006)],jade)
strip([(0,.1,.385,.31,.29,ink),(0,.29,.41,.384,.334,jade),(0,.43,.43,.34,.25,jade),(0,.54,.42,.251,.095,ink)],12)
strip([(0,.25,.33,.28,.144,ink),(0,.463,.301,.31,.118,red),(0,.55,.272,.246,.082,ink)],10,'jaw')
for i in range(-2,3):
    x=i*.09
    rod([(x,.54,.421,.049),(x,.555,.296 if abs(i)!=2 else .23,.003)],tooth)
    rod([(x+.026,.549,.263,.036),(x,.56,.355,.002)],tooth,'jaw')
for sign in (-1,1):
    def side(points,c,tag='',tip=None):rod([(x*sign,y,z,w) for x,y,z,w in points],c,tag,tip)
    side([(.14,.411,.54,.105),(.185,.492,.535,.087),(.196,.53,.54,.037)],ink,tip=fire)
    side([(.045,.508,.542,.026),(.22,.472,.635,.05),(.36,.317,.65,.02)],ink)
    side([(.15,.29,.602,.042),(.24,.37,.822,.028),(.34,.5,.878,.039),(.419,.574,.922,.049),(.50,.628,.926,.003)],ink,'feel',fire)
    for j in range(4):
        t=.27-j*.192;u=.24-j*.16
        side([(.184,t,.329,.059),(.42,t+u*.56,.319,.082),(.565,t+u,.462,.07),(.636,t+u,.33,.051),(.74,t+u*1.18,.007,.008)],ink,'left' if sign*(-1)**j>0 else 'right',jade)
m=b.data.meshes.new('Chitin')
m.from_pydata(verts,[],faces);assert not m.validate()
bm=bmesh.new();bm.from_mesh(m)
assert all(e.is_manifold for e in bm.edges)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
col=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
for i,v in enumerate(colors):col.data[i].color=v
o=b.data.objects.new('Hatchling',m)
s.collection.objects.link(o)
mat=b.data.materials.new('Chitin');mat.use_nodes=True
tree=mat.node_tree
tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
m.materials.append(mat)
o.shape_key_add(name='Basis')
for name in ('Roll','Twist','Left','Right','Gape'):
    key=o.shape_key_add(name=name,from_mix=False)
    key.slider_min=-1;key.value=0
    for p,t in zip(key.data,tags):
        x,y,z=p.co
        if name in ('Roll','Twist'):
            u=max(0,.31-y)
            p.co.x+=(.011+.147*u)*sin(5*y+(pi/2 if name=='Roll' else 0))
            if t=='feel':p.co.z+=(z-.66)*.29*(1 if x>0 else -1)
        if t==name.lower():
            w=max(0,min(1,(abs(x)-.384)/.35))
            p.co.z+=w*.149;p.co.y+=w*.204
        if name=='Gape' and t=='jaw':
            p.co.z-=max(0,y-.207)*.59
b.context.view_layer.objects.active=o;o.select_set(True);b.context.view_layer.update()
print('coords',max(verts),max(v.co.x for v in m.vertices),[(k.name,k.value,max(p.co.x for p in k.data)) for k in m.shape_keys.key_blocks]);data=dict(verts=len(verts),tris=len(m.loop_triangles),keys=m.shape_keys.key_blocks.keys(),dims=list(o.dimensions))
(d/'audit.json').write_text(json.dumps(data,indent=2));print(data)
assert data['tris']<4000 and 1.4<data['dims'][0]<1.6
if 'publish' in sys.argv:
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Hatchling.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},use_mesh_modifiers=False,bake_anim=False,colors_type='LINEAR')
s.world=b.data.worlds.new('Dusk');s.world.color=(.29,.205,.139)
b.ops.object.camera_add(location=(2.18,2.7,1.67))
cam=s.camera=b.context.object
cam.rotation_euler=(V((0,0,.39))-cam.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='AREA',location=(.81,1.2,3))
b.context.object.data.energy=144
s.render.engine='CYCLES';s.cycles.samples=6;s.render.resolution_x=530;s.render.resolution_y=385;s.render.resolution_percentage=100
b.ops.wm.save_as_mainfile(filepath=str(d/'Hatchling.blend'))
for name in ('Rest','Bite'):
    if name=='Bite':
        for k in ('Roll','Left','Gape'):m.shape_keys.key_blocks[k].value=1
    s.render.filepath=str(d/(name+'.png'));b.ops.render.render(write_still=True)
