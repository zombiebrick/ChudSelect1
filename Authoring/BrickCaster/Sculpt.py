"""Sculpt a new editable skin on the original weighted cage, including a true Peace shape key.
Run on BrickCasterSkin45.blend. The input remains untouched.
"""
from math import sin,cos,exp,pi,atan2
from mathutils import Vector
import bpy
from pathlib import Path
assert Path(bpy.data.filepath).name=="BrickCasterSkin45.blend"
skin,=[o for o in bpy.context.scene.objects if o.type=="MESH"]
geo=skin.data
rig=skin.parent
shapes=geo.shape_keys.key_blocks
def unit(t):return max(0,min(1,t))
def bell(x):return exp(-x*x)
def point(v):
    name=skin.vertex_groups[max(v.groups,key=lambda t:t.weight).group].name
    x,y,z=v.co;s=1 if x>0 else -1
    if name.startswith(('Thigh','Shin')):
        # Compression creases crossing the grain. Break symmetry below knees.
        center=s*(.114+.06*unit(1-z/.82))
        a=atan2(x-center,-y)
        hem=bell((z-.161)/.113)
        knee=bell((z-.46)/.09)
        ridge=sin(75*z+1.8*cos(a+.4*s)+s)
        pull=(.012*hem+.006*knee)*ridge+.004*cos(9*a+z*8)*bell((z-.37)/.38)
        x+=sin(a)*pull
        y-=cos(a)*pull
        z+=hem*(.011*sin(3*a+1.1*s)-.01)
    elif name.startswith('Foot'):
        x+=.065*(x-.175*s)
        y-=.033*max(0,-y-.03)
        z*=1.14
    elif name.startswith('Forearm'):
        t=unit((-y-.057)/.249)
        x+=(x-s*(.316+.063*t))*(.13*bell((t-.26)/.2)-.073*bell((t-.69)/.18))
        z+=(z-(1.078+.075*t))*.12*bell((t-.31)/.24)
    elif name.startswith(('Spine','Pelvis')) and abs(x)<.25 and z<1.37:
        a=atan2(x,-y)
        pull=.006*bell((z-.98)/.13)*cos(a*4+z*53)+.003*bell((z-1.23)/.15)*sin(5*a+z*25)
        x+=sin(a)*pull
        y-=cos(a)*pull
    return Vector((x,y,z))
hair=set()
for p in geo.polygons:
    if geo.materials[p.material_index].name.startswith("Walnut"):hair.update(p.vertices)
for v in geo.vertices:
    new=point(v)
    if v.index in hair:
        x,y,z=new
        depth=unit((1.615-z)/.16)**1.4
        new.x+=(.015+.007*sin(56*y+.2))*depth*(1 if x>0 else -1)
        new.y+=depth*.014*sin(24*x)
        new.z-=depth*(.045+.011*sin(54*x+32*y))
    delta=new-v.co
    for shape in shapes:shape.data[v.index].co+=delta
    v.co=new

# The hand islands are fixed in this source. The new key also curls the thumb
# across both tucked fingers. Reproject each digit in its own bent frame.
peace=skin.shape_key_add(name="Peace.L",from_mix=False)
origin=rig.data.bones["Hand.L"].head_local
def curve(pts,t):
    k=unit(t)*(len(pts)-1)
    i=min(len(pts)-2,int(k))
    p,q=pts[i:i+2]
    u=k-i
    m=(q-pts[max(0,i-1)])*.5
    n=(pts[min(len(pts)-1,i+2)]-p)*.5
    return p+(q-p)*u*u*(3-2*u)+m*u*(1-u)**2-n*u*u*(1-u)
adj={i:set() for i in range(77574,78644)}
for edge in geo.edges:
    i,j=edge.vertices
    if i in adj:adj[i].add(j);adj[j].add(i)
def digit(first,last,dest,radius):
    dest=[Vector(p)*.001 for p in dest]
    # Subdivision retains each ten-point ring followed by edge centres,
    # quad centres and the two caps. Interpolate ring numbers at mid-edges.
    n=len(dest)
    ring={i:2*((i-first)//10) for i in range(first,first+10*n)}
    for i in range(first+10*n,last-2):
        neighbors=[ring[j] for j in adj[i] if j in ring]
        ring[i]=round(sum(neighbors)/len(neighbors))
    rings=[[i for i in ring if ring[i]==k] for k in range(2*n-1)]
    assert all(len(row)==20 for row in rings)
    for k,row in enumerate(rings):
        h=k/(len(rings)-1)
        d=(curve(dest,h+.02)-curve(dest,h-.02)).normalized()
        a=d.cross(Vector((0,0,-1))).normalized()
        b=d.cross(a)
        center=sum((geo.vertices[i].co for i in row),Vector())/len(row)
        for i in row:
            p=geo.vertices[i].co-center
            v=curve(dest,h)+(p.x*a+p.z*b)*radius

            peace.data[i].co=origin+v
    peace.data[last-2].co=origin+dest[0]
    peace.data[last-1].co=origin+dest[-1]+d*.003
for j in range(4):
    x=(j-1.5)*21
    if j>=2:
        dx=[-30,34][j-2]
        k=3-j
        dest=[(x,-78,0),(x+dx*.36,-115,0),(x+dx*.55,-133-4*k,0),(x+dx*.71,-148-5*k,1),(x+dx*.97,-164-10*k,4),(x+dx,-168-10*k,5)]
    else:
        dest=[(x,-78,0),(x,-103+5*(1-j),9),(x,-109+5*(1-j),24),(x+1,-96,36),(x+2,-76,34),(x+3,-69,26)]
    digit(77574+j*222,77574+(j+1)*222,dest,1.17 if j>=2 else 1.04)
digit(78462,78644,
      [(19,-10,0),(31,-35,8),(22,-55,29),(-1,-73,47),(-17,-80,52)],.95)
peace.value=0
skin.active_shape_key_index=0
geo.update()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('Authoring/Source/BrickCaster/Brickmancer.blend').resolve()))
