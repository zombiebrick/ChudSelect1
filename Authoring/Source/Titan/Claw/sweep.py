"""Cathedral sweep. Preserve the catch cap and the existing Close channel."""
import bpy as b,bmesh,json,sys,random
from mathutils import Vector as V, Euler
from math import *
from pathlib import Path
d=Path(__file__).resolve().parent
out=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.open_mainfile(filepath=str(d/'Claw.blend'))
b.context.preferences.filepaths.save_version=0
sc=b.context.scene
o=next(o for o in sc.objects if o.type=='MESH')
def sat(x):return max(0,min(1,x))
def ramp(t):return sat(t)**2*(3-2*sat(t))
def export(o,name):
    b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
    bm=bmesh.new();bm.from_mesh(o.data)
    stats=dict(vertices=len(bm.verts),triangles=sum(len(f.verts)-2 for f in bm.faces),badEdges=sum(not e.is_manifold for e in bm.edges),shapes=o.data.shape_keys.key_blocks.keys())
    assert stats['badEdges']==0
    print(name,stats)
    (d/(name+'Sweep.json')).write_text(json.dumps(stats,indent=2))
    bm.free()
    if name=='Claw' or 'publish' in sys.argv:
        b.ops.export_scene.fbx(filepath=str((out if 'publish' in sys.argv else d)/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_mesh_modifiers=False,path_mode='STRIP')
# Split the original profile along its existing radial bands. Keep the palm
# seam, UV winding, distal pivots and index order shared by every shape.
keys=o.data.shape_keys.key_blocks
close=keys['Close']
k=o.shape_key_add(name='Crush',from_mix=False)
assert len(k.data)==89*96+47+2*152*96
def plate(x,a):
    seam=x/4.84+.27*sin(a)+.16*abs(cos(a))+.05*cos(3*a+.22*x)+.038*sin(.82*x)
    u=seam-floor(seam)
    return .032*sat(u/.88)-.054*sat((u-.91)/.09)-.022*sat(1-u/.08)
# Raise the wrist into a continuous armored brow for the wide establishing shot.
for i in range(89*96):
    x=-k.data[i].co.x
    a=i%96*pi/48
    v=keys['Basis'].data[i].co.copy()
    weight=ramp((x-1.8)/2.2)*(1-ramp((x-10.4)/.6))
    facet=cos(pi/10)/cos((a+pi/10)%(pi/5)-pi/10)
    scale=facet*(1+plate(x,a)+.012*sin(7*a-.17*x))
    v=v.lerp(V((-x,(3.8+1.1*sin(pi*x/12))*cos(a)*scale,(4.5+1.5*sin(pi*x/13))*sin(a)*scale)),weight)
    o.data.vertices[i].co=keys['Basis'].data[i].co=close.data[i].co=v
    v.z+=ramp((x-1)/10)*max(0,sin(a))**1.32*4.65
    k.data[i].co=v
for i in range(89*96+47,len(k.data)):
    side,j=divmod(i-89*96-47,152*96)
    s=1-2*side
    row,col=divmod(j,96)
    t=(row+1)/152
    x=11+18.98*t
    a=col*pi/48
    c,h=cos(a),sin(a)
    # Broad planar cheeks, chamfered spine and a chipped cutting edge.
    facet=cos(pi/8)/cos((a+pi/8)%(pi/4)-pi/8)
    relief=plate(x,a)*ramp((1-t)*4)
    r=(1-t*.99895)**.67
    w=2.65*r*facet*(1+relief)
    y=w*c+s*.42*sin(t*pi)
    thick=(5.8 if not side else 4.25)*r*(1+.31*t)
    edge=(1+h*facet)*.5
    tooth=0
    for mid,half,depth in ((14.2,1.1,.73),(17.75,.98,.62),(19.44,.66,.53),(21.93,.88,.75),(24.21,.68,.58),(26.22,.44,.32)):
        tooth+=depth*sat(1-abs((x-mid-side*.75)/half))
    chip=sum(sat(1-abs(x-mid)/.32) for mid in (15.45,18.6,22.56,25.14))
    cut=(.73*tooth-.29*chip)*sat((-h-.34)*2)
    z=(1-exp(-t*6))*(3.74-1.75*t**4.2)*(1 if not side else .79)
    height=thick*(edge+(edge-.48)*relief)-cut
    # Preserve geometry where the two jaws share their first ring.
    w0=ramp(t*5)
    origin=o.data.vertices[i].co.copy()
    base=origin.lerp(V((-x,y,s*(z+height))),w0)
    o.data.vertices[i].co=keys['Basis'].data[i].co=base
    delta=V((0,0,-s*1.68*t**1.8))
    guard=base+delta
    # Converge gradually at the blade, retaining the bevel and section.
    guard.z+=ramp((x-26.4)/3.58)*(.14+s*.033-(s*z+delta.z))
    close.data[i].co=guard
    spread=base.copy()
    span=ramp((x-11)/6)
    spread.z+=s*span*(height*(.27 if not side else .13)+(.16 if not side else -.21)*sin(t*pi))
    if not side:spread.z+=max(0,h)**1.32*(4.65*(1-ramp(t*4.3))+.7*ramp(t*4.3)*(1-ramp(t)))
    spread.y*=1+span*.45
    if side:spread.x+=ramp(t)*2.18
    k.data[i].co=spread
import numpy as n
here=d
rev=13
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
        p=x/4.84+.27*n.sin(a)+.16*n.abs(n.cos(a))+.05*n.cos(3*a+.22*x)+.038*n.sin(.82*x)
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
            coat([13,30,30],1-n.abs(d)*25)
            coat([161,151,78],(.018-n.abs(d+.051))*48)
            tip=clamp((x-24)/7+(grain-.5)*.85)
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

paint(o.data.materials[0])
o.data.update()
k.value=close.value=0
export(o,'Claw')
random.seed(847)
R=random.uniform
# Model individual splinters, then bake their ballistic arcs to a single renderer.
points=[];faces=[];pieces=[]
for i in range(205):
    loc=V((R(-2.2,2.2),R(-2,2),R(6,14)))
    speed=V((R(-20,27),R(-9,20),R(-10,18)))
    axis=V((R(-9,9),R(-11,11),R(-7,7)))
    size=R(.17,.67) if i<65 else R(.038,.18)
    base=len(points)
    half=V((size,size*R(.54,.94),size*R(.42,.85)))
    for a in range(8):
        q=V([half[n]*(1 if a&(1<<n) else -1)*R(.55,1.26) for n in range(3)])
        points.append(q+loc);pieces.append((loc,q,speed,axis))
    for face in [(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]:
        faces.append(tuple(base+j for j in face))
mesh=b.data.meshes.new('Spalled stone');mesh.from_pydata(points,[],faces)
g=b.data.objects.new('Belfry chips',mesh);sc.collection.objects.link(g)
mat=b.data.materials.new('Ashlar');mat.diffuse_color=(.23,.15,.125,1);mesh.materials.append(mat)
uv=mesh.uv_layers.new()
for p in mesh.polygons:
    for j,i in enumerate(p.loop_indices):uv.data[i].uv=(j%2,j//2)
g.shape_key_add(name='Basis')
for step in range(1,11):
    key=g.shape_key_add(name='Flight%02d'%step,from_mix=False)
    t=step*8/60
    for v,(loc,q,speed,axis) in zip(key.data,pieces):
        v.co=loc+speed*(1-exp(-t*1.1))*.91+Euler(axis*t).to_matrix()@q
        v.co.z-=19*t*t
    key.value=0
export(g,'Splinters')
b.ops.wm.save_as_mainfile(filepath=str(d/'CathedralSweep.blend'),compress=True)
if 'publish' not in sys.argv:
    o.data.shape_keys.key_blocks['Crush'].value=1
    o.data.shape_keys.key_blocks['Close'].value=.66
    g.location=(-15,-2,-9);key=g.data.shape_keys.key_blocks['Flight02'];key.value=1
    sc.camera.data.lens*=.74
    sc.render.filepath=str(d/'Crush.png')
    b.ops.render.render(write_still=True)





    k.value=0
    close.value=1
    g.hide_render=True
    sc.render.filepath=str(d/'Guard.png')
    b.ops.render.render(write_still=True)
