"""Repoussé lion spaulders, a bombé breast and rolled gilt-edged faulds."""
def royal_harness():
    from random import Random
    dents=Random(143)
    global T
    old=T.copy()
    def mix(a,c,t):
        return tuple(x+(y-x)*t for x,y in zip(a,c))
    # A dark steel field leaves room for the warm chased brass to catch light.
    field=mix(steel,black,.37)
    field2=mix(steel,iron,.08)
    burnish=mix(gold,edge,.33)
    ochre=mix(gold,leather,.45)
    brown=mix(leather,black,.34)
    cold=mix(iron,steel,.42)
    velvet=(.139,.009,.009)
    def ellipse(k,x,y,z,w,d,h,c,n=10):
        bead(k,x,y,z,w,c,d,h,n)
    def wire(k,path,r,c,n=6):
        rows=[]
        v=None
        for j,p in enumerate(path):
            p=V(p)
            tangent=(V(path[min(j+1,len(path)-1)])-V(path[max(0,j-1)])).normalized()
            if v is None: v=tangent.orthogonal().normalized()
            v=(v-tangent*v.dot(tangent)).normalized()
            u=tangent.cross(v)
            rows.append([p+r*(v*cos(2*pi*i/n)+u*sin(2*pi*i/n)) for i in range(n)])
        rings(k,rows,c,True)
    def rivet(k,p,r,c=burnish):
        bar(k,V(p)+.005*Y,V(p)-r*.48*Y,r,c,r*.67,n=8)
    # Curved moulding, given outer wall coordinates in increasing height.
    def shell(k,samples,cols,n=48):
        rows=[]
        for z,w,d,point in samples:
            row=[]
            for j in range(n):
                a=2*pi*j/n
                y=-cos(a)
                row.append((w*sin(a),y*d,z-point*max(0,-y)**5))
            rows.append(row)
        rings(k,rows,cols,True)
    # Formed in three sliding lames, joined over a dark leather foundation.
    loft('Spine',0,0,[(1.88,.404,.274),(2.08,.364,.249),(2.32,.437,.312),
                    (2.5,.481,.32)],brown,36)
    for i in range(3):
        z=2.027+.119*i
        w=.403+.026*i;d=.28+.025*i
        shell('Spine',[(z,w-.016,d-.013,.027),(z+.014,w,d,.027),
                        (z+.027,w-.003,d-.004,.026),(z+.059,w-.007,d-.007,.023),
                        (z+.122,w+.005,d+.007,.013),(z+.195,w+.034,d+.024,.008)],
              [ochre,edge if i==0 else cold,iron if i==0 else steel,field2,steel])
    # Raised median keel, and shoulder clearance cut back on both sides.
    cuirass=[(2.373,.44,.329,.112),(2.399,.469,.352,.125),(2.416,.473,.356,.125),
        (2.429,.474,.349,.123),(2.473,.502,.371,.103),(2.56,.555,.41,.064),
        (2.674,.599,.431,.032),(2.774,.595,.395,.012),
        (2.841,.531,.335,0),(2.9,.412,.26,0),(2.92,.245,.176,0)]
    shell('Chest',cuirass,[ochre,burnish,edge,field,steel,field2,field2,steel,field,blue],64)
    def chest_depth(x,z):
        for a,c in zip(cuirass,cuirass[1:]):
            h=1-min(1,(x/.565)**2)
            low=a[0]-a[3]*h**2.5;high=c[0]-c[3]*h**2.5
            if z<=high:
                f=max(0,min(1,(z-low)/max(.0001,high-low)))
                w=a[1]+(c[1]-a[1])*f
                return -(a[2]+(c[2]-a[2])*f)*sqrt(max(.08,1-(x/w)**2))
        return -.162
    def relief(x,z,d=.017):
        return (x,chest_depth(x,z)-d,z)
    def strip(k,fn,c,n=30):
        # The strip is swept with a shallow convex centre and rolled edges.
        rows=[]
        for i in range(n+1):
            row=[]
            for x,d in [(-.98,-.014),(0,-.015),(.98,-.014),(1,.002),(.92,.011),(.79,.008),(0,.018),(-.79,.008),(-.92,.011),(-1,.002)]:
                row.append(fn(i/n,x,d))
            rows.append(row)
        # Run the colours along the strap rather than across its length.
        previous=None
        for row in rows:
            ids=[vertex(k,p) for p in row]
            if previous is None: face(ids[::-1],ochre)
            else:
                for j,col in enumerate([ochre,brown,brown,ochre,edge,gold,c,c,gold,edge]):
                    face([previous[j-1],previous[j],ids[j],ids[j-1]],col,True)
            previous=ids
        face(previous,ochre)
    def arch(f,w,d):
        x=-.443+.886*f
        h=2.488-.145*(1-(x/.443)**2)+w*.053
        return relief(x,h,.015+d)
    strip('Chest',arch,ochre)
    for sign in [-1,1]:
        def strap(f,w,d):
            w*=-sign
            z=2.565+.3*f-.041*w
            x=sign*(.061+.328*f+.061*w)
            return relief(x,z,.024+d)
        strip('Chest',strap,burnish,18)
        for i in range(3):
            rivet('Chest',strap(.195+i*.276,0,.017),.015,ochre)
        # Chased curls laid directly on the breast.
        for i in range(2):
            path=[]
            for j in range(15):
                f=j/14
                a=.2+f*4.3
                r=(.123-.092*f)*(.92-i*.28)
                x=(.304+i*.079-r*cos(a))*sign
                z=2.575+.061*i-r*.65*sin(a)
                path.append(relief(x,z,.014))
            wire('Chest',path,.0075,gold)
        for i in range(4):
            f=.1+.089*i
            rivet('Chest',arch(f if sign<0 else 1-f,0,.02),.011,edge)
    # The ornamental brass clasp sits directly above the sloping plackart.
    ellipse('Chest',0,-.453,2.545,.091,.053,.1,ochre,16)
    halo('Chest',(0,-.492,2.545),.077,.011,edge,22)
    for i in range(8):
        a=i*pi/4
        ellipse('Chest',.044*cos(a),-.501,2.545+.044*sin(a),.022,.012,.022,burnish,7)
    ellipse('Chest',0,-.515,2.545,.031,.013,.031,gold,10)
    # One high, cut-away bevor at the cheek with a crimson velvet lining.
    loft('Neck',0,-.032,[(2.821,.235,.18),(2.963,.183,.156),(3.104,.142,.127)],brown,28)
    loft('Chest',0,0,[(2.84,.391,.298),(2.878,.343,.277),(2.98,.243,.212),(3.015,.201,.192)],velvet,36)
    shell('Chest',[(2.858,.41,.293,.119),(2.875,.416,.306,.117),
        (2.889,.402,.305,.117),(2.934,.318,.268,.108),
        (2.982,.259,.247,.087),(3.036,.252,.245,.111),(3.049,.254,.25,.113),
        (3.051,.233,.224,.113),(3.012,.206,.188,.09)],
        [ochre,burnish,steel,field,field,edge,gold,black],48)
    for i in range(-5,6):
        a=i*.223
        rivet('Chest',(.255*sin(a),-.244*cos(a),3.003-.104*max(0,cos(a))**5),.011,ochre)
    # Four-sided gilt buckle with rolled corners and leather keeper loops.
    loft('Body',0,0,[(1.785,.419,.26),(1.91,.437,.299),(2.022,.421,.298)],brown,36)
    T=old@M.Diagonal((1.055,1.08,1,1))
    shell('Body',[(1.869,.445,.313,0),(1.879,.456,.322,0),(1.892,.458,.324,0),
                  (1.973,.449,.319,0),(1.997,.447,.317,0),(2.003,.433,.313,0)],
                  [black,ochre,leather,brown,ochre])
    for side in (-1,1):
        for a in [.445,.665,.915,1.218,1.55]:
            x=side*.457*sin(a);y=-.326*cos(a)
            if a in (.665,1.218):
                T=old@M.Diagonal((1.055,1.08,1,1))@M.Translation((x,y,1.938))@M.Rotation(a*side,4,'Z')
                loft('Body',0,0,[(-.087,.03,.018),(-.073,.034,.023),(.072,.034,.023),(.086,.03,.018)],gold,12)
                T=old@M.Diagonal((1.055,1.08,1,1))
            else:rivet('Body',(x,y,1.936),.016)
    path=[(-.151,-.325,1.993),(-.108,-.351,2.028),(.108,-.351,2.028),(.151,-.325,1.993),(.151,-.325,1.881),(.108,-.351,1.85),(-.108,-.351,1.85),(-.151,-.325,1.881)]
    shield('Body',path,burnish,.059)
    wire('Body',path+[path[0]],.012,gold)
    for side in (-1,1):
        for h in (1.889,1.986):rivet('Body',(side*.112,-.359,h),.012,edge)
    T=old
    # The beasts are built in a tangent frame on each spaulder.
    def lion(k):
        # Lobed sunburst embossed around the face.
        rows=[]
        for y,r in [(.018,.16),(-.008,.197),(-.023,.185),(-.03,.163),(-.042,.121)]:
            row=[]
            for i in range(56):
                a=i*pi/28
                size=r*(1+.052*cos(a*14))
                row.append((size*cos(a),y,size*sin(a)))
            rows.append(row)
        rings(k,rows,[ochre,burnish,gold,ochre],True)
        for i in range(16):
            a=i*pi/8
            path=[]
            for r,y,l in [(.091,-.057,.0),(.126,-.055,.035),(.15,-.05,.15),(.185,-.015,.21)]:
                path.append((r*cos(a+l),y,r*sin(a+l)))
            wire(k,path,.015,burnish if i%2 else gold)
        ellipse(k,0,-.067,.007,.103,.05,.11,gold,16)
        for side in (-1,1):
            ellipse(k,.091*side,-.068,.077,.031,.027,.037,burnish,8)
            ellipse(k,.091*side,-.092,.076,.02,.009,.024,ochre,8)
            ellipse(k,.046*side,-.11,.016,.032,.012,.019,brown,8)
            ellipse(k,.047*side,-.121,.014,.011,.008,.009,edge,7)
            wire(k,[(side*.012,-.118,.027),(side*.032,-.116,.041),(side*.078,-.103,.053)],.014,burnish)
            ellipse(k,.066*side,-.099,-.017,.032,.02,.03,burnish,9)
        ellipse(k,0,-.079,-.078,.06,.027,.051,burnish,10)
        ellipse(k,0,-.11,-.069,.053,.016,.031,brown,10)
        ellipse(k,0,-.128,.001,.027,.017,.045,burnish,9)
        for side in (-1,1):
            ellipse(k,.026*side,-.133,-.043,.036,.024,.027,burnish,10)
            bar(k,(side*.04,-.132,-.057),(side*.032,-.125,-.086),.009,edge,.001,7)
        ellipse(k,0,-.153,-.021,.031,.01,.018,ochre,8)
    for side in (-1,1):
        k='Guard'+str(side)
        # The left saddle is slightly shallower for the weapon across the shoulder.
        x=side*.796
        T=old@M.Translation((x,0,2.728))@M.Rotation(radians(side*13),4,'Y')
        for j in (1,0):
            z=-.341+j*.107;w=.301+.059*j;d=.339+.041*j
            loft(k,0,0,[(z,w,d),(z+.015,w+.009,d+.009),(z+.027,w+.008,d+.008),
                (z+.103,w+.009,d+.01),(z+.21,w-.047,d-.029)],
                [ochre,gold,steel,field],28)
        profile=[(-.138,.397,.431),(-.119,.413,.455),(-.094,.412,.454),(-.083,.399,.445),
            (-.041,.405,.45),(.029,.414,.45),(.117,.414,.438),
            (.204,.408,.414),(.269,.396,.383),(.291,.381,.362),(.336,.211,.214),
            (.355,.117,.133),(.368,.037,.04)]
        rows=[]
        # Bruised steel with shallow hammer blows below the rolled edge.
        scars=[(dents.uniform(0,2*pi),dents.uniform(-.05,.315),dents.uniform(.029,.081)) for _ in range(26)]
        def skin(a,z,r,d):
            hammer=sum(.009*max(0,1-((z-h)**2+.30*(1-cos(a-q)))/radius**2)**2 for q,h,radius in scars)
            rise=max(0,-side*cos(a))**2*.14
            height=z+rise*max(0,min(1,(.22-z)/.36))
            # Break the dome into eight planes with a lifted outer wing.
            wing=max(0,side*cos(a))*min(1,max(0,(z+.12)*2.6))
            height+=wing*r*.29
            if side<0:height-=max(0,z)*.185
            facet=cos(pi/8)/cos(a%(pi/4)-pi/8)
            return V(((r-hammer)*cos(a)*facet*(1+.31*wing),(d-hammer)*sin(a)*facet,height))
        for index,(z,r,d) in enumerate(profile):
            if index>4:
                for t in (.333,.667):
                    vals=mix(profile[index-1],profile[index],t)
                    rows.append([skin(2*pi*j/72,*vals) for j in range(72)])
            row=[]
            for j in range(72):
                row.append(skin(2*pi*j/72,z,r,d))
            rows.append(row)
        rings(k,rows,[ochre,burnish,gold,field]+[steel]*24,True)
        # Bright nicks with a darker trough across the old brass.
        for _ in range(34):
            a=dents.uniform(0,2*pi)
            width=dents.uniform(.003,.021)
            off=dents.uniform(-.026,.026)
            offset=V((cos(a),sin(a),0))*.002
            p=skin(a-width,*profile[1])+offset
            q=skin(a+width,*profile[1])+offset
            tip=skin(a+off,*profile[2])+offset
            face([vertex(k,r) for r in (p,q,tip)],ochre if width>.011 else edge)
        for i in range(18):
            a=2*pi*i/18
            ellipse(k,*skin(a,*profile[4]),.015,.015,.015,gold,6)
        # Gilt arrises on the forged corners and a folded rim at the break.
        for i in range(8):
            a=i*pi*.25
            wire(k,[skin(a,*row) for row in profile[4:]],.012,ochre)
            wire(k,[skin(a,row[0],row[1]+.01,row[2]+.01) for row in profile[5:10]],.006,burnish)
        wire(k,[skin(i*pi/36,*profile[8]) for i in range(73)],.012,gold)
        T=T@M.Translation((.043 if side>0 else .016,-.411,.142 if side>0 else .119))@M.Rotation(radians(-20),4,'X')@M.Rotation(radians(6 if side>0 else 2),4,'Z')
        lion(k)
        T=old
royal_harness()


