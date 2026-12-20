gables=[]
exec((here/'ruins.py').read_text(encoding='utf8'))
exec((here/'garden.py').read_text(encoding='utf8'))
def terrace(origin,a,w,h,kind):
    right=xy(a,1);out=xy(a+pi/2,1)
    def at(x,y,z):return origin+right*x+out*y+up*z
    def b(x,y,z,u,v,h,c):block(at(x,y,z),u,v,h,c,a)
    def beam(x0,x1,y,z0,z1,height,c):
        tube([[at(x,v,z+d) for x,z,d in ((x0,z0,0),(x1,z1,0),(x1,z1,height),(x0,z0,height))]
              for v in (y+.038,y-.038)],c)
    brickwork=pick(['6b3b30','592f23','734235','593429','81432f','683f31'])
    oak='38281f'
    wash=pick(['e3d8bb','c9c7b8','dbd1c3','d9d4bd'])
    casement=oak if kind=='beam' else pick(['c5bba9','bdb5a1','d3cdbf','4e433a'])
    if kind=='stone':brickwork=pick(['c8ac87','b69a74','a99070','beaa88'])
    if kind in ('beam','lime'):
        b(0,-3.5,-.3,w-.005,7,h+.3,wash)
    else:brick.append((at(0,-3.5,-.3),w-.005,7,h+.3,brickwork,a))
    if kind=='beam':
        for x in [-w/2+.115,-1.64,0,1.64,w/2-.115]:
            b(x,.053,.32,.133,.127,h-.35,oak)
        for z in [.35,2.79,3.03,h-.34]:
            b(0,.065,z,w,.149,.154,oak)
        for s in [-1,1]:
            beam(0,s*1.7,.076,4.89,h-.29,.126,oak)
    b(0,-3.4,-.15,w,7,.53,'322f2e')
    # Slates missing in patches. A low ridge runs parallel with the street.
    rise=R(1.91,3.38)
    clay=kind in ('stone','lime') or R(0,1)<.26
    gables.append((origin,a,w,h,rise))
    roof=[]
    for j in range(14):
        x=w*(j/13-.5)
        y=R(-.62,.39) if j<4 else R(.28,.42)
        roof.append([at(x,v,z) for v,z in [(y,h-.28),(-3.5,h+rise),(-7.35,h-.28),(-7.35,h-.43),(-3.5,h+rise-.17),(y,h-.44)]])
    sheets.append((roof,'a95734' if clay else '424142'))
    for x in [-w/2,w/2]:
        start=len(V)
        V.extend([at(x,y,z) for y,z in [(-7,h),(.0,h),(-3.5,h+rise)]])
        polygon(range(start,start+3),brickwork)
    # Party wall chimneystack with soot crown and uneven terracotta pots.
    x=w/2-.32
    base=h+rise+R(.73,1.86)
    brick.append((at(x,-3.5,h),.69,1.66,base-h,brickwork,a))
    b(x,-3.5,base-.14,.86,1.92,.24,'372c28')
    for j in range(pick([1,2,3])):
        p=at(x,-4+j*.49,base+.1)
        q=p+up*R(.28,.72)
        stem(p,q,.186,.141,'5b392c',8)
        stem(q,q+up*.13,.165,.163,'332921',8)
    # Sagging rain gutters, iron downpipes.
    mid=at(.14,.44,h-R(.28,.64))
    for s in (-1,1):
        stem(at(w*s/2,.41,h-.2),mid,.105,.092,'202122')
    pipe=at(x,.12,h-.61)
    stem(pipe,pipe-up*(h-.85),.079,.078,'302a29')
    stem(pipe,at(x,.41,h-.22),.081,.076,'2a2220')
    for y in [.6,2.7,4.2]:b(x,.122,y,.21,.23,.092,'3e3730')
    # Small, patched door with an iron letter slot.
    s=pick([-1,1])
    x=-s*.98
    b(x,.044,.19,1.17,.21,2.17,'1e1917')
    paint=pick(['293532','302929','3d3229','482925','20252c'])
    b(x,.157,.19,.96,.028,2.05,paint)
    b(x,.178,1.18,.35,.05,.093,'725e42')
    b(x,.114,2.36,1.46,.31,.21,'50443c')
    b(x,.43,.0,1.37,.95,.21,'575453')
    for r in (-1,1):b(x+r*.59,.109,.21,.098,.155,2.2,casement)
    b(x,.138,2.51,1.52,.43,.098,casement)
    b(x-.33,.193,1.02,.078,.11,.097,'a07d45')
    if R(0,1)<.18:
        p=at(s*1.66,.74,1.93)
        stem(p+up*1.04,p-out*.75+up*1.04,.036,.036,metal)
        stem(p+up*1.04,p-out*.75+up*.63,.03,.03,metal)
        for l in range(3):
            stem(p+up*1.04,p+xy(l*tau/3,.27,.24),.013,.012,metal)
        stem(p,p+up*.29,.17,.32,'793f28',9)
        stem(p+up*.21,p+up*.28,.34,.34,'482f20',9)
        shrub(p+up*.21,.47,True)
        for j in range(4):vine.append((p+xy(j*pi/2,.24,.28),a,R(.24,.61)))
    for j in range(2):
        for k in ([-1,1] if j and R(0,1)<.63 else [s]):
            x=k*.92
            z=.86+j*2.72
            b(x,.067,z,1.17,.18,1.64,'1b1b1c')
            b(x,.134,z-.12,1.31,.41,.14,'685c4e')
            b(x,.11,z+1.59,1.42,.24,.18,'4b3630')
            tone=pick(['ffb65f','df893d','342d2b','242324','171719','262426'])
            tone=pick(['202020','221d1a','171719','312923'])
            if R(0,1)<(.29 if kind=='beam' else .078):tone=pick(['ffb549','f7892f'])
            glass.append((at(x,.17,z+.081),.963,.04,1.4,tone,a))
            if tone[0] not in 'fd' and R(0,1)<.76:
                for l in range(rng.randint(2,4)):
                    y=z+R(.15,1.26)
                    beam(x-.69,x+.69,.272+l*.084,y,y+R(-.31,.29),R(.12,.23),pick(['5b4736','6e533f','44382b']))
    for _ in range(rng.randint(6,13)):
        x=R(-.48,.48)*w
        vine.append((at(x,.47,h-.24),a,R(.54,4.22)))
    for v in range(6):
        p=at(-s*1.84+R(-.17,.17),.27,h-.16)
        vine.append((p,a,R(2.91,5.37)))
    for j in range(3):
        shrub(at(s*R(.56,1.79),R(.43,1.03),.03),R(.43,1.11),j==1)
for side in [-1,1]:
    shift=0 if side==1 else -5
    for z in [51,82]:
        y=z+shift
        alley(side,y)
        block(pt(side*26.45,y),8.2,6.1,1.8,'5b4f3c')
        terrace(pt(side*22.43,y,1.763),side*pi/2,5,6.11,'lime' if z==51 else 'beam')
        for s in [-1,1]:
            block(pt(side*20.03,y+s*6.25),4.52,7,1.15,'403b37')
            builder=shell if s==side else terrace
            builder(pt(side*20.03,y+s*2.77,1.15),pi/2+s*pi/2,4.52,R(6.2,7.32),pick(['stone','brick']))
        finish('Wynd%d_%d'%(side,z))
    houses=[(10,23.3,'stone'),(17,22,'lime'),(21.45,21.8,'brick'),
            (29,17.9,'beam'),(34.3,15.8,'stone'),(41.27,14.5,'brick'),(45.78,14.48,'lime'),
            (56.26,14.77,'beam'),(60.72,14.96,'stone'),(65.26,15.28,'brick'),
            (72.12,16.38,'stone'),(76.68,15.93,'lime'),(87.21,15.5,'stone'),(91.67,15.6,'beam'),
            (99,14.6,'brick')]
    for j,(z,offset,kind) in enumerate(houses):
        z+=shift
        offset=max(offset,width(z-2.1)+2.5)
        a=side*pi/2+R(-.058,.058)
        if j in (0,3,14):a+=R(-.42,.48)
        if side==-1:kind={'stone':'brick','lime':'stone','beam':'lime','brick':'beam'}[kind]
        lost=([0,2,4,5,6,8,9,10,11,12,14] if side==1 else [0,1,3,4,5,6,8,9,10,11,13,14])
        if j in lost:
            shell(pt(side*offset,z),a,4.41,R(5.78,6.45),kind,j in (0,1,4,6,8,9,11,14))
        else:
            terrace(pt(side*offset,z),a,4.41,R(5.95,6.63),kind)
        if j%2==1 and j not in lost:
            garden(pt(side*(width(z)+1.32),z-side*1.11),a)
        if j in (3,7,10):
            finish('Cottages%d_%d'%(side,j))
    finish('Terrace'+str(side))
    for i in range(13):
        z=R(9,116);h=R(7,14);x=R(33,51)*side
        block(pt(x,z),8,8,h,'373338')
        for j in range(2):
            p=pt(x+R(-3,3),z+R(-3,3),h)
            stem(p,p+up*R(3,9),.95,.65,'342a2a',8)
    finish('Chimneys'+str(side))
for rows,c in sheets:tube(rows,c)
finish('Slate')
for p,H in hedges:
    for j in range(14):
        a=j*2.4
        spray(p+xy(a,H*.19),xy(a,R(.23,.79)*H,R(.49,1.35)*H),xy(a+pi/2,H*R(.44,.84)),pick(greens))
finish('CanopyGarden')





