"""Blender 5.3 -b -noaudio 13-Warden.blend -P mog_style.py. All parts in metres."""
import bpy as b, numpy as np, struct, sys
from pathlib import Path
from math import *
from mathutils import Vector as V, Matrix as M
root=Path(__file__).resolve().parent
rig=b.data.objects['Regalia'];skin=b.data.objects['Crick']
rig.data.pose_position='REST'
scene=b.context.scene
scene.frame_set(1)
white=(.93,.949,.971,.31);ice=(.62,.731,.79,.64);silver=(.49,.524,.56,.86)
chrome=(.8,.845,.89,.86);ink=(.014,.023,.037,.38);dark=(.028,.009,.004,.26)
aqua=(.004,.38,.48,.66);gold=(.94,.562,.127,.86);shade=(.466,.206,.049,.81)
cognac=(.134,.041,.012,.27);ivory=(.782,.484,.196,.5);marble=(.34,.32,.31,.47)
def begin():
    global verts,faces,paint,smooth
    verts=[];faces=[];paint=[];smooth=[]
def add(p):
    verts.append(V(p));return len(verts)-1
def face(ids,c,sm=False):
    faces.append(ids);paint.append(c);smooth.append(sm)
def bridge(rows,c,sm=True):
    last=None
    for row in rows:
        ix=[add(v) for v in row]
        if last:
            for j in range(len(ix)):face([last[j-1],last[j],ix[j],ix[j-1]],c,sm)
        last=ix
def lathe(profile,c,n=48,offset=(0,0),aspect=1):
    bridge([[(offset[0]+r*cos(i*tau/n),offset[1]+r*sin(i*tau/n)*aspect,z)
             for i in range(n)] for z,r in profile],c)
def wire(path,r,c,n=6):
    rows=[];x=None
    path=list(map(V,path))
    for i,p in enumerate(path):
        d=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        x=d.orthogonal().normalized() if x is None else (x-d*d.dot(x)).normalized()
        y=d.cross(x)
        rows.append([p+r*(x*cos(j*tau/n)+y*sin(j*tau/n)) for j in range(n)])
    bridge(rows,c)
def finish(name):
    mesh=b.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces);mesh.update()
    o=b.data.objects.new(name,mesh);scene.collection.objects.link(o)
    mesh.polygons.foreach_set('use_smooth',np.array(smooth,dtype=bool))
    attr=mesh.color_attributes.new(name='Color',domain='CORNER',type='FLOAT_COLOR')
    attr.data.foreach_set('color',np.repeat(paint,[len(f) for f in faces],axis=0).astype('f').ravel())
    mesh.materials.append(skin.data.materials[0])
    return o
def letters(text,center,width,height,c,warp,serif=False):
    cr=b.data.curves.new('Stamp','FONT');cr.body=text;cr.resolution_u=3;cr.align_x='CENTER'
    cr.font=b.data.fonts.load('C:/Windows/Fonts/'+('timesbd.ttf' if serif else 'impact.ttf'),check_existing=True)
    tmp=b.data.objects.new('Stamp',cr);scene.collection.objects.link(tmp)
    b.context.view_layer.update()
    mesh=tmp.to_mesh()
    pts=np.array([tuple(v.co) for v in mesh.vertices])
    pts=(pts-pts.min(0))/np.maximum(pts.max(0)-pts.min(0),.000001)-.5
    ix=[add(warp(center[0]+width*x,center[1]+height*y)) for x,y,z in pts]
    for f in mesh.polygons:face([ix[j] for j in f.vertices],c)
    tmp.to_mesh_clear();b.data.objects.remove(tmp,do_unlink=True)
def can(x,z,r=.1035):
    return (r*sin(x/.102),-r*cos(x/.102),z)
begin()
lathe([(-.212,.001),(-.2125,.076),(-.21,.082),(-.195,.088),(-.185,.101)],silver)
lathe([(-.185,.101)]+[(z,.102) for z in np.linspace(-.18,.168,49)]+[(.179,.1),(.193,.09),(.202,.088)],white)
lathe([(.2,.088),(.202,.091),(.211,.091),(.2125,.089),(.212,.085),(.204,.083),(.203,.001)],chrome)
lathe([(.203,.079),(.204,.079),(.204,.0001)],silver)
lathe([(.204,.021),(.205,.021),(.205,.001)],ink,28,(0,.045),1.39)
seal=len(verts)
lathe([(.205,.021),(.206,.021),(.206,.0001)],chrome,28,(0,.045),1.39)
tab=len(verts)
lathe([(.206,.017),(.208,.018),(.211,.017),(.211,.012),(.206,.012)],aqua,32,(0,-.02),1.68)
lathe([(.206,.017),(.208,.018),(.209,.001)],aqua,24,(0,.008),.8)
endtab=len(verts)
lathe([(.209,.006),(.212,.005),(.212,.001)],chrome,18,(0,.001))
drink=finish('Ultra')
# Cylindrical projection of the supplied front photograph on both halves.
label=b.data.materials.new('White Ultra')
label.use_nodes=True
tex=label.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=b.data.images.load(str(root.parents[2]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/UltraWhite.png'))
tex.image.pack()
pbr=label.node_tree.nodes.get('Principled BSDF')
label.node_tree.links.new(tex.outputs[0],pbr.inputs['Base Color'])
drink.data.materials.append(label)
uv=drink.data.uv_layers.new(name='Ultra')
for f,c in zip(drink.data.polygons,paint):
    if c!=white:continue
    f.material_index=1
    sign=1 if f.center.y<0 else -1
    for i in f.loop_indices:
        x,y,z=verts[drink.data.loops[i].vertex_index]
        u=.498+sign*x/.102*(.456+.091*(1-(x/.102)**2))
        # Preserve the original photograph and fit the claw and name above the fist.
        v=np.interp(z,[-.185,-.082,-.04,.003,.154,.183,.202],[.033,.151,.235,.329,.796,.921,.949])
        uv.data[i].uv=(u,v)
drink.shape_key_add(name='Basis')
opened=drink.shape_key_add(name='Open')
for i in range(seal,tab):
    x,y,z=verts[i];opened.data[i].co=(x,.016+(y-.016)*.2,z-.93*(y-.016))
for i in range(tab,endtab):
    x,y,z=verts[i];opened.data[i].co=(x,y,z-y*.05)
crushed=drink.shape_key_add(name='Crush')
for i,p in enumerate(opened.data):
    x,y,z=p.co
    a=atan2(y,x)
    # Stack six opposed folds, rolling their seams around the circumference.
    # The rigid end plates keep their silhouette as the side wall buckles.
    h=max(-1,min(1,z/.181))
    fold=min(1,4*(1-abs(h)))
    wave=h*3*pi+.78*sin(3*a+h*4)+.27*cos(8*a-1)
    ridge=asin(.999*cos(wave))*2/pi
    buckle=.31*ridge+.16*cos(5*a+4*h)+.08*sin(11*a-5*h)
    r=1+fold*(buckle-.12)
    twist=.28*h+.12*fold*sin(wave)
    rx=x*cos(twist)-y*sin(twist)
    ry=x*sin(twist)+y*cos(twist)
    crushed.data[i].co=(rx*r*1.075+.022*h,ry*r*1.022-.014*h,
                        .115+z*.228+fold*.008*sin(wave)+x*.058)
for k,frames in [(opened,[(0,0),(20,0),(22,1),(82,1),(89,0)]),(crushed,[(0,0),(82,0),(89,1)])]:
    for f,v in frames:k.value=v;k.keyframe_insert(data_path='value',frame=f)
# Interlocked gold and bronze chain with inset black enamel pendant.
begin()
for j in range(-9,10):
    a=j/9;center=V((.435*a,-.541+.305*a*a,2.508+.37*a*a))
    tangent=V((.435,.61*a,.74*a)).normalized()
    normal=tangent.cross(V((0,-1,0))).normalized()
    normal=M.Rotation((j%2-.5)*1.11,3,tangent)@normal
    wire([center+tangent*(.047+.026*a*a)*cos(t)+normal*.037*sin(t)
          for t in np.linspace(0,tau,17)],.014,gold if j%2 else shade,7)
def pendant(x,z):return (x,-.59,z)
for size,c,y in [(.151,gold,-.56),(.138,ink,-.574)]:
    face([add((size*cos(a),y,2.403+size*sin(a))) for a in np.linspace(0,tau,9)[:-1]],c)
letters('L',(-.03,2.38),.121,.148,gold,pendant,True)
letters('V',(.029,2.433),.161,.132,gold,lambda x,z:(x,-.594,z),True)
chain=finish('Chain')
# Leather waist cinch with embossed monograms, quatrefoils and polished piping.
begin()
def belt(a,z,d=0):return ((.528+d)*sin(a),-(.421+d)*cos(a),z)
for z,h,c,d in [(1.933,.119,dark,0),(1.933,.103,cognac,.003),(1.823,.006,gold,.006),(2.043,.006,gold,.006)]:
    bridge([[belt(i*tau/72,height,d) for i in range(72)] for height in [z-h,z+h]],c)
for i in range(-8,9):
    a=i*.183
    if i==0:
        for x,w,z,h,c in [(0,.178,1.933,.133,gold),(0,.168,1.933,.119,dark)]:
            face([add((u,-.462 if c==gold else -.468,v)) for u,v in [(x-w,z-h),(x+w,z-h),(x+w,z+h),(x-w,z+h)]],c)
        letters('L',(-.046,1.909),.156,.15,gold,lambda x,z:(x,-.476,z),True)
        letters('V',(.039,1.961),.178,.148,gold,lambda x,z:(x,-.48,z),True)
    elif i%2:
        for z in [1.889,1.976]:
            face([add(belt(a+(.041+.019*cos(4*t))*cos(t),z+(.025+.01*cos(4*t))*sin(t),.008))
                  for t in np.linspace(0,tau,17)[:-1]],ivory)
    else:
        letters('L',(-.032,1.916),.111,.085,ivory,lambda x,z:belt(a+x,z,.009),True)
        letters('V',(.021,1.952),.121,.081,ivory,lambda x,z:belt(a+x,z,.01),True)
cinch=finish('Cinch')
# A contiguous raised copy of the lower marble face, feathered into the cheeks.
begin()
mesh=skin.data
hs=skin.vertex_groups['Helm'].index
lookup={}
for v in mesh.vertices:
    if v.groups[0].group!=hs or v.co.z>3.134:continue
    x,y,z=v.co
    f=min(1,max(0,(3.132-z)/.059))*min(1,max(0,(-y+.046)/.094))
    # Square off the angle below the cheek and chisel a more pronounced chin.
    d=f*max(0,1-abs(z-3.019)/.107)
    lookup[v.index]=add((x*(.976+.37*d),y*(.976+.068*f)-.017*d,z-.038*d-.009*f))
for poly in mesh.polygons:
    if all(v in lookup for v in poly.vertices):face([lookup[i] for i in poly.vertices],marble,True)
jaw=finish('Jaw')
b.context.preferences.filepaths.save_version=0
scene.frame_set(0)
b.ops.wm.save_as_mainfile(filepath=str(root/'MogStyle.blend'))
def xyz(v):return -v.x,v.z,-v.y
raw=bytearray()
for obj in [drink,chain,cinch,jaw]:
    mesh=obj.data
    mesh.calc_loop_triangles()
    table={};ix=[]
    for tri in mesh.loop_triangles:
        for j in tri.loops:
            i=mesh.loops[j].vertex_index
            p=mesh.vertices[i].co
            n=mesh.corner_normals[j].vector
            color=mesh.color_attributes['Color'].data[j].color
            rec=struct.pack('<6f4B',*xyz(p),*xyz(n),*[round(x*255) for x in color])
            if obj==drink:
                rec+=struct.pack('<8f',*mesh.uv_layers[0].data[j].uv,*xyz(opened.data[i].co),*xyz(crushed.data[i].co))
            ix.append(table.setdefault(rec,len(table)))
    print(obj.name,len(table),len(ix)//3,flush=True)
    assert 0<len(table)<65535
    raw+=struct.pack('<ii',len(table),len(ix))+b''.join(table)+np.array(ix,dtype='<u2').tobytes()
(root/'MogStyle.bytes').write_bytes(raw)
sys.path.insert(0,str(root))
import royal_studio
royal_studio.out=root/'Refined';royal_studio.studio()
scene.cycles.samples=3
drink.location=(0,-2,2)
for frame in [0,90]:
    scene.frame_set(frame)
    royal_studio.render('Can'+str(frame),392,520,.59,(0,-2,2),(0,-10,3))
drink.hide_render=True
royal_studio.render('Style',550,625,2.12,(0,-.15,2.649),(1,-10,.65))



