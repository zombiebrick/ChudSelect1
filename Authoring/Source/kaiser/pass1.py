"""Crick, the bell keeper. Run on 03-Warden.blend, not on the game reference."""
import bpy as b,sys,math,json,numpy as np
from math import pi,sin,cos,sqrt,radians,atan2
from mathutils import Vector as V,Matrix as M,Quaternion as Q
from pathlib import Path
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from studio import studio,render
mog='mog' in sys.argv
name='Mog' if mog else 'Warden'
s=b.context.scene
b.context.preferences.filepaths.save_version=0
b.context.preferences.filepaths.file_preview_type='NONE'
steel=(.076,.111,.162);blue=(.033,.045,.066);black=(.015,.017,.024);iron=(.24,.28,.32)
gold=(.67,.34,.084);edge=(.95,.625,.205);red=(.34,.012,.023);wine=(.135,.007,.015);ivory=(.72,.602,.411);leather=(.075,.033,.018)
fire=(1,.36,.035);gem=(.86,.038,.014)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
verts=[];faces=[];colors=[];groups={};smooth=[];bones={};T=M.Identity(4)
def bone(k,h,t,p=None):
 bones[k]=V(h),V(t),p
def vertex(k,p):
 i=len(verts);verts.append(T@V(p))
 for n,w in (k.items() if isinstance(k,dict) else [(k,1)]):
  if w>0:groups.setdefault((n,round(w,5)),[]).append(i)
 return i
def face(ids,c,sm=False):
 faces.append(ids);colors.append(c);smooth.append(sm)
def rings(k,rows,c,sm=True,cap=True):
 prev=None
 for i,row in enumerate(rows):
  ids=[vertex(k[i] if isinstance(k,list) else k,p) for p in row]
  if i==0 and cap:face(ids[::-1],c if type(c)!=list else c[0])
  if prev:
   for j in range(len(ids)):face([prev[j-1],prev[j],ids[j],ids[j-1]],c[i-1] if type(c)==list else c,sm)
  prev=ids
 if cap:face(ids,c if type(c)!=list else c[-1])
def loft(k,x,y,prof,c,n=24,sm=True,flute=0):
 rows=[]
 for z,w,d,*offset in prof:
  row=[]
  for j in range(n):
   a=2*pi*j/n;f=1+flute*cos(a*8)
   row.append((x+w*cos(a)*f+(offset[0] if offset else 0),y+d*sin(a)*f+(offset[1] if offset else 0),z))
  rows.append(row)
 rings(k,rows,c,sm)
def band(k,x,y,z,w,d,h=.04,c=gold):
 loft(k,x,y,[(z-h*.5,w*.96,d*.96),(z-h*.32,w,d),(z+h*.32,w,d),(z+h*.5,w*.96,d*.96)],[edge if c==gold else c,c,c],32)
def bar(k,a,bp,r,c,r2=None,n=10):
 a=V(a);bp=V(bp);v=(bp-a).normalized();u=v.orthogonal().normalized();w=v.cross(u)
 rings(k,[[p+rad*(u*cos(j*2*pi/n)+w*sin(j*2*pi/n)) for j in range(n)] for p,rad in [(a,r),(bp,r if r2==None else r2)]],c,False)
def pipe(k,pts,r,c):
 for a,d in zip(pts,pts[1:]):bar(k,a,d,r,c,n=7)
def bead(k,x,y,z,r,c,d=None,h=None,n=10):
 loft(k,x,y,[(z+(h or r)*sin(i*pi/6),r*max(.03,cos(i*pi/6)),(d or r)*max(.03,cos(i*pi/6))) for i in range(-3,4)],c,n)
def shield(k,pts,c,bulge=.025,trim=None):
 pts=[V(p) for p in pts]
 if (pts[1]-pts[0]).cross(pts[2]-pts[1]).y>0:pts.reverse()
 ctr=sum(pts,V())/len(pts)
 ids=[vertex(k,p) for p in pts];mid=vertex(k,ctr-Y*bulge)
 for j in range(len(ids)):face([ids[j-1],ids[j],mid],c)
 if trim:pipe(k,pts+[pts[0]],.011,trim)
def diamond(k,x,y,z,w,h,c,trim=None):
 shield(k,[(x-w,y,z),(x,y,z-h),(x+w,y,z),(x,y,z+h)],c,w*.52,trim)
def cross(k,x,y,z,w,h,c):
 for u,v,a,d in [(x,z,w*.21,h),(x,z+h*.15,w,h*.14)]:
  shield(k,[(u-a,y,v-d),(u+a,y,v-d),(u+a,y,v+d),(u-a,y,v+d)],c,.009)
def halo(k,center,r,th,c,n=64):
 center=V(center)
 rows=[]
 for j in range(n+1):
  v=Z*cos(2*pi*j/n)+X*sin(2*pi*j/n)
  rows.append([center+v*(r+th*cos(i*pi/4))+Y*th*sin(i*pi/4) for i in range(8)])
 rings(k,rows,c,True,False)
def cloth(k,top,bottom,w,d,cols,back=False):
 rows=[];weights=[]
 for i in range(25):
  f=i/24;row=[]
  for j in range(33):
   u=j/16-1
   x=u*w*(.8+f*.28)
   y=d+(.135+.08*cos(u*12+f*2))*f*(1 if back else -1)+.029*cos(u*15)
   z=top+(bottom-top)*f+f**6*(.18*abs(u)+.044*cos(12*u)+.016*sin(44*u))
   row.append(vertex(k[min(i//8,2)],(x,y,z)))
  if rows:
   for j in range(32):
    c=cols[1] if j in (1,30) or i==23 else cols[0]
    if (j in (15,16) and 5<=i<=19) or (10<=j<=21 and i in (8,9)):c=cols[2]
    q=[rows[-1][j],row[j],row[j+1],rows[-1][j+1]]
    face(q[::-1] if back else q,c,True)
  rows.append(row)
# Keep Crick's actual head and eye topology, unrelated armour is discarded.
old=next(o for o in s.objects if o.type=='MESH');m=old.data;mapping={}
for v in m.vertices:
 g=old.vertex_groups[v.groups[0].group].name
 if g in ('Helm','Gaze'):
  mapping[v.index]=vertex(g,(v.co-V((0,-.05,1.92)))*.66+V((0,-.045,3.08)))
attr=m.color_attributes[0]
for f in m.polygons:
 if f.vertices[0] in mapping and all(i in mapping for i in f.vertices):
  col=tuple(attr.data[f.loop_start].color[:3])
  if col[1]>.9 and col[0]<.3:col=fire if mog else (.17,1,.8)
  face([mapping[i] for i in f.vertices],col,f.use_smooth)
for o in list(s.objects):b.data.objects.remove(o,do_unlink=True)
for act in list(b.data.actions):b.data.actions.remove(act)
bone('Root',(0,0,0),(0,0,.2))
bone('Body',(0,0,1.78),(0,0,2.08),'Root')
bone('Spine',(0,0,2.08),(0,0,2.39),'Body')
bone('Chest',(0,0,2.39),(0,0,2.86),'Spine')
bone('Neck',(0,0,2.86),(0,-.04,3.08),'Chest')
bone('Helm',(0,-.04,3.08),(0,-.04,3.5),'Neck')
bone('Gaze',(0,-.2,3.29),(0,-.29,3.29),'Helm')
# Anatomical cuirass, skirt lames, gorget and enamel sunburst.
loft('Body',0,0,[(1.59,.31,.206),(1.77,.4,.245),(1.99,.334,.222),(2.14,.32,.205)],blue)
for j in range(4):
 z=1.69+j*.093;w=.468-j*.035
 loft('Body',0,0,[(z,w,.285),(z+.04,w,.29),(z+.17,w-.053,.244)],[gold,steel],32,False)
loft('Spine',0,0,[(1.97,.31,.21),(2.18,.324,.244),(2.48,.408,.283)],black)
for i in range(4):
 z=2.02+i*.102;w=.34+i*.026;d=.24+i*.014
 loft('Spine',0,0,[(z,w,d),(z+.022,w+.007,d+.01),(z+.16,w+.027,d+.022)],[gold,steel],32,False)
 shield('Spine',[(-w*.8,-d*.76,z+.125),(0,-d-.023,z-.047),(w*.8,-d*.76,z+.125),(0,-d-.018,z+.17)],steel,.03,gold)
band('Body',0,0,2.005,.38,.283,.115,leather)
for z in [1.952,2.055]:band('Body',0,0,z,.382,.284,.018)
for j in range(18):
 t=j*pi/9;bead('Body',.378*cos(t),.282*sin(t),2.01,.018,gold)
diamond('Body',0,-.304,2.005,.105,.107,gold,edge)
diamond('Body',0,-.357,2.005,.053,.076,red)
loft('Chest',0,0,[(2.31,.361,.252),(2.45,.469,.323),(2.65,.548,.364),(2.78,.531,.318),(2.87,.391,.249),(2.94,.185,.165)],steel,40)
for side in [-1,1]:
 for i in range(3):
  z=2.32+i*.105
  shield('Chest',[(0,-.404,z-.04),(.41*side,-.25,z+.095),(.506*side,-.19,z+.267),(.18*side,-.361,z+.12)],steel if i!=1 else blue,.028,gold)
 for j in range(6):
  t=j/5;bead('Chest',side*(.116+.296*t),-.398+.172*t*t,2.764+.079*t,.016,edge)
shield('Chest',[(0,-.427,2.306),(.244,-.359,2.733),(.13,-.326,2.877),(-.13,-.326,2.877),(-.244,-.359,2.733)],ivory,.059,gold)
cross('Chest',0,-.459,2.636,.118,.185,red)
diamond('Chest',0,-.482,2.665,.034,.044,gold)
for i in range(5):band('Neck',0,0,2.89+i*.048,.212-i*.008,.204-i*.008,.056,blue)
for i in range(3):band('Chest',0,0,2.872+.041*i,.337-i*.025,.301-.022*i,.049,[gold,wine,red][i])
for tag,start,end,d,par in [('Cape',2.88,.32,.377,'Chest'),('Tabard',1.95,.62,-.318,'Body')]:
 chain=[tag,tag+'Mid',tag+'End']
 for i,k in enumerate(chain):
  bone(k,(0,d,start+(end-start)*i/3),(0,d,start+(end-start)*(i+1)/3),par);par=k
 cloth(chain,start,end,.76 if d>0 else .256,d,(wine,gold,ivory) if d>0 else (ivory,gold,red),d>0)

for side in (-1,1):
 q=str(side);x=.275*side
 hip='Hip'+q;knee='Knee'+q;foot='Foot'+q;arm='Arm'+q;el='Elbow'+q;hand='Hand'+q;guard='Guard'+q
 bone(hip,(x,0,1.78),(x,-.081,.968),'Body')
 bone(knee,(x,-.081,.968),(x,0,.18),hip)
 bone(foot,(x,0,.18),(x,-.29,.09),knee)
 bone('Toe'+q,(x,-.29,.09),(x,-.453,.09),foot)
 loft(hip,x,0,[(.91,.141,.13,0,-.076),(1.18,.167,.165,0,-.05),(1.55,.202,.207),(1.77,.174,.169)],black)
 loft(hip,x,-.033,[(1.046,.163,.178),(1.103,.189,.186),(1.402,.211,.207),(1.638,.211,.219)],[gold,steel,blue],24,False)
 for i in range(3):
  z=1.385+i*.122
  shield(hip,[(x+.13*side,-.242,z-.044),(x+.243*side,-.117,z+.02),(x+.176*side,-.129,z+.216),(x-.085*side,-.227,z+.172),(x-.094*side,-.255,z+.058)],steel,.035,gold)
 bead(knee,x,-.083,.961,.179,blue,.178,.185)
 diamond(knee,x,-.243,.986,.189,.223,steel,gold)
 diamond(knee,x,-.324,.976,.068,.125,gold)
 loft(knee,x,0,[(.155,.112,.11),(.322,.124,.145),(.672,.179,.18,0,-.013),(.826,.163,.15,0,-.05),(.93,.132,.142,0,-.062)],steel,24,False,.03)
 shield(knee,[(x,-.158,.223),(x+.126,-.158,.77),(x,-.239,.929),(x-.126,-.158,.77)],blue,.075,gold)
 for z,w in [(.263,.134),(.319,.137),(.789,.179)]:band(knee,x,-.033 if z>.5 else 0,z,w,w+.02,.026)
 loft(foot,x,0,[(.009,.16,.289,0,-.108),(.074,.165,.299,0,-.103),(.145,.157,.279,0,-.091),(.256,.126,.144)],[black,blue,steel])
 for i in range(4):
  bead(foot if i<3 else 'Toe'+q,x,-.156-i*.071,.146-i*.017,.164-i*.003,steel,.127,.088,16)
 bar('Toe'+q,(x-.136,-.41,.074),(x+.136,-.41,.074),.014,gold)
 x=.639*side
 bone('Clavicle'+q,(.113*side,0,2.754),(x,0,2.74),'Chest')
 bone(guard,(x,0,2.74),(x,0,2.978),'Clavicle'+q)
 bone(arm,(x,0,2.74),(x,0,2.155),'Clavicle'+q)
 bone(el,(x,0,2.155),(x,0,1.572),arm)
 bone(hand,(x,0,1.572),(x,0,1.382),el)
 loft(arm,x,0,[(2.088,.115,.124),(2.258,.146,.173),(2.456,.181,.193),(2.756,.155,.15)],black)
 for i in range(3):
  z=2.274+.102*i;w=.154+i*.018
  loft(arm,x,0,[(z,w,.19),(z+.021,w+.009,.198),(z+.169,w+.021,.207)],[gold,steel])
 # Overlapping wing-shaped pauldrons, with individual crests and chased boundaries.
 for i in range(3):
  z=2.459+i*.117;w=.315+.051*i;d=.332+.041*i
  cx=x+side*(.034+i*.014)
  loft(guard,cx,0,[(z,w,d),(z+.031,w+.008,d+.006),(z+.091,w*.95,d*.94),(z+.188,w*.766,d*.77),(z+.256,w*.253,d*.34)],[gold,blue,steel,steel],32,False)
  band(guard,cx,0,z+.044,w+.01,d+.009,.02)
 for j in range(3):
  cx=x+side*(.075+j*.109)
  tip=(cx+side*(.04+.104*j),.024,3.144-.035*j)
  bar(guard,(cx,0,2.815),tip,.087,gold,.005,6)
  bar(guard,(cx,-.016,2.816),V(tip)-Z*.053,.08,steel,.007,6)
 diamond(guard,x,-.419,2.768,.136,.171,blue,gold)
 diamond(guard,x,-.47,2.77,.06,.111,gem,edge)
 for j in (-1,1):bead(guard,x+j*.182,-.391,2.761,.026,gold)
 bead(el,x,0,2.141,.162,black,.161,.167)
 loft(el,x,0,[(1.58,.097,.098),(1.676,.121,.128),(1.91,.161,.17),(2.08,.162,.173),(2.123,.132,.142)],steel,24,False,.05)
 for z,r in [(1.629,.119),(1.7,.135),(2.053,.176)]:band(el,x,0,z,r,r+.009,.032)
 diamond(el,x+side*.139,-.067,2.105,.099,.177,blue,gold)
 bead(hand,x,0,1.571,.138,blue,.125,.154)
 # Each finger has proximal and distal links around a shared palm grip.
 for j in range(5):
  h=1.5+.049*j
  k='Digit'+q+'_'+str(j)
  t=-side if j==4 else side
  bone(k,(x+t*.064,0,h),(x+t*.079,-.092,h),hand)
  bone(k+'Tip',(x+t*.079,-.092,h),(x,-.102,h),k)
  bar(k,(x+t*.096,.026,h),(x+t*.079,-.09,h),.033,iron,.032,8)
  bar(k+'Tip',(x+t*.079,-.09,h),(x-t*.071,-.095,h),.032,steel,.03,8)
  bead(k,x+t*.075,-.093,h,.035,gold if j==4 else iron)
# Cathedral bell maul built along its bind Z axis.
bone('Mace',(0,0,0),(0,0,1),'Root')
bone('Bell',(0,0,1.94),(0,0,2.57),'Mace')
bone('Impact',(0,0,2.13),(0,0,2.3),'Bell')
k='Mace'
bar(k,(0,0,-.58),(0,0,1.7),.061,leather,.058,16)
for j in range(25):band(k,0,0,-.53+j*.075,.066,.066,.013,gold if j%5==0 else blue)
for z,r in [(-.54,.105),(1.23,.094),(1.37,.116),(1.53,.185),(1.6,.2)]:band(k,0,0,z,r,r,.059)
loft(k,0,0,[(-.81,.012,.012),(-.691,.111,.111),(-.614,.11,.11),(-.55,.066,.066)],[gold,steel,gold],8,False)
k='Bell'
loft(k,0,0,[(1.36,.09,.09),(1.606,.237,.237),(1.87,.295,.295),(2.22,.315,.315),(2.436,.241,.241),(2.54,.123,.123),(2.799,.006,.006)],[steel,gold,red,steel,gold,gold],16,False)
for z,r in [(1.68,.268),(1.837,.302),(2.24,.337),(2.369,.304),(2.497,.198)]:band(k,0,0,z,r,r,.049)
for j in range(8):
 a=pi*j/4
 T=M.Rotation(a,4,'Z')
 outline=[(.139,1.404),(.34,1.68),(.516,1.795),(.398,1.93),(.414,2.18),(.544,2.364),(.273,2.39),(.162,2.53),(.138,2.18)]
 for sign in (-1,1):
  pts=[(x,sign*.046,z) for x,z in outline]
  shield(k,pts,blue,.022,gold)
  diamond(k,.329,.069*sign,2.061,.058,.141,gold)
 for i,(x,z) in enumerate(outline):
  xx,zz=outline[i-1]
  face([vertex(k,(x,-.046,z)),vertex(k,(x,.046,z)),vertex(k,(xx,.046,zz)),vertex(k,(xx,-.046,zz))],iron)
 T=M.Rotation(a+pi/8,4,'Z')
 bar(k,(.308,0,1.902),(.324,0,2.213),.029,fire)
 bar(k,(.326,-.061,2.105),(.326,.061,2.105),.022,edge)
T=M.Identity(4)
# Full enclosed pot helm with visor slit, raised gilded cross and ventilation studs.
T=M.Diagonal((1.1,1.05,1.13,1))
k='Visor';bone(k,(0,0,0),(0,0,.4),'Root')
loft(k,0,0,[(-.306,.22,.248),(-.245,.264,.277),(.051,.267,.294),(.145,.254,.277),(.245,.207,.217),(.317,.12,.137),(.346,.043,.063)],steel,32)
for z,w,d in [(-.287,.245,.268),(.037,.274,.303),(.129,.27,.293)]:band(k,0,0,z,w,d,.026)
for j in range(20):
 t=(j-9.5)*.111
 bar(k,(.266*sin(t),-.295*cos(t),.047),(.266*sin(t),-.295*cos(t),.111),.019,black)
for i in range(3):
 for j in range(-5,6):
  if abs(j)<2:continue
  t=j*.162;bead(k,.267*sin(t),-.29*cos(t),-.047-.056*i,.015,black)
pipe(k,[(0,-.27,-.299),(0,-.319,.078),(0,-.25,.228),(0,-.113,.335),(0,.148,.325)],.032,gold)
for q in [-1,1]:
 bead(k,q*.264,0,.073,.047,gold)
 bar(k,(q*.233,.014,.155),(q*.345,.111,.393),.058,gold,.003,6)
T=M.Identity(4)
bone('Eclipse',(0,.625,2.91),(0,.625,3.24),'Chest')
for i in (-1,1):
 bone('Mantle'+str(i),(.47*i,.196,2.66),(.83*i,.35,2.822),'Chest')
 bone('Infernal'+str(i),(.15*i,0,3.357),(.32*i,.03,3.55),'Helm')
if mog:
 center=V((0,.625,2.91));k='Eclipse'
 for radius,r,c in [(1.035,.029,gold),(1.123,.047,edge),(1.185,.013,fire)]:halo(k,center,radius,r,c,96)
 for i in range(32):
  v=X*sin(i*pi/16)+Z*cos(i*pi/16)
  bar(k,center+v*1.107,center+v*(1.52 if i%8==0 else 1.346 if i%2==0 else 1.235),.046,gold,.002,6)
  bead(k,*(center+v*1.107),.033,fire)
 for i in [-1,1]:
  for j in range(5):
   k='Mantle'+str(i)
   a=V((i*.477,.295,2.55-j*.08));v=V((i*(.81+.109*j),.134,.92-.32*j))
   bar(k,a,a+v*.56,.147,blue,.135,7)
   bar(k,a+v*.56,a+v*.792+Z*.023,.136,red,.079,7)
   bar(k,a+v*.792+Z*.023,a+v+Z*.122,.079,fire,.003,7)
  k='Infernal'+str(i)
  bar(k,(i*.146,0,3.36),(i*.349,.031,3.6),.096,gold,.074)
  bar(k,(i*.349,.031,3.6),(i*.379,.139,3.94),.076,edge,.002)

mesh=b.data.meshes.new('Cathedral iron');mesh.from_pydata(verts,[],faces);mesh.update()
obj=b.data.objects.new('Crick',mesh);s.collection.objects.link(obj)
mesh.polygons.foreach_set('use_smooth',np.array(smooth,dtype=bool))
attr=mesh.color_attributes.new(name='Color',domain='CORNER',type='FLOAT_COLOR')
counts=np.array([len(f) for f in faces])
arr=np.ones((len(mesh.loops),4),dtype='f');arr[:,:3]=np.repeat(colors,counts,axis=0)
attr.data.foreach_set('color',arr.ravel())
uv=mesh.uv_layers.new(name='Plate');v=np.array(verts)
norm=np.array([tuple(f.normal) for f in mesh.polygons])
idx=np.repeat(np.abs(norm).argmax(1),counts)
vs=v[np.array([j for f in faces for j in f])]
uv.data.foreach_set('uv',np.column_stack([vs[np.arange(len(vs)),(idx+i)%3] for i in [1,2]]).astype('f').ravel()*2.3)
mat=b.data.materials.new('Votive steel');mat.use_nodes=True;tree=mat.node_tree;nodes=tree.nodes
col=nodes.new('ShaderNodeVertexColor');col.layer_name='Color'
tex=nodes.new('ShaderNodeTexImage');tex.image=b.data.images.load(str(root/'Forged.png'));tex.image.pack()
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
tree.links.new(col.outputs[0],mix.inputs[1]);tree.links.new(tex.outputs[0],mix.inputs[2])
p=nodes.get('Principled BSDF');tree.links.new(mix.outputs[0],p.inputs['Base Color']);p.inputs['Metallic'].default_value=.53;p.inputs['Roughness'].default_value=.336
mesh.materials.append(mat)
data=b.data.armatures.new('Crick');rig=b.data.objects.new('Regalia',data);s.collection.objects.link(rig)
b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT')
for k,(h,t,parent) in bones.items():
 j=data.edit_bones.new(k);j.head=h;j.tail=t
 if parent:j.parent=data.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
for k in bones:obj.vertex_groups.new(name=k)
for (k,w),indices in groups.items():obj.vertex_groups[k].add(indices,w,'REPLACE')
obj.parent=rig;obj.modifiers.new('Armour','ARMATURE').object=rig
assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in mesh.vertices)
print(len(verts),len(faces),len(bones),flush=True)
exec((root/'movement.py').read_text())

