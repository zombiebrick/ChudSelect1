import bpy as b,bmesh,sys,json
from pathlib import Path
from mathutils import Vector as V
from mathutils import Matrix
from math import *
d=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
red='cinder' in sys.argv
model='Cinder' if red else 'Hatchling'
build=d.parents[2]/'Build'/('Cinder' if red else 'Brood')
build.mkdir(exist_ok=True,parents=True)
s.cycles.samples=8
verts=[];colors=[];faces=[];tags=[]
jade=(.027,.236,.181,1)
edge=(.168,.49,.223,1)
ink=(.009,.041,.052,1)
fire=(1,.85,.032,0)
amber=(.6,.31,.033,1)
if red:
    jade=(.87,.039,.012,1)
    edge=(1,.275,.022,1)
    ink=(.112,.009,.017,1)
    fire=(1,.381,.047,.69)
def strip(rows,n=14,tag=''):
    start=len(verts)
    for j,(x,y,z,w,h,c) in enumerate(rows):
        for i in range(n):
            t=tau*i/n
            verts.append((x+w*cos(t),y,z+h*sin(t)))
            colors.append((*[r*(.69+.31*sin(t)) for r in c[:3]],c[3]));tags.append(tag)
            a=start+j*n+i;k=start+j*n+(i+1)%n
            if j:faces.append((a,k,k-n,a-n))
    faces.extend([tuple(range(start,start+n)),tuple(reversed(range(len(verts)-n,len(verts))))])
def rod(points,tag='',n=9):
    if red and tag in ('left','right'):n=6
    if tag in ('crown','sabre','fan'):n=6
    # Parallel transport the ring axes past the knee.
    base=len(verts)
    strip([(x,y,z,r,r,c) for x,y,z,r,c in points],n,tag)
    tangent=V((0,0,1))
    for j,p in enumerate(points):
        axis=(V(points[min(j+1,len(points)-1)][:3])-V(points[max(j-1,0)][:3])).normalized()
        tangent=(tangent-axis*tangent.dot(axis)).normalized()
        cross=axis.cross(tangent)
        origin=V(p[:3])
        for i in range(base+j*n,base+(j+1)*n):
            x,_,z=V(verts[i])-origin
            verts[i]=tuple(origin+tangent*x+cross*z)
# Overlapping scutes with swept points and bright, scalloped trailing rims.
for j in range(5):
    y=.232-j*.191;r=.414-.048*j;z=.389-.022*j
    start=len(verts)
    strip([(0,y+t,z,r*a,r*h,c) for t,a,h,c in [(-.247,.84,.62,ink),(-.216,1.1,.84,edge),(-.193,1.12,.91,jade),(-.115,1.06,.94,jade),(-.06,.95,.87,jade),(.04,.76,.59,ink)]],20)
    for i in range(start,len(verts)):
        x,q,h=verts[i]
        crest=max(0,(h-z)/r)
        swept=(abs(x)/r)**5
        verts[i]=(x,q-.105*swept,h+.066*crest**8-.043*swept)
    rod([(0,y-.115,z+r*.76,.074,jade),(0,y-.19,z+r*.99,.061,jade),(0,y-.276,z+r*1.13,.033,edge),(0,y-.368,z+r*1.2,.003,amber)])
# Split the painted mask along the bite line into independently hinged jaws.
head=len(verts)
first=len(faces)
N=32
for j,(q,r) in enumerate([(.065,.79),(.197,.99),(.313,1.04),(.417,1),(.485,.92),(.537,.8),(.577,.65),(.609,.48),(.628,.32),(.639,.16)]):
    for i in range(N):
        a=tau*i/N
        x=copysign(abs(cos(a))**.79,cos(a))*r
        z=copysign(abs(sin(a))**.85,sin(a))*r
        verts.append((.37*x*(1+.09*z),q-.077*z,.439+.306*z+.058*(q-.2)))
        colors.append((.008,.051,.062,1) if j>=3 else (.015,.096,.108,1))
        tags.append('jaw')
        u=head+j*N+i;v=head+j*N+(i+1)%N
        if j:faces.append((u,v,v-N,u-N))
faces.append(tuple(range(head,head+N)))
center=len(verts)
verts.append((0,.642,.439));colors.append(ink);tags.append('jaw')
for i in range(N):
    faces.append((center,center-N+i,center-N+(i+1)%N))
original=faces[first:]
del faces[first:]
def height(i):
    x,y,z=verts[i]
    return z-.058*y-.329
for sign,tag in [(1,'skull'),(-1,'jaw')]:
    seam={}
    for poly in original:
        out=[]
        for i,j in zip(poly,poly[1:]+poly[:1]):
            if height(i)*sign>0:
                tags[i]=tag
                out.append(i)
            if height(i)*height(j)<0:
                key=tuple(sorted((i,j)))
                if key not in seam:
                    seam[key]=len(verts)
                    verts.append(tuple(V(verts[i]).lerp(V(verts[j]),height(i)/(height(i)-height(j)))))
                    colors.append((.025,.005,.012,1));tags.append(tag)
                out.append(seam[key])
        if len(out)>=3:faces.append(tuple(out))
center=len(verts)-1
for i in range(-4,5):
    x=i*.057
    y=.605-.088*(i/4)**2
    sign=1 if i%2==0 else -1
    rod([(x,y,.36+.021*sign,.032,(.29,.059,.026,1)),
         (x,y+.01,.36-.008*sign,.023,(.68,.42,.19,1)),
         (x,y,.36-sign*(.097 if abs(i)==4 else .069),.002,(1,.86,.56,1))],
        'fang' if sign>0 else 'tooth',7)
for sign in (-1,1):
    def side(points,tag=''):rod([(x*sign,y,z,w,c) for x,y,z,w,c in points],tag)
    side([(.14,.19,.663,.052,ink),(.209,.22,.735,.043,jade),(.255,.302,.831,.019,ink),(.294,.361,.865,.017,ink),(.33,.41,.882,.029,amber),(.369,.446,.917,.047,fire),(.435,.482,.974,.003,fire)],'feel')
    for j in range(4):
        t=.245-j*.194;u=.245-j*.179
        side([(.144,t,.315,.053,ink),(.33,t+u*.34,.295,.067,ink),(.449,t+u*.63,.357,.068,jade),(.514,t+u*.81,.457,.044,ink),(.545,t+u*.91,.48,.052,edge),(.596,t+u,.461,.067,jade),(.65,t+u*1.05,.372,.06,jade),(.708,t+u*1.09,.216,.036,ink),(.719,t+u*1.14,.106,.019,amber),(.748,t+u*1.23,.007,.005,ink)],'left' if sign*(-1)**j>0 else 'right')
    if red:
        # Split volcanic crown, scimitar tusks and overlapping shoulder flanges.
        side([(.20,.11,.584,.125,ink),(.28,.074,.724,.114,jade),(.36,-.03,.841,.093,edge),(.40,-.154,1.02,.058,jade),(.401,-.219,1.18,.023,amber),(.37,-.27,1.303,.003,fire)],'crown')
        side([(.23,.234,.357,.11,ink),(.391,.426,.325,.089,jade),(.427,.58,.354,.076,edge),(.389,.71,.425,.046,amber),(.31,.761,.51,.002,fire)],'sabre')
        for j in range(3):
            y=.046-.206*j
            side([(.26-.04*j,y,.521,.108,ink),(.377-.04*j,y-.07,.565,.11,jade),(.463-.04*j,y-.19,.648,.069,edge),(.541-.04*j,y-.292,.715,.003,amber)],'fan')
# Relief on the bridge, cheek pads and front of a large squared jaw.
for i in range(head,center+1):
    x,y,z=verts[i]
    relief=max(0,min(1,(y-.42)/.17))
    nose=.089*exp(-(x/.056)**2-((z-.443)/.083)**2)
    cheek=.02*exp(-((abs(x)-.18)/.122)**2-((z-.436)/.065)**2)
    verts[i]=(x,y+relief*(nose+cheek),z)
# Spectacles are dark polished chitin following the cheeks. Join them to the
# skull tag for the bite deformation. All the fittings share the same mesh.
brass=(.35,.45,.067,1)
frame=(.005,.014,.018,1)
for sign in (-1,1):
    lens=[(.042,.648,.506),(.055,.646,.492),(.212,.578,.488),
          (.235,.563,.496),(.244,.543,.571),(.227,.561,.586),
          (.057,.626,.584),(.043,.636,.575),(.042,.648,.506)]
    rod([(x*sign,y,z,.011,frame) for x,y,z in lens],'skull',7)
    rod([(sign*x,y,z,w,c) for x,y,z,w,c in [
        (.233,.556,.562,.013,frame),(.291,.494,.557,.015,frame),(.356,.395,.545,.018,brass),
        (.374,.264,.542,.011,frame)]],'skull',6)
    rod([(sign*.30,.446,.352,.039,ink),(sign*.30,.486,.352,.047,brass),
         (sign*.30,.517,.352,.029,brass),(sign*.30,.529,.352,.006,edge)],'skull',9)
rod([(-.045,.634,.563,.011,frame),(0,.665,.573,.012,frame),(.045,.634,.563,.011,frame)],'skull',7)
m=b.data.meshes.new('Chitin')
m.from_pydata(verts,[],faces);assert not m.validate()
bm=bmesh.new();bm.from_mesh(m)
caps=bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary])['faces']
assert len(caps)==2
for f in caps:f.material_index=1
assert all(e.is_manifold for e in bm.edges)
pieces={}
for v in bm.verts:
    if v.index in pieces:continue
    pending=[v]
    while pending:
        q=pending.pop()
        if q.index in pieces:continue
        pieces[q.index]=v.index
        pending.extend(e.other_vert(q) for e in q.link_edges)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
uv=m.uv_layers.new(name='Face',do_init=False)
# Unpainted fittings must never receive Blender's default square UVs.
for corner in uv.data:corner.uv=(0,0)
for poly in m.polygons:
    if poly.material_index:
        poly.material_index=0
        continue
    poly.use_smooth=True
    maskPoly=all(head+3*N<=i<=center for i in poly.vertices)
    for index in poly.loop_indices:
        loop=m.loops[index]
        i=loop.vertex_index
        x,y,z=verts[i]
        if maskPoly:
            # Rectify the larger lens of the actual three-quarter portrait
            # onto both sides so the bite line lands on the painted lips.
            px=514-abs(x)*395
            py=338-(z-.539)*590
            uv.data[loop.index].uv=(px/712,1-py/710)
        elif not red and (i<head or tags[i] in ('left','right')):
            u=.335+.097*sin(6*x+4*y)
            v=.574+.046*sin(10*y+5*z)
            uv.data[loop.index].uv=(u,v)
col=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
for i,v in enumerate(colors):col.data[i].color=v
o=b.data.objects.new(model,m)
s.collection.objects.link(o)
mat=b.data.materials.new('Chitin');mat.use_nodes=True
tree=mat.node_tree
tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
paint=d.parents[3]/'Assets/ChudSelect/Resources/Titan/ChuddlePortrait.png'
if paint.exists():
    tex=tree.nodes.new('ShaderNodeTexImage')
    tex.image=b.data.images.load(str(paint))
    tex.image.pack()
    mix=tree.nodes.new('ShaderNodeMixRGB')
    mask=m.attributes.new('FaceMask','FLOAT','CORNER')
    for i,loop in enumerate(m.uv_layers.active.data):
        u,v=loop.uv
        w=max(0,min(1,(min(u,v,1-u,1-v)-.01)/.12))
        mask.data[i].value=w*w*(3-2*w)
    attr=tree.nodes.new('ShaderNodeAttribute')
    attr.attribute_name='FaceMask'
    tree.links.new(attr.outputs['Fac'],mix.inputs[0])
    tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],mix.inputs[1])
    tree.links.new(tex.outputs[0],mix.inputs[2])
    tree.links.new(mix.outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
m.materials.append(mat)
o.shape_key_add(name='Basis')
for name in ('Roll','Twist','Left','Right','Gape','Breath','Coil','Strike','Flinch','Emerge','Burst'):
    key=o.shape_key_add(name=name,from_mix=False)
    key.slider_min=-1;key.value=0
    for idx,(p,t) in enumerate(zip(key.data,tags)):
        x,y,z=p.co
        if name in ('Roll','Twist'):
            u=max(0,.31-y)
            p.co.x+=(.011+.147*u)*sin(5*y+(pi/2 if name=='Roll' else 0))
            if t=='feel':p.co.z+=(z-.66)*.29*(1 if x>0 else -1)
        if t==name.lower():
            w=max(0,min(1,(abs(x)-.384)/.35))
            p.co.z+=w*.149;p.co.y+=w*.204
        face=t in ('jaw','skull','fang','tooth','feel')
        if name=='Gape' and face:
            pivot=V((0,.216,.34))
            p.co=pivot+Matrix.Rotation(-.405 if t in ('jaw','tooth') else .195,3,'X')@(p.co-pivot)
        if name=='Breath':
            p.co.z+=.074*z
            if t=='feel':p.co.y+=.11
        if name=='Coil':
            p.co.y-=.129 if face else .11*y
            p.co.z-=.12*z if face else .065*z
        if name=='Strike':
            p.co.y+=.162 if face else .18*y
            if t=='feel':p.co.z-=.087
        if name=='Flinch':
            if face:p.co+=V((.044,-.111,.066))
            else:p.co.x*=.89
        if name=='Emerge':
            p.co.x*=.59
            p.co.z*=1.24
        if red and t in ('sabre','fan','crown'):
            side=1 if x>0 else -1
            w=max(0,min(1,(y-.234)*2 if t=='sabre' else (z-.5)*1.8))
            if name=='Gape' and t=='sabre':p.co+=V((side*.154,-.043,-.17))*w
            if name=='Strike' and t=='sabre':p.co+=V((-side*.174,.254,.034))*w
            if name=='Coil':p.co+=V((side*.093,-.07,.054))*w
            if name=='Strike' and t=='crown':p.co+=V((0,.245,-.07))*w
            if name=='Breath' and t=='fan':p.co.x+=side*.068*w
        if name=='Burst':
            a=pieces[idx]*1.717
            p.co+=V((1.43*cos(a),1.43*sin(a),.15+.76*sin(5*a)))
b.context.view_layer.objects.active=o;o.select_set(True);b.context.view_layer.update()
print('coords',max(verts),max(v.co.x for v in m.vertices),[(k.name,k.value,max(p.co.x for p in k.data)) for k in m.shape_keys.key_blocks]);data=dict(verts=len(verts),tris=len(m.loop_triangles),keys=m.shape_keys.key_blocks.keys(),dims=list(o.dimensions))
(d/('Cinder.json' if red else 'audit.json')).write_text(json.dumps(data,indent=2),newline="\n");print(data)
assert data['tris']<5000 and 1.4<data['dims'][0]<1.6
if 'publish' in sys.argv:
    assert paint.exists()
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan'/(model+'.fbx')),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},use_mesh_modifiers=False,bake_anim=False,colors_type='LINEAR')
s.world=b.data.worlds.new('Dusk');s.world.color=(.29,.205,.139)
b.ops.object.camera_add(location=(.93,2.89,1.53))
cam=s.camera=b.context.object
cam.rotation_euler=(V((0,0,.39))-cam.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='AREA',location=(.81,1.2,3))
b.context.object.data.energy=128
b.ops.object.light_add(type='AREA',location=(-.9,2.5,.37))
b.context.object.data.energy=38
b.context.object.rotation_euler=(V((0,0,.4))-b.context.object.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='AREA',location=(-1,-1,2))
b.context.object.data.energy=104
b.context.object.data.color=(.6,.83,1)
b.context.object.rotation_euler=(V((0,0,.4))-b.context.object.location).to_track_quat('-Z','Y').to_euler()
s.render.engine='CYCLES';s.cycles.samples=8;s.render.use_persistent_data=True;s.render.resolution_x=530;s.render.resolution_y=385;s.render.resolution_percentage=100
b.ops.wm.save_as_mainfile(filepath=str(d/(model+'.blend')))
poses=[
    ('Rest',{},(.93,2.89,1.53)),
    ('Frontal',{'Breath':.44},(0,3.15,.77)),
    ('Left',{'Left':.94,'Twist':.38},(-1.63,2.64,1.4)),
    ('Right',{'Right':.94,'Roll':.58},(1.6,2.8,1.18)),
    ('Coil',{'Gape':.28,'Coil':.94},(-.25,2.91,.91)),
    ('Bite',{'Gape':1,'Strike':1},(.84,3.21,.76)),
    ('Flinch',{'Flinch':.91},(-1.2,2.91,.66)),
    ('Emerge',{'Emerge':.85,'Breath':.61},(1.85,2.9,1.21)),
    ('Rear',{'Roll':.84,'Twist':-.45},(1.67,-2.54,1.95)),
    ('Burst',{'Burst':1},(2.5,8.21,4.39))
]
if 'publish' not in sys.argv:
    for name,pose,eye in poses:
        if red:eye=tuple(a*1.19 for a in eye)
        cam.location=eye
        cam.rotation_euler=(V((0,0,.39))-cam.location).to_track_quat('-Z','Y').to_euler()
        for key in m.shape_keys.key_blocks:key.value=pose.get(key.name,0)
        s.render.filepath=str(build/(name+'.png'));b.ops.render.render(write_still=True)
        if 'quick' in sys.argv:break
