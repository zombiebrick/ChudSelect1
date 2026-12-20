"""Thorn-bound revenant. Mesh sections built on the imported skeleton's sockets."""
from pathlib import Path
from random import Random
from math import sin,cos,pi
base=Path(__file__).with_name('rebuild.py').read_text()
header,tail=base.split("(out/'Portrait.jpg').write_bytes(image)")
header=header.replace('from sword import forge','from blight import forge')
header=header[:header.index('    if not giant:\n        # Solid')]+header[header.index("    ob=geom('Sculpt'"):]
header=header.replace("(-2,-8,3.3)","(-1.6,-8,2.52)").replace("(-1.37,0,1.2)","(-1.36,0,1.36)").replace('else 800','else 1100').replace('else 500','else 665')
exec(header)
original_create=create

def anatomy():
    rng=Random(186)
    shaft=(.036,.024,.014);raw=(.114,.058,.015)
    forest=(.029,.064,.022);wick=(.098,.131,.029)
    black=(.009,.011,.012);steel=(.042,.046,.047);edge=(.183,.154,.108)
    P=[];T=[];C=[];I=[];A=[]
    def grid(bone,n,m,fn,shine):
        a=len(P)
        for j in range(m):
            for i in range(n):
                x,y,z,c=fn(j,i)
                P.append((x,y,z));I.append(names.index(bone))
                A.append([2,shine])
                C.append(np.array(c)*rng.uniform(.58,1.27))
                if j:
                    k=a+n*j+i;l=a+n*j+(i+1)%n
                    T.extend([(k-n,l-n,k),(l-n,l,k)])
        for i in range(1,n-1):
            k=a+n*(m-1)
            T.extend([(a,a+i+1,a+i),(k,k+i,k+i+1)])
    def branch(bone,knots,c=shaft,n=7,shine=.08):
        q=np.array(knots,float)
        d=np.gradient(q[:,:3],axis=0)
        u=np.array([0,0,1.]) if abs(d[0,2])<.86*np.linalg.norm(d[0]) else np.array([0.,1.,0.])
        axes=[]
        for f in d:
            r=np.cross(f,u);r/=np.linalg.norm(r)
            u=np.cross(r,f);u/=np.linalg.norm(u)
            axes.append((u,r))
        def sample(j,i):
            t=i*2*pi/n
            z,x=axes[j]
            p=q[j,:3]+q[j,3]*(x*sin(t)+z*cos(t))*(1+.084*sin(i*13.1+j*.79))
            return (*p,np.array(c)*(.53+.69*cos(4*t)**2+.46*(i%3==1)))
        grid(bone,n,len(q),sample,shine)
    def leaf(bone,path,width,c,normal=(0,0,1),shade=.2,thick=.24):
        q=np.asarray(path,float);d=np.gradient(q,axis=0)
        D=np.cross(d,np.array(normal));D/=np.linalg.norm(D,axis=1)[:,None]
        N=np.cross(D,d);N/=np.linalg.norm(N,axis=1)[:,None]
        def sample(j,i):
            t=i*pi/4
            w=width[j]
            p=q[j]+D[j]*sin(t)*w*(.85+rng.random()*.27)+N[j]*cos(t)*w*thick*(1.65 if i==0 else .65)
            return (*p,np.array(c)*[1.89,.53,1.37,.89,.35,.42,1.09,.83][i]*(.75+.4*j/len(q)))
        grid(bone,8,len(q),sample,shade)
    # A gently cupped cross section, raised midrib and round lobe edges.
    def frond(bone,path,radius,direction,pigment):
        p0,p1,p2,p3=np.array(path)
        n=5
        t=np.linspace(0,1,n)[:,None]
        u=1-t
        q=u**3*p0+3*u*u*t*p1+3*u*t*t*p2+t**3*p3
        tangent=np.gradient(q,axis=0)
        side=np.cross(tangent,np.array(direction))
        side/=np.linalg.norm(side,axis=1)[:,None]
        face=np.cross(side,tangent)
        face/=np.linalg.norm(face,axis=1)[:,None]
        phase=rng.uniform(-3,3)
        def sample(j,i):
            f=j/(n-1)
            x=[0,.43,1,.46,0,-.44,-1,-.43][i]
            z=[.245,.068,-.061,-.055,.045,-.04,-.04,.056][i]
            z+=.16*x*sin(4*f+phase)+.087*abs(x)*cos(14*f+phase)
            w=radius*[.045,.71,1,.57,.022][j]
            if bone!='Portrait':
                # Offset the two sets of lobes along the stem, with a deep V between.
                w=radius*[.036,1.06,.49,.85,.026][j]*(1+.13*x*sin(phase+j))
                notch=[0,-.53,.32,-.19,0][j]*x*x
                p=q[j]+w*(x*side[j]+z*face[j])+tangent[j]*(notch+.23*x*sin(phase+j))
            else:
                p=q[j]+w*(x*side[j]+z*face[j])
            c=np.array(pigment)*[1.54,.93,.85,.55,.45,.57,1.11,.74][i]*(.53+.66*f)
            c+=np.array([.047,.043,.003])*(f**2+(.3 if i==0 else 0))
            return (*p,c)
        start=len(A)
        grid(bone,8,n,sample,.075)
        for i in range(start,len(A)):
            A[i]=[6+(i-start)//8/(n-1),[0,.43,1,.46,0,.44,1,.43][(i-start)%8]]
    lush=[(.009,.061,.039),(.035,.147,.052),(.209,.252,.042),(.094,.15,.018),(.012,.089,.055)]
    def readout():
        return np.array(P),list(T),np.array(C),np.eye(41)[I],np.array(A)
    # A single welded humanoid of thick branching stems.
    branch('Body',[(0,.824,0,.145),(0,.908,0,.187),(0,1.083,0,.155),(0,1.23,0,.167),(0,1.42,.013,.217),(0,1.525,0,.162),(0,1.699,.048,.099)],n=16)
    # Superelliptic jaw planes, projected chin and tapered occiput.
    skull=[(1.647,.056,.114,.071),(1.677,.09,.116,.111),
           (1.714,.118,.092,.134),(1.758,.139,.074,.155),
           (1.804,.143,.068,.162),(1.859,.157,.067,.173),
           (1.908,.151,.064,.18),(1.951,.155,.063,.178),
           (2.008,.146,.054,.161),(2.046,.107,.034,.124),
           (2.069,.062,.022,.064),(2.077,.028,.018,.035)]
    def head(j,i):
        h,w,center,d=skull[j]
        a=2*pi*i/32
        power=.67 if j<5 else .84
        return (w*np.sign(sin(a))*abs(sin(a))**power,h,
                center+d*np.sign(cos(a))*abs(cos(a))**power,shaft)
    grid('Portrait',32,len(skull),head,.08)
    for side in (-1,1):
        branch('Portrait',[(side*.139,1.796,.06,.015),(side*.163,1.815,.061,.022),(side*.179,1.871,.048,.027),(side*.181,1.912,.034,.017)],n=10)
    for side in (-1,1):
        s=str(side)
        branch('Hip'+s,[(.113*side,.974,0,.118),(.158*side,.813,.033,.153),(.185*side,.661,.049,.131),(.195*side,.475,.05,.083)],n=12)
        branch('Knee'+s,[(.195*side,.526,.045,.082),(.21*side,.367,-.014,.101),(.199*side,.156,-.01,.061),(.198*side,.098,-.01,.062)],n=10)
        branch('Foot'+s,[(.198*side,.09,-.093,.076),(.202*side,.083,.045,.084),(.215*side,.065,.159,.066),(.211*side,.061,.237,.039)],n=10)
        branch('Body',[(0,1.398,0,.176),(.205*side,1.473,.028,.184),(.414*side,1.486,0,.104)],n=12)
        arm,elbow,palm=[M[names.index(n+s),:3,3] for n in ('Arm','Glove','Fist')]
        branch('Arm'+s,[(*arm,.151),(*(.52*arm+.48*elbow),.141),(*elbow,.084)],n=11)
        branch('Glove'+s,[(*elbow,.098),(*(.72*elbow+.28*palm),.124),(*palm,.07)],n=11)
        branch('Fist'+s,[(*palm,.106),(*(palm+(.02,.009,.082)),.092)])
    p,t,c,w,uv=readout()
    q,faces,color,weights,_=rebuild((p,np.array(t),c,w,uv))
    x,y,z=q.T
    z*=1-.164*np.clip((.37-abs(x))*9,0,1)*np.clip((y-1.14)*8,0,1)
    y-=y.min()
    # Sculpt in portrait coordinates before decimating so the planes survive the collapse.
    def relief(cx,cy,a,b):
        return np.exp(-((x-cx)/a)**2-((y-cy)/b)**2)
    sculpt=.055*relief(0,1.825,.031,.031)+.032*relief(0,1.878,.024,.067)
    sculpt+=.018*relief(0,1.736,.083,.042)-.012*relief(0,1.739,.052,.013)
    sculpt+=.034*relief(0,1.69,.07,.034)
    for side in (-1,1):
        sculpt+=.025*relief(.089*side,1.867,.042,.034)
        sculpt-=.014*relief(.11*side,1.792,.033,.038)
        sculpt-=.023*relief(.077*side,1.916,.045,.022)
        sculpt+=.024*relief(.069*side,1.943+.12*abs(x),.061,.019)
        sculpt+=.013*relief(.026*side,1.817,.018,.014)
    frontal=np.clip((z-.098)*13,0,1)*np.clip((y-1.655)*16,0,1)
    z+=frontal*(sculpt+.036+np.minimum(.036,2*x*x))
    # Taper the temples into the brow and carry the skull back over the nape.
    x*=1-.055*np.exp(-((y-1.966)/.031)**2)
    z-=.025*np.clip((y-1.915)*8,0,1)*np.clip((.12-z)*7,0,1)
    old=geom('Stalk',q,np.array(faces))
    activate(old)
    mod=old.modifiers.new('Collapse','DECIMATE')
    mod.ratio=.094
    mod.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh=old.data
    query=kdtree.KDTree(len(q))
    for i,pt in enumerate(q):query.insert(pt,i)
    query.balance()
    q=np.array([v.co[:] for v in mesh.vertices])@B
    idx=np.array([query.find(v)[1] for v in q])
    faces=[tuple(f.vertices) for f in mesh.polygons]
    normal=np.array([v.normal[:] for v in mesh.vertices])@B
    x,y,z=q.T
    bands=np.sin(71*x+18*z+4*np.cos(9*y+16*x)+26*z*np.sin(y*13))
    grit=np.sin(133*x+213*z)*np.cos(127*y-49*x)
    grain=np.clip((.53+.47*bands)**3+.18*grit,0,1)
    moss=.5+.5*np.sin(x*24+y*22)*np.sin(z*29+3*np.sin(y*21))
    color=np.array([.026,.013,.009])+np.outer(moss,[.028,.051,.007])+np.outer(grain,[.159,.103,.021])
    color*=np.clip(.83+normal[:,1]*.65+.35*grit,.24,1.65)[:,None]
    q+=normal*(.005*bands+.002*grit)[:,None]*np.clip(y[:,None]*8,0,1)*np.clip((1.742-y[:,None])*11,0,1)
    weights=weights[idx]
    uv=np.zeros((len(q),2))
    bpy.data.objects.remove(old,do_unlink=True)
    P.clear();T.clear();C.clear();I.clear();A.clear()
    H='Portrait'
    for side in (-1,1):
        def X(path):return [(side*x,y,z) for x,y,z in path]
        def K(path):return [(side*x,y,z,w) for x,y,z,w in path]
        s=str(side)
        # A curved, fluted cuirass with a narrow keel and rolled collar.
        def cuirass(j,i):
            h,w,d,r=[(.976,.135,.182,.036),(1.085,.175,.207,.04),(1.21,.188,.223,.037),
                     (1.345,.249,.237,.043),(1.443,.319,.228,.06),(1.529,.343,.196,.082),
                     (1.574,.238,.124,.081)][j]
            t=i*pi/12
            u=abs(sin(t))
            v=cos(t)
            x=w*sin(t)
            y=h+(.109-.009*j)*u-.055*max(0,v)**6
            z=.029+d*v+r*max(0,v)**12
            patina=np.array([.044,.07,.061])*(1+.24*cos(4*t)+.21*j/6)
            if j in (0,6):patina=np.array([.171,.114,.047])
            return (x,y,z,patina)
        # Single shell, integrated keel.
        if side==1:grid("Body",24,7,cuirass,.62)
        for h,w,z in [(1.006,.138,.242),(1.5,.31,.273)]:
            branch("Body",K([(0,h-.035,z,.012),(.099,h+.018,z-.034,.014),(w*.81,h+.066,z*.69,.012),(w,h+.078,.055,.007)]),(.153,.094,.029),7)
        leaf("Body",X([(.009,1.091,.259),(.038,1.293,.296),(.115,1.425,.249),(.284,1.586,.146)]),
             [.004,.037,.061,.004],(.046,.127,.073),(.33*side,0,1),.55,.28)
        # A woody runner over each shoulder and a second one along the scapula.
        for bone,runner,ends in [
            ('Arm'+s,[(.25,1.53,.08),(.422,1.717,.047),(.573,1.72,-.18),(.583,1.61,-.382)],[
                (.56,1.45,.152),(.562,1.536,-.17),(.604,1.357,-.146),(.47,1.465,-.312),(.481,1.275,-.254)]),
        ]:
            # Grow out of the socket, round the elbows and bury the last ring.
            # Keep the original junction centres so leaf pivots stay registered.
            wood=np.array([.055,.037,.016])
            nodes=np.array(runner)
            # Sink the base into its own bone's socket. A root extrapolated
            # towards the chest swings out through the cuirass on arm rotation.
            root=np.array([.058,1.455,-.041]) if bone=='Body' else M[names.index(bone),:3,3]*[side,1,1]
            # Arc directly out of the shoulder instead of doubling back over
            # the chest. Keep the first bend tangent to the socket.
            nodes[0]=root*.55+nodes[1]*.45
            nodes[0,2]-=.018
            socket=.52*root+.48*nodes[0]
            path=[(*root,.004),(*socket,.024),(*nodes[0],.04),
                  (*(nodes[0]*.65+nodes[1]*.35),.041)]
            for idx,r in [(1,.033),(2,.021)]:
                center=nodes[idx]
                path.extend([(*(center*.78+nodes[idx-1]*.22),r+.004),
                             (*center,r),(*(center*.78+nodes[idx+1]*.22),r-.003)])
            path.extend([(*(nodes[2]*.43+nodes[3]*.57),.011),(*nodes[3],.001)])
            branch(bone,K(path),wood,8)
            for j,end in enumerate(ends):
                joint=np.array(runner[1+j//2])
                tip=np.array(end)+([.086,.058,.048 if j==0 else -.086] if bone!=H and bone!="Body" else [.067,.048,-.155])+np.array([.023*side,.044*side*sin(4*j),-.029*side])
                fork=joint*.85+tip*.15+[.006,.014,.009]
                start=joint*.71+tip*.29
                bud=.88*start+.12*fork
                branch(bone,K([(*joint,.016),(*fork,.011),(*bud,.006),(*start,.002)]),wood,6)
                lift=np.array([.003,.105,-.022])
                normal=(.43*side,.625,1 if tip[2]>0 else -.83)
                frond(bone,X([start,start*.62+tip*.38+lift,start*.28+tip*.72+lift*.51,tip]),.105+.025*(j%2),normal,lush[(j+side+2)%5])
        for j in range(5):
            t=(j-2)*1.143
            dx=sin(t);dz=cos(t)
            leaf('Knee'+s,X([(.202+dx*.09,.105,.029+dz*.09),(.2+dx*.107,.32,.117*dz),(.2+dx*.127,.429,.03+.116*dz),(.2+dx*.183,.626+.05*cos(j),.05+.147*dz)]),[.003,.089,.079,.002],steel if j%2==0 else shaft,(side*dx,.12,dz),.6)
        leaf('Knee'+s,X([(.21,.278,.141),(.211,.435,.197),(.211,.542,.174),(.221,.614,.123)]),[.002,.128,.109,.003],(.09,.093,.092),shade=.76)
        for j in range(3):
            x=.2+(j-1)*.056
            leaf('Foot'+s,X([(x,.062,.296),(x,.096,.19),(x,.144,.057),(x,.226,.007)]),[.006,.069,.062,.003],steel,(0,.7,1),.54,.49)
        arm,elbow,palm=[M[names.index(n+s),:3,3] for n in ('Arm','Glove','Fist')]
        for nm,a,b,width in [('Arm',arm,elbow,.14),('Glove',elbow,palm,.125)]:
            d=b-a;u=np.cross(d,[0,1,0]);u/=np.linalg.norm(u);r=np.cross(d,u);r/=np.linalg.norm(r)
            for j in range(6):
                v=u*cos(j*pi/3)+r*sin(j*pi/3)
                leaf(nm+s,[a-.104*d+width*1.23*v,a+width*1.19*v,a+.46*d+v*width,b+width*.53*v],[.002,.079,.091,.002],steel if j%2 else shaft,v,.6)
        fingers=len(A)
        # Clenched finger plates around each grip.
        for j in range(4):
            if side<0:
                sword=M[names.index("FloretCaster")]
                path=[(*(sword[:3,:3]@np.array([x,y,-.071+j*.049])+sword[:3,3]),width) for x,y,width in [(-.081,.066,.041),(-.138,.032,.044),(-.094,-.112,.046),(.039,-.137,.038),(.121,-.065,.028)]]
                branch("Fist"+s,path,steel,7,.66)
                continue
            a=palm+np.array([.042*(j-1.5),0,.024])
            branch('Fist'+s,[(*(a+[0,.081,.008]),.041),(*(a+[0,.051,.104]),.039),(*(a+[0,-.043,.12]),.033),(*(a+[0,-.082,.035]),.024)],steel,6,.61)
        for f in range(fingers,len(A)):
            A[f]=[0,0];C[f]*=[1.6,.97,.41]
        for j in range(3):
            dx=.056*(j-1)
            branch('Knee'+s,K([(.219+dx,.077,.112,.015),(.198+dx,.214,.095,.014),(.222+dx,.352,.166,.021),(.203+dx,.421,.212,.011),(.23+dx,.496,.213,.001)]),shaft,5)
            branch('Foot'+s,K([(.198+dx,.062,-.045,.058),(.205+dx,.069,.058,.063),(.203+dx,.058,.202,.049),(.212+dx,.009,.277,.005)]),steel,6,.7)
        start=len(A)
        for j in range(4):
            h=1.109+.116*j
            x=.145+.055*j
            z=.147+j*.015
            branch('Body',K([(.006,h-.063,z-.039,.008),(.057,h-.043,z+.007,.021),(.132,h+.051,z-.029,.025),(x,h+.166,.051,.021),(x-.044,h+.149,-.104,.006)]),raw if j%2 else forest,5)
        # Sap channels and tendons across limbs.
        for j in [-1,1]:
            branch('Hip'+s,K([(.115,.959,.078*j,.012),(.213,.845,.122*j+.036,.026),(.158,.68,.117*j+.044,.021),(.196,.504,.074*j+.05,.002)]),raw,5)
            branch('Knee'+s,K([(.181,.492,.089*j+.037,.018),(.226,.369,.104*j-.012,.017),(.171,.288,.086*j,.017),(.186,.124,.049*j,.003)]),forest,5)
            branch('Arm'+s,[(*(arm+[0,0,.11*j]),.019),(*(.63*arm+.37*elbow+[0,.059,.131*j]),.024),(*(.29*arm+.71*elbow+[0,.042,.101*j]),.021),(*(elbow+[0,0,.036*j]),.004)],raw,5)
        for n in [-1,0,1]:
            branch("Foot"+s,K([(.204+n*.049,.081,.109,.033),(.204+n*.054,.061,.19,.034),(.205+n*.067,.036,.234,.022),(.209+.073*n,.012,.265,.003)]),raw,5)
        A[start:]=[[0,0]]*(len(A)-start)
    pv,pt,pc,pw,pu=readout()
    seen=len(q)
    x,y,z=q.T
    # Center the photographic nose. Give the temples extra texture space.
    fm=(y>1.653)&(y<2.067)&(abs(x)<.175)&(z>.106)
    facepolys=np.array([np.all(fm[list(row)]) for row in faces])
    uv[fm,0]=np.clip(.47+x[fm]/.319,.005,.995)
    uv[fm,1]=np.clip((y[fm]-1.669)/.34,.005,.995)
    strength=np.clip((.164-abs(x))/.058,0,1)*np.clip((y-1.672)*17,0,1)*np.clip((2.013-y)*18,0,1)
    for flag,row in zip(facepolys,faces):
        if not flag:strength[list(row)]=0.042
    scalp=np.clip((y-1.574)*11,0,1)[:,None]
    color=color*(1-scalp)+scalp*(color*[.31,.86,.57]+[.023,.053,.014])
    color[fm]=np.array([.046,.094,.016])+np.outer(strength[fm],[.544,.784,.463])
    weights[(y>1.694)&(abs(x)<.224)]=np.eye(41)[names.index('Portrait')]
    print('Portrait',facepolys.sum())
    faces+=[tuple(i+seen for i in row) for row in pt]
    facepolys=np.r_[facepolys,np.zeros(len(pt),bool)]
    q=np.vstack((q,pv));weights=np.vstack((weights,pw));color=np.vstack((color,pc));uv=np.vstack((uv,pu))
    # Retain the hand sockets and blade dimensions. Sculpt the waist and taper the cheeks.
    x,y,z=q.T
    head=np.clip((y-1.61)*13,0,1)*np.clip((.252-abs(x))*14,0,1)
    waist=np.exp(-((y-1.194)/.39)**2)*np.clip((.503-abs(x))*7,0,1)
    x*=1-.16*waist-.102*head
    z-=head*.13*(z-.034)
    y-=head*.147*(y-1.732)
    # Softer brow projection, more natural occipital curve.
    z-=head*np.clip((z-.11)*10,0,1)*.018*np.exp(-((y-1.89)/.074)**2)
    # Bias-cut hood. Roll the front opening into a dark lining and gather the
    # rear panels over the nape. Keep this accessory separate from portrait UVs.
    P.clear();T.clear();C.clear();I.clear();A.clear()
    cloth=np.array([.019,.074,.041])
    trim=np.array([.217,.139,.044])
    def hood(j,i):
        angle=-2*pi*i/40
        v=cos(angle);u=sin(angle)
        w,h,center,depth=[(.142,.181,1.788,.136),(.154,.211,1.78,.194),
            (.165,.225,1.779,.223),(.171,.229,1.78,.222),(.187,.243,1.785,.202),
            (.211,.271,1.778,.126),(.224,.279,1.769,.028),(.216,.249,1.759,-.089),
            (.179,.191,1.719,-.178),(.104,.135,1.69,-.229),(.027,.052,1.68,-.254)][j]
        fold=.008*sin(7*angle+j*.4)+.006*cos(11*angle-j*.21)
        edge=max(0,1-j/6)
        xx=(w+fold)*u*(1-.19*v)
        yy=center+h*v+fold*.37-.022*edge*max(0,v)**16
        zz=depth+edge*(.056*max(0,v)**4-.06*u*u)+.008*sin(4*angle)
        dye=trim if j==2 else cloth*(.35 if j<=1 else .79+.18*cos(angle*5+j*.22))
        return (xx,yy,zz,dye)
    grid("Portrait",40,11,hood,.03)
    # Remove the cap across the face opening.
    T[-76:]=T[-75::2]
    def collar(j,i):
        a=2*pi*i/36
        w,h,d=[(.22,1.414,.216),(.357,1.495,.249),(.394,1.538,.241),(.336,1.585,.228),(.249,1.638,.201),(.179,1.635,.159)][j]
        return (sin(a)*w,h+.039*abs(sin(a))-.078*max(0,cos(a))**6+.013*sin(5*a+j),d*cos(a)+.019,cloth*(.72+.19*j))
    grid("Body",36,6,collar,.02)
    for i in range(len(A)):A[i]=[5.7,.05]
    hp,ht,hc,hw,hu=readout()
    faces+=[tuple(i+len(q) for i in row) for row in ht]
    facepolys=np.r_[facepolys,np.zeros(len(ht),bool)]
    q=np.vstack((q,hp));weights=np.vstack((weights,hw));color=np.vstack((color,hc));uv=np.vstack((uv,hu))
    sword=rigid('FloretCaster')
    v,fs,c,w,u=sword
    m=bpy.data.meshes.new(label)
    m.from_pydata(xyz(np.vstack((q,v))).tolist(),[],faces+[tuple(row+len(q)) for row in fs])
    for mat in [globals()['green'],globals()['portrait'],globals()['leaf']]:m.materials.append(mat)
    mid=np.r_[facepolys.astype(int),np.full(len(fs),2)].astype('i')
    m.polygons.foreach_set('material_index',mid)
    m.polygons.foreach_set('use_smooth',np.ones(len(mid),bool))
    c=np.vstack((color,c))
    col=m.color_attributes.new(name='Rind',type='FLOAT_COLOR',domain='POINT')
    col.data.foreach_set('color',np.column_stack([c,np.ones(len(c))]).astype('f').ravel())
    uv=np.vstack((uv,u))
    layer=m.uv_layers.new(name='FaceUV')
    ids=np.zeros(len(m.loops),'i')
    m.loops.foreach_get('vertex_index',ids)
    layer.data.foreach_set('uv',uv[ids].astype('f').ravel())
    m.update()
    bm=bmesh.new();bm.from_mesh(m);bm.verts.ensure_lookup_table()
    visited={bm.verts[0]};stack=list(visited)
    for vert in stack:
        for edge in vert.link_edges:
            other=edge.other_vert(vert)
            if other not in visited:
                visited.add(other);stack.append(other)
    assert len(visited)==seen
    stats=dict(vertices=seen,armor=int(np.sum(pu[:,0]>=2)),naturalDetails=int(np.sum((pu[:,0]==0)|(pu[:,0]==3))),connected=len(visited),weapon=len(v),boundary=sum(not e.is_manifold for e in bm.edges if e.verts[0] in visited))
    print('Connected',stats,flush=True)
    (out/'RootTopology.json').write_text(json.dumps(stats,indent=2))
    bm.free()
    return obj(label,m),np.vstack((q,v)),c,np.vstack((weights,w)),uv

tail=tail.replace('BriarForms.bytes','RootBodyStage.bytes').replace("'05-'","'11-'")
tail=tail[:tail.index('        initial=create')]+'''
        if not giant:
            mx=portrait.node_tree.nodes.new('ShaderNodeMixRGB');mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1
            vc=portrait.node_tree.nodes.new('ShaderNodeVertexColor');vc.layer_name='Rind'
            portrait.node_tree.links.new(tex.outputs[0],mx.inputs[1])
            portrait.node_tree.links.new(vc.outputs[0],mx.inputs[2])
            portrait.node_tree.links.new(mx.outputs[0],portrait.node_tree.nodes.get('Principled BSDF').inputs[0])
        for mat in [green,leaf]:
            nt=mat.node_tree
            bs=nt.nodes.get('Principled BSDF')
            bs.inputs['Metallic'].default_value=.0
            bs.inputs['Roughness'].default_value=.63 if mat==green else .47
            noise=nt.nodes.new('ShaderNodeTexNoise')
            noise.inputs['Scale'].default_value=83
            noise.inputs['Detail'].default_value=4
            normal=nt.nodes.new('ShaderNodeBump')
            normal.inputs['Strength'].default_value=.47
            normal.inputs['Distance'].default_value=.026
            nt.links.new(noise.outputs[0],normal.inputs['Height'])
            nt.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
        nt=green.node_tree
        bs=nt.nodes.get("Principled BSDF")
        sep=nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(nt.nodes.new("ShaderNodeTexCoord").outputs["UV"],sep.inputs[0])
        test=nt.nodes.new("ShaderNodeMath");test.operation="COMPARE"
        test.inputs[1].default_value=4.0
        test.inputs[2].default_value=.01
        nt.links.new(sep.outputs[0],test.inputs[0])
        nt.links.new(test.outputs[0],bs.inputs["Emission Strength"])
        bs.inputs["Emission Color"].default_value=(1.5,4,.08,1)
        forged=True
        if giant:ob,p,c,w,uv=original_create(rebuild(src),extras)
        else:ob,p,c,w,uv=anatomy()
'''+tail[tail.index('        export(ob'):].replace("        render(label+'-rebuilt.png')","""        if not giant:
            render('Hollow.png')
            cam=scene.camera
            cam.location=(-1.35,-7,2.58)
            cam.rotation_euler=(Vector((0,0,1.785))-cam.location).to_track_quat('-Z','Y').to_euler()
            cam.data.ortho_scale=1.19
            scene.render.resolution_x=685;scene.render.resolution_y=572
            render('HollowFace.png')
            for suffix,eye in [('Profile',(6,-2,2.12)),('Nape',(-3.2,6,2.75))]:
                cam.location=eye
                cam.rotation_euler=(Vector((0,0,1.84))-cam.location).to_track_quat('-Z','Y').to_euler()
                render('Hollow'+suffix+'.png')
            bm=bmesh.new();bm.from_mesh(ob.data)
            bm.verts.ensure_lookup_table()
            cut=[bm.verts[i] for i in np.where(uv[:,0]>=2)[0]]
            bmesh.ops.delete(bm,geom=cut,context='VERTS')
            bm.to_mesh(ob.data);bm.free();ob.data.update()
            cam=scene.camera
            cam.location=(-1.3,-7,2.58)
            cam.rotation_euler=(Vector((0,0,1.02))-cam.location).to_track_quat('-Z','Y').to_euler()
            cam.data.ortho_scale=2.89
            scene.render.resolution_x=835;scene.render.resolution_y=703
            render('HollowUnmasked.png')""")
exec(tail)
review=Path(__file__).with_name('review_forms.py').read_text()
exec(review.replace('BriarForms.bytes','RootBodyStage.bytes').replace('BriarReady.bytes','RootBody.bytes').replace('audit.json','RootAudit.json').replace("'05-'","'11-'"))











