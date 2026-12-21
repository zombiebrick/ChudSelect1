"""Four-second Pickle Tab motion board. Run from project root with
blender -b --factory-startup --python-exit-code 1 -P Authoring/ZombieBrick/Sugar.py
Add -- --read to export artist edits. Camera shows still proxies for the two movies.
"""
import bpy as b
from pathlib import Path
from math import sin,cos,tau,radians,degrees
import sys,struct,uuid,re

source=Path('Authoring/Source/ZombieBrick').resolve()
dest=Path('Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick').resolve()
project=source/'Sugar.blend'
aspect=16/9
read='--read' in sys.argv
if read:b.ops.wm.open_mainfile(filepath=str(project))
else:b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
cards=[]
labels='Pickle Beans Lemon Angel Dizzy Rainbow Glint Cherry Brick PawMovie Cabaret'.split()
mats={}
def card(k):
    if k not in mats:
        mat=b.data.materials.new(labels[k])
        mat.use_nodes=True
        tree=mat.node_tree
        tex=tree.nodes.new('ShaderNodeTexImage')
        path={9:dest/'Paws.png',10:dest/'Cabaret.png'}.get(k,source/'Candy.png')
        tex.image=b.data.images.load(str(path),check_existing=True)
        tex.location=(-580,240)
        shader=tree.nodes.get('Principled BSDF')
        tree.links.new(tex.outputs['Color'],shader.inputs['Base Color'])
        tree.links.new(tex.outputs['Alpha'],shader.inputs['Alpha'])
        mats[k]=mat
    b.ops.mesh.primitive_plane_add(size=1)
    o=b.context.object
    o.name='%02d %s'%(len(cards),labels[k])
    o['tile']=k
    o['layer']=len(cards)
    o.data.materials.append(mats[k])
    for loop in o.data.uv_layers.active.data:
        u,v=loop.uv
        if k==9:loop.uv=((2+u)*162/2048,1-(3-v)*288/2048)
        elif k==10:loop.uv=((4+u)/8,1-(2-v)/8)
        else:loop.uv=((k%3+u)/3,1-(k//3+1-v)/3)
    cards.append(o)
    return o

def pose(o,f,x,y,h,angle,a):
    o.location=((x-.5)*aspect,.5-y,len(cards)*.001)
    o.rotation_euler.z=-radians(angle)
    o.scale=(h*(9/16 if o['tile']==9 else 1),h,1)
    o.color[3]=a
    o.keyframe_insert('location',frame=f)
    o.keyframe_insert('scale',frame=f)
    o.keyframe_insert('rotation_euler',index=2,frame=f)
    o.keyframe_insert('color',index=3,frame=f)

def ease(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)

if not read:
    s.frame_start=0
    s.frame_end=119
    s.render.fps=30
    s.render.resolution_x=1920
    s.render.resolution_y=1080
    b.ops.object.camera_add(location=(0,0,2))
    s.camera=b.context.object
    s.camera.data.type='ORTHO'
    s.camera.data.ortho_scale=aspect
    for f,label in [(0,'Burst'),(18,'Clear centre'),(54,'Paws exit'),(78,'Recline'),(107,'Curtain')]:
        s.timeline_markers.new(label,frame=f)
    # Arch from centre burst to a rippling garland and corner clusters.
    for i,k in enumerate([3,0,1,7,5,4,8,1,2,3,7,4,8,5,0,2]):
        o=card(k)
        for f in range(120):
            p=f*tau/42+i*1.6
            z=ease((f-i%3)/14)
            x=.05+i*.1 if i<10 else [.045,.144,.235,.765,.856,.955][i-10]
            y=.095 if i<10 else .895
            h=(.155+.024*cos(i*2))*(1+.13*sin(p))
            x=.5+(x-.5)*z+.014*sin(p)
            y=.48+(y-.48)*z+.043*cos(p)
            pose(o,f,x,y,h,16*sin(p)+(-1)**i*45*(1-z),ease((f+1)/6)*ease((119-f-i%4)/11))
    # Side cascades in staggered lanes; the centre and ability strip stay clear.
    for i in range(14):
        o=card([2,8,1,4,7,0,3][i%7])
        for f in range(120):
            t=((f+i*13)%72)/72
            x=[.043,.124,.228][i%3]+.029*sin(t*tau+i)
            if i>=7:x=1-x
            pose(o,f,x,-.1+1.2*t,.095+.03*sin(t*tau+i),34*cos(t*tau+i),
                 .85*ease(f/9)*ease((119-f)/13)*ease(t*10)*ease((1-t)*10))
    for i in range(14):
        o=card(6)
        for f in range(120):
            p=f*tau/28+i*1.31
            x=.293+.034*sin(p*.5)
            if i>=7:x=1-x
            flash=(.5+.5*sin(p))**2
            pose(o,f,x,.12+.104*(i%7)+.036*cos(p*.5),.025+.068*flash,25*cos(p),
                 flash*ease(f/8)*ease((119-f)/10))
    # Frontmost layers preserve the pawing face and the dancing silhouette.
    o=card(9)
    for f in range(120):
        entry=ease(f/8)
        leave=ease((f-46)/8)
        pose(o,f,.155-.12*(1-entry)-.18*leave,.485+.026*cos(f*.19),
             .4+.035*sin(f*.21),-6+4*sin(f*.22)-21*leave,ease((f+1)/5)*(1-leave))
    # Pin the portrait to the garland with twin stickers keyed to the video.
    for k,sign in [(1,-1),(6,1)]:
        o=card(k)
        for f in range(120):
            entry=ease(f/8)
            leave=ease((f-46)/8)
            h=.4+.035*sin(f*.21)
            a=radians(-6+4*sin(f*.22)-21*leave)
            dx,dy=.245*h*sign,.465*h*sign
            pose(o,f,.155-.12*(1-entry)-.18*leave+(dx*cos(a)-dy*sin(a))/aspect,
                 .485+.026*cos(f*.19)+dx*sin(a)+dy*cos(a),
                 h*.21,sign*15+6*sin(f*.28),ease((f+1)/5)*(1-leave))
    o=card(10)
    for f in range(120):
        entry=ease(f/10)
        leave=ease((f-108)/11)
        pose(o,f,.838+.135*(1-entry)+.18*leave,.488+.024*cos(f*.2),
             .45+.025*sin(f*.19),5+3*sin(f*.23)+18*leave,ease((f+1)/7)*(1-leave))
    s.frame_set(22)
    b.context.preferences.filepaths.save_version=0
    b.ops.wm.save_as_mainfile(filepath=str(project))
else:
    cards=sorted((o for o in s.objects if 'tile' in o),key=lambda o:o['layer'])

payload=bytearray(struct.pack('<i',len(cards)))
for f in range(120):
    s.frame_set(f)
    for o in cards:
        x,y,z=o.location
        x=.5+x/aspect
        y=.5-y
        h=o.scale.y
        a=o.color[3]
        assert 0<=a<=1 and 0<h<.6
        if f>=18 and a>.01:
            assert abs(x-.5)>.125 or y<.2
        payload.extend(struct.pack('<i5f',o['tile'],x,y,h,-degrees(o.rotation_euler.z),a))
meta=dest/'Sugar.bytes.meta'
if not meta.exists():
    meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,(dest/'Performance.bytes.meta').read_text()))
(dest/'Sugar.bytes').write_bytes(payload)
print(len(cards),'layers',len(payload),'bytes')
