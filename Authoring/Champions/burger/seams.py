"""Run after the motion and prop passes. Cut real armholes and bind the body continuously."""
import bpy as b,bmesh
from mathutils import Vector as V
from math import *
from pathlib import Path
root=Path(__file__).resolve().parents[3]
rig=b.data.objects['BenRig']
for name,base,n,lo,hi,span in [('BenEveryday',46980,80,41,57,7),('BenGlider',21854,56,18,28,5)]:
 o=b.data.objects[name]
 mesh=o.data
 m=bmesh.new();m.from_mesh(mesh);v=list(m.verts)
 weights=m.verts.layers.deform.active
 color=m.verts.layers.float_color['Color'];uv=m.loops.layers.uv.active
 forms=list(m.verts.layers.shape.values())
 def face(row,slot=0):
  f=m.faces.new(row);f.material_index=slot;f.smooth=True
  for loop in f.loops:
   x,y,z=loop.vert.co;loop[uv].uv=(x+y,2*z)
  return f
 def bridge(a,d):
  # Order contours by spatial proximity, then zipper unequal ring counts.
  i=j=0
  while i<len(a) or j<len(d):
   pair=[a[i%len(a)],d[j%len(d)]]
   if (i+1)*len(d)<=(j+1)*len(a):
    i+=1;pair.append(a[i%len(a)])
   else:
    j+=1;pair.append(d[j%len(d)])
   face(pair)
 waist=v[1145:1181]
 m.faces.remove(next(f for f in waist[0].link_faces if len(f.verts)==36))
 bridge(v[base:base+n],waist)
 for sign,start in [(-1,1181),(1,2109)]:
  mid=n//4 if sign==1 else 3*n//4
  def at(x,y):return v[base+n*y+mid+x]
  patch=[at(i,j) for j in range(lo+1,hi) for i in range(-span+1,span)]
  rim=[at(i,lo) for i in range(-span,span)]+[at(span,j) for j in range(lo,hi)]+[at(i,hi) for i in range(span,-span,-1)]+[at(-span,j) for j in range(hi,lo,-1)]
  # Delete the entire patch including the two diagonals at the corners.
  area=set(rim+patch)
  for f in set(f for p in area for f in p.link_faces if set(f.verts)<=area):m.faces.remove(f)
  for e in list(m.edges):
   if not e.link_faces and e.verts[0] in area:m.edges.remove(e)
  bmesh.ops.delete(m,geom=patch+v[start:start+64],context='VERTS')
  sleeve=v[start+64:start+96]
  def fit(row):return sum((p.co-row[round(i*32/len(rim))%32].co).length_squared for i,p in enumerate(rim))
  sleeve=min([q[i:]+q[:i] for q in [sleeve,sleeve[::-1]] for i in range(32)],key=fit)
  bridge(rim,sleeve)
  band=set(rim+sleeve)
  for step in range(2):band.update([e.other_vert(p) for p in band for e in p.link_edges])
  for step in range(5):
   updates={}
   for p in band:
    neighbors=[e.other_vert(p) for e in p.link_edges]
    w=dict(p[weights]);factor=.53 if p in rim+sleeve else .25
    group={}
    for a,f in [(p,1-factor)]+[(a,factor/len(neighbors)) for a in neighbors]:
     for k,amt in a[weights].items():group[k]=group.get(k,0)+f*amt
    for k in sorted(group,key=group.get)[:-4]:del group[k]
    updates[p]=([p[layer].lerp(sum((a[layer] for a in neighbors),V())/len(neighbors),factor) for layer in forms],group)
   for p,(pos,group) in updates.items():
    for k,x in zip(forms,pos):p[k]=x
    p.co=pos[0];p[weights].clear()
    for k,w in group.items():p[weights][k]=w/sum(group.values())
 # Verify one continuous fabric shell from each cuff to both ankles.
 seen={v[0]};queue=[v[0]]
 for p in queue:
  for e in p.link_edges:
   a=e.other_vert(p)
   if a not in seen:seen.add(a);queue.append(a)
 assert all(v[i] in seen for i in [base,700,1900,2900])
 print(name,'continuous shell',len(seen),flush=True)
 bmesh.ops.recalc_face_normals(m,faces=list(set(f for p in seen for f in p.link_faces)))
 # Keep the rest shape large enough for stable normals at import.
 # Draw the face inward as the oral cavity opens.
 head=o.vertex_groups['Head'].index
 opened=[]
 def oral(pt,c):
  x,y,z=pt;home=V((x*.12,-.182+(y+.24)*.12,2.141+(z-2.14)*.12))
  p=m.verts.new(home);p[weights][head]=1;p[color]=(*c,1)
  for l in forms:p[l]=home
  opened.append((p,V(pt)+V((0,-.064,-.028))));return p
 def disk(cx,cy,cz,rx,rz,rings):
  old=None
  for scale,depth,c in rings:
   ring=[oral((cx+rx*scale*cos(i*tau/48),cy+depth,cz+rz*scale*sin(i*tau/48)),c) for i in range(48)]
   if old:
    for j in range(48):face([old[j-1],old[j],ring[j],ring[j-1]],1)
   old=ring
  face(old,1)
 disk(0,-.251,2.112,.199,.17,[(1.04,.096,(.28,.057,.022)),(1,.021,(.4,.08,.058)),(.94,-.011,(.63,.155,.11)),(.87,-.012,(.33,.048,.04)),(.84,0,(.046,.004,.009)),(.54,.017,(.009,.001,.003))])
 disk(0,-.26,2.02,.106,.043,[(1,.008,(.38,.03,.036)),(.78,-.002,(.81,.104,.128))])
 for i in range(-3,4):
  x=i*.036
  disk(x,-.264,2.231-.035*(i/3)**2,.0185,.019,[(1,.008,(.61,.46,.28)),(.86,0,(.98,.9,.68))])
 m.verts.index_update();openCoords=[(p.index,pt) for p,pt in opened]
 m.to_mesh(mesh);m.free();mesh.update()
 jaw=o.shape_key_add(name='Inhale',from_mix=False)
 cheeks=o.shape_key_add(name='Stuffed',from_mix=False)
 for p in mesh.vertices:
  if not any(g.group==head for g in p.groups):continue
  x,y,z=p.co
  if z>2.36 or y>-.03:continue
  f=exp(-((z-2.161)/.102)**2)*min(1,(-y-.03)/.09)
  jaw.data[p.index].co+=V((x*f*.44,.078*f,-.119*f*min(1,max(0,(2.22-z)/.08))))
  cheeks.data[p.index].co+=V((x*f*.74,-.052*f,-.02*f))
 for i,pt in openCoords:
  jaw.data[i].co=pt;cheeks.data[i].co=mesh.vertices[i].co
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_18_Supper.blend'),copy=True)
