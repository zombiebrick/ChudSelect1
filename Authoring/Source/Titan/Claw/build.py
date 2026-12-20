"""Run blender -b --factory-startup -P build.py -- 1 2 3 4 5 6 7 8 9 10 11 12
Final revision writes the editable asset and FBX in this folder. Inspect before copying."""
from pathlib import Path
from math import pi,tau,sin,cos,exp,sqrt
import sys,json
import numpy as n
import bpy as b, bmesh
from mathutils import Vector
here=Path(__file__).resolve().parent
b.context.preferences.filepaths.save_version=0

def profile(x,a,s):
    # Each tine starts at the same equatorial chord. The two D sections
    # round over into keels, with their own rake and tooth spacing.
    c=cos(a); h=sin(a)
    t=max(0,(x-11)/19)
    if not s:
        w=3.8+1.1*sin(pi*x/12)
        r=4.5+1.5*sin(pi*x/13)
        y=w*c
        z=r*h
    else:
        u=min(1,t*9)
        rake=t**1.4
        g=(1-exp(-t*5))*(4.45-2.45*t**4)
        if s<0:g*=.77
        r=(4.5+1.5*sin(pi*11/13))*(1-t)**.66
        w=(3.8+1.1*sin(pi*11/12))*(1-t)**.65
        if s<0:r*=1-.32*u
        y=w*c*(1-.42*u)
        z=s*(g+r*((1-u)*max(0,h)+u*(.5+.5*h)))
        if rev>=3:
            teeth=max(0,cos(x*3.6+.24*sin(3*x)+s*1.42))**2
            z-=s*.78*teeth*max(0,-h)**8*u*(1-t**2)
        if rev>=4:
            y+=s*.56*sin(t*pi)
            z+=s*max(0,h)**8*max(0,cos(2*x+s))**7*.68*(1-t)*u
    if rev>=2:
        # Raised, scalloped plates and recessed overlapping margins
        p=x/3.42+.16*sin(2.3*x)*.2+.18*cos(3*a+.22*x)+.15*sin(a)
        d=p-round(p)
        scale=1+.048*cos(a*6+.36*x)+.055*sin(a*3-.29*x)
        scale+=.05*sin(6*d)-.067*exp(-170*d*d)
        if rev>=9:scale+=.035*abs(sin(6*a+x*.4))-.036*exp(-680*d*d)
        scale+=.013*sin(14*a+2*x)*cos(x*3+a)
        fade=min(1,abs(x-11)*1.4)
        y*=1+fade*(scale-1)
        z*=1+fade*(scale-1)*(1-t)
    return (-x,y,z)

def geometry():
    verts=[];faces=[];uv=[];delta=[]
    def point(x,a,s):
        verts.append(profile(x,a,s))
        delta.append(-s*max(0,(x-11)/19)**1.8*1.68)
        return len(verts)-1
    def strip(A,B,tx,bx,j):
        for i in range(len(A)):
            k=(i+1)%len(A)
            faces.append((A[i],A[k],B[k],B[i]))
            u0=.0125+i*.975/len(A);u1=.0125+(i+1)*.975/len(A)
            v0=(j+.024+tx*.952)/3;v1=(j+.024+bx*.952)/3
            uv.extend(((u0,v0),(u1,v0),(u1,v1),(u0,v1)))
    N=48
    for l in range(89):
        B=[point(l/8,i*pi/N,0) for i in range(N*2)]
        if l:strip(A,B,(l-1)/88,l/88,0)
        else:
            faces.append(tuple(B))
            uv.extend((.5+.2*cos(i*pi/N),.004+.003*sin(i*pi/N)) for i in range(2*N))
        A=B
    # Share inner vertices so the shell has no floating pieces.
    seam=[point(11,pi+i*pi/N,1) for i in range(1,N)]
    for j,s in ((1,1),(2,-1)):
        B=[A[(s*i)%(2*N)] for i in range(N+1)]+seam
        for l in range(1,153):
            C=[point(11+18.98*l/152,i*pi/N,s) for i in range(N*2)]
            strip(B,C,(l-1)/152,l/152,j)
            B=C
        faces.append(tuple(B))
        uv.extend((.5+.2*cos(i*pi/N),j/3+.329+.003*sin(i*pi/N)) for i in range(2*N))
    m=b.data.meshes.new('Tidal vice')
    m.from_pydata(verts,[],faces)
    m.uv_layers.new().data.foreach_set('uv',n.array(uv,dtype='f').ravel())
    bm=bmesh.new();bm.from_mesh(m)
    assert all(e.is_manifold for e in bm.edges)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if bm.calc_volume(signed=True)<0:bm.faces.ensure_lookup_table();bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    bm.to_mesh(m);bm.free()
    for p in m.polygons:p.use_smooth=len(p.vertices)==4
    o=b.data.objects.new('Chuddle Pincer',m)
    scene.collection.objects.link(o)
    b.context.view_layer.objects.active=o
    o.select_set(True)
    o.shape_key_add(name='Basis')
    k=o.shape_key_add(name='Close')
    for i,d in enumerate(delta):k.data[i].co.z+=d
    if rev>=9:k.value=0
    return o

def paint(mat):
    w=2048 if rev>=7 else 1024
    height=w*3//2
    rng=n.random.default_rng(9182)
    image=b.data.images.new('ClawPaint',width=w,height=height)
    pixels=n.ones((height,w,4),dtype='f')
    def clamp(a):return n.clip(a,0,1)
    for j in range(3):
        u,v=n.meshgrid(n.linspace(0,1,w,dtype='f'),n.linspace(0,1,height//3,dtype='f'))
        a=(u-.0125)/.975*tau
        x=(v-.024)/.952*(19 if j else 11)+(11 if j else 0)
        p=x/3.42+.032*n.sin(2.3*x)+.18*n.cos(3*a+.22*x)+.15*n.sin(a)
        d=p-n.round(p)
        fine=rng.random(x.shape,dtype='f')
        def noise(size):
            f=rng.random((size+1,size+1),dtype='f')
            i=(u*size*.99999).astype(int);h=(v*size*.99999).astype(int)
            q=u*size-i;r=v*size-h
            return ((1-r)*((1-q)*f[i,h]+q*f[i+1,h])+r*((1-q)*f[i,h+1]+q*f[i+1,h+1])).astype('f')
        grain=noise(18)*.43+noise(64)*.29+noise(230)*.19+.09*fine
        light=clamp(.1+.35*n.sin(3*a-x*.4)+.22*n.cos(6*a+.36*x)+grain)
        rgb=n.array([20,44,42],dtype='f')+n.array([46,77,58],dtype='f')*light[:,:,None]
        def coat(color,mask):
            rgb[:]+= (n.array(color,dtype='f')-rgb)*clamp(mask)[:,:,None]
        if rev>=5:
            coat([13,30,30],1-n.abs(d)*15)
            coat([161,151,78],(.018-n.abs(d-.084))*48)
            tip=clamp((x-23)/6+(grain-.5)*.85)
            if j:tip=clamp(tip+.34*n.maximum(0,-n.sin(a))**8)
            coat([230,171,45],tip)
            coat([255,227,98],(x-28)*.46)
        if rev>=6:
            coat([241,192,101],(grain+.15*fine+.18*n.cos(6*a+.36*x)-.93)*13)
            if rev>=9:coat([255,220,159],(fine+.18*grain+.08*n.sin(40*a+9*x)-1.115)*12)
            rgb*= (.62+.64*grain+.15*fine)[:,:,None]
        pixels[j*height//3:(j+1)*height//3,:,:3]=clamp(rgb/255)**(1 if rev>=9 else 2.2)
    if rev>=11:
        # Periodic crossfade at each island's angular wrap, including mip gutters.
        offset=round(w*.975)
        for i in range(w-offset):
            f=.5-.5*cos(pi*i/(w-offset))
            pixels[:,i]=pixels[:,offset+i]=pixels[:,i]*f+pixels[:,offset+i]*(1-f)
    image.pixels.foreach_set(pixels.ravel());image.update()
    image.filepath_raw=str(here/'ClawPaint.png');image.file_format='PNG';image.save();image.pack()
    tex=mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image=image
    mat.node_tree.links.new(tex.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])

def light(name,p,energy,color):
    b.ops.object.light_add(type='AREA',location=p)
    o=b.context.object;o.data.energy=energy;o.data.color=color;o.data.size=14
    o.rotation_euler=(Vector((-16,0,0))-o.location).to_track_quat('-Z','Y').to_euler()
for rev in map(int,sys.argv[sys.argv.index('--')+1:]):
    b.ops.wm.read_factory_settings(use_empty=True)
    scene=b.context.scene
    scene.world=b.data.worlds.new('Apricot')
    scene.world.color=(.28,.17,.13)
    scene.render.engine='CYCLES'
    scene.cycles.samples=3;scene.cycles.use_denoising=True
    scene.render.resolution_x=800;scene.render.resolution_y=440
    scene.render.resolution_percentage=100
    o=geometry()
    mat=b.data.materials.new('Verdigris');mat.use_nodes=True
    bs=mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs[0].default_value=(.042,.137,.09,1)
    bs.inputs['Metallic'].default_value=.25;bs.inputs['Roughness'].default_value=.55
    if rev>=4:paint(mat)
    o.data.materials.append(mat)
    light('Sunset',(-27,-7,15),10400,(1,.66,.27))
    light('Sky',(-15,18,12),5900,(.76,.85,1))
    b.ops.object.camera_add(location=(-17,50,1))
    cam=scene.camera=b.context.object
    cam.data.lens=53
    cam.rotation_euler=(Vector((-15,0,0))-cam.location).to_track_quat('-Z','Y').to_euler()
    if rev in (8,10,12):o.data.shape_keys.key_blocks[1].value=1
    scene.render.filepath=str(here/f'Pass{rev}.png')
    b.ops.render.render(write_still=True)
    if rev==11:
        b.ops.object.select_all(action='DESELECT')
        o.select_set(True);b.context.view_layer.objects.active=o
        b.ops.wm.save_as_mainfile(filepath=str(here/'Claw.blend'))
        b.ops.export_scene.fbx(filepath=str(here/'Claw.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_mesh_modifiers=False,path_mode='STRIP')
        (here/'audit.json').write_text(json.dumps(dict(vertices=len(o.data.vertices),triangles=sum(len(p.vertices)-2 for p in o.data.polygons),bounds=list(o.dimensions),manifold=True,shapes=o.data.shape_keys.key_blocks.keys()),indent=2))


