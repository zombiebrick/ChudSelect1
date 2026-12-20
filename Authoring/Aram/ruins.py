"""Torn hollow wall profiles, continuous roof sections and exposed joists."""
sheets=[]
walls=[]
def shell(origin,a,w,h,kind,gutted=False):
    right=xy(a,1);out=xy(a+pi/2,1)
    def at(x,y,z):return origin+right*x+out*y+up*z
    def rafter(p,q,r=.094,c=None):
        c=c or pick(['30251e','483629','413125','35261f'])
        axis=(q-p).normalized()
        u=axis.cross(right)
        if u.length<.04:u=axis.cross(up)
        u.normalize(); v=axis.cross(u)
        tube([[t+(u*dx+v*dy)*r for dx,dy in ((-1,-1),(1,-1),(1,1),(-1,1))] for t in (p,q)],c)
    material={'stone':'a18c73','lime':'a49b87','brick':'764031','beam':'988978'}[kind]
    side=pick([-1,1])
    rise=R(1.8,2.66)
    if gutted:h*=R(.59,.84)
    # Continuous U shaped shell. The stepped fault lines are part of its upper boundary.
    profile=[]
    def section(x,y,z):
        d=.34
        u=x*(1-d/(w/2))
        v=y*(1-d/3.5)-d
        profile.append([at(x,y,-.035),at(x,y,z),at(u,v,z-.11),at(u,v,-.035)])
    for s in (side,-side):
        for k in range(16):
            j=k if s==side else 15-k
            t=j/15
            top=h+rise*(1-abs(t*2-1))-R(.08,.64)
            if s!=side:top*=R(.32,.56) if gutted else R(.54,.81)
            if gutted and j<7:top*=.33+.07*j
            if j in (2,4,12) and R(0,1)<.61:top*=R(.47,.74)
            section(s*w*.5,-7*t,top)
            if j in (2,5,8,11):
                vine.append((at(s*(w/2+.043),-7*t,top),a,R(1,3)))
        if s==side:
            for j in range(1,10):
                section(side*w*(.5-j/10),-7,R(2.6,4.67) if gutted else R(4.1,6.32))
    for j in range(1,13):
        top=R(.22,.96)
        if not gutted and j in (4,5):top=R(2.8,3.1)
        section(side*w*(j/12-.5),0,top)
    walls.append((profile,material))
    x=side*(w*.5-.46)
    base=h+rise+R(-.56,1.33)
    brick.append((at(x,-3.66,0),1.02,1.26,base,'683c32',a))
    peak=at(side*2,-3.5,h+rise)
    end=at(-side*1.7,-3.1,.57 if gutted else h+rise-R(1.8,3.9))
    rafter(peak,end,.148)
    for s in [-1,1]:
        roof=[]
        for j in range(13):
            start=peak.lerp(end,j/12)
            tip=start+xy(a+pi/2,s*3.97,-rise-R(.12,1.3))
            t=R(.21,.82) if gutted or j>5 else .98
            if gutted:t=min(t,max(.02,(start.z-.09)/(rise+1.3)))
            if j%2==0:rafter(start,start.lerp(tip,t),.084)
            if j<=(4 if gutted else 9):
                q=start.lerp(tip,t*R(.45,1))
                roof.append([start,q,q+up*.13,start+up*.13])
            if j%4==0:vine.append((start.lerp(tip,t),a,R(1.2,3.85)))
        sheets.append((roof,'81432f' if kind!='brick' else '443f39'))
    for i in range(4):
        rafter(at(side*1.97,-.4-i*1.47,1.45 if gutted else 3.05),at(R(-1.64,.58)*side,-.4-i*1.47,R(.36,1.06 if gutted else 2.93)),.11)
    if not gutted:
        x=side*.99
        for k in [-1,1]:
            rafter(at(x+.68*k,-.05,.31),at(x+.68*k,-.05,2.67),.12)
        for z in (.8,2.63):rafter(at(x-.99,-.05,z),at(x+.99,-.05,z),.115)
        for j in range(2):
            rafter(at(x-.75,.19+j*.08,R(1,2.45)),at(x+.72,.19+j*.08,R(1.1,2.51)),.088)
        vine.append((at(x+.41,.27,2.7),a,2.32))
    rafter(at(side*1.94,-.16,R(2.41,4.2)),at(-side*1.36,.48,.32),.156)
    extent=max(.77,min(2.8,abs(origin.x)-width(origin.y)-.42))
    # Single collapsed rubble apron and the broken ridge beam.
    rows=[]
    for j in range(13):
        x=(j-6)*.33
        rows.append([at(x,y,z) for y,z in [(-1,-.1),(-1,R(.35,1.19)),(.22,R(.54,1.43)),(.56*extent,R(.12,.54)),(R(.66,1)*extent,-.04)]])
    walls.append((rows,'695445' if gutted else '785447'))
    # Collapsed lathwork and one hinged roof fragment continue out onto the pavement.
    if gutted:
        panel=[]
        for j in range(9):
            tx=(j-4)*.287
            bottom=at(tx+side*.21,extent*R(.69,.97),.31+R(-.15,.15))
            top=at(tx+side*.66,-.48,2.06+.26*tx)
            panel.append([bottom,top,top+up*.15,bottom+up*.15])
        sheets.append((panel,'834531'))
        rafter(at(-side*.87,extent,.16),at(side*1.56,-.31,2.6),.115)
    else:
        # A ragged overhanging remnant cuts into the regular outline of the front.
        ledge=[]
        for j in range(11):
            tx=side*(2.14-j*.212)
            h=R(3.14,4.44)-.47*j/10
            ledge.append([at(tx,y,z) for y,z in ((-.42,2.56),(-.05,2.64),(-.03,h),(-.43,h-.063))])
        walls.append((ledge,material))
    rafter(at(side*1.47,-.14,1.48),at(-side*1.31,extent,.097),.13)
    for j in range(6):
        shrub(at(R(-1.94,1.94),R(.33,extent),.03),R(.28,.84))

