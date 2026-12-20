"""A discarded wagon side in the city and coppiced hazel staves on the green."""
def old_counter(s,P,wild):
    state=rng.getstate()
    rng.seed(22 if wild else 167)
    first=len(V)
    bark='4e3726' if wild else '392926'
    sawn=pick(['865234','926344','8c5940'])
    dry=['573929','714c33','503522','5a432c','705239'] if wild else ['40302b','573933','50372d','49302b','604338']
    lichen=['54612e','606037','464925']
    def bow(x):
        return .174+.061*cos(x*3+.11)+.079*sin(x*1.37)+.053*x*x
    # A continuous fluted face, bevels cut into the grain instead of floating slats.
    stations=[]
    n=16 if wild else 13
    bounds=[-2.16]+[-2.16+j*4.31/n+R(-.069,.069) for j in range(1,n)]+[2.16]
    for l in range(n):
        a,b=bounds[l:l+2]
        depth=R(.019,.072)
        tilt=R(-.043,.043)
        shade=pick(dry)
        for t,k in [(0,.084),(.067,.015),(.21,0),(.78,-.002),(.94,.026)]:
            x=a+t*(b-a)
            y=bow(x)+depth+k
            stations.append((x,y,tilt,bark if t<.1 else shade))
    stations.append((2.16,bow(2.16)+.063,0,bark))
    prev=None
    for x,y,tilt,c in stations:
        o=len(V)
        rows=[(x,y,0),(x+tilt,y-.037,.27),(x+.64*tilt,y-.052,.81),(x,y,1.129),(x,.684,1.129),(x,.684,0)]
        V.extend([P(u,v,z) for u,v,z in rows])
        if prev is None:polygon(range(o,o+6),bark)
        else:
            for j in range(6):
                k=(j+1)%6
                polygon((prev+j,prev+k,o+k,o+j),c if j in (1,2) else bark)
        prev=o
    polygon(reversed(range(prev,prev+6)),bark)
    # Live edge plank. Keep the working surface level under the bottles, split the ends.
    prev=None
    for i in range(49):
        x=-2.44+i*.102
        y=.083+.027*sin(6*x)+.034*cos(2.14*x)+.006*x*x
        if wild:y+=.037*cos(2.9*x)
        end=max(0,abs(x)-2.12)
        top=1.23-end*.084
        low=top-R(.173,.237)
        start=len(V)
        for j,(dy,z) in enumerate([(y+.025,low),(y,low+.057),(y-.018,top-.062),(y+.066,top),(.724,top),(.759,low)]):
            V.append(P(x+end*R(-.28,.21),dy,z))
        if prev is None:polygon(range(start,start+6),bark)
        else:
            for j in range(6):
                k=(j+1)%6
                polygon((prev+j,prev+k,start+k,start+j),[bark,pick(dry),sawn,'97673f',bark,bark][j])
        prev=start
    polygon(reversed(range(prev,prev+6)),bark)
    # Bent, split timber rails. The nature rail curls into a great root.
    for i in (0,1):
        rows=[]
        for j in range(25):
            x=-2.31+j*.1925
            y=bow(x)-.043
            z=.25+.21*i+.073*sin(1.73*x+i)+(.058*x*x if wild else .1*x)
            if i==1:z+=.16+.133*x if wild else .29-.135*x
            if not wild:
                z=.21+.048*cos(1.43*x) if i==0 else .54+.22*x+.037*sin(2*x)
            z=max(.112,min(.983,z))
            rows.append([P(x,y+sin(k*tau/7)*.074,z+cos(k*tau/7)*R(.072,.105)) for k in range(7)])
        tube(rows,'513224' if i else '69472b')
    for sign in (-1,1):
        p=P(sign*2.16,.24,0)
        rows=[]
        for j in range(8):
            t=j/7
            x=sign*(2.31-.146*t+.062*sin(t*6.2))
            y=.24+.073*sin(t*5.6)
            rows.append([P(x+R(.117,.194)*sin(k*tau/8),y+.139*cos(k*tau/8),t*1.149) for k in range(8)])
        tube(rows,pick(dry))
        # Rounded and weathered stone tied to the edge of the counter.
        for k in range(3 if wild else 5):
            x=sign*(2.63+.278*k)
            y=R(.48,1.33)
            stone(P(x,y,-.17),R(.63,1.12),R(.69,1.01),R(.51,1.13),R(-.26,.26),pick(lichen if wild else stoneware))
    if not wild:
        # A tattered dyed wool runner hangs off one end of the counter.
        prev=None
        for j in range(25):
            x=.56+j*.052
            y=.052+.036*sin(j*.855)
            end=.52+.16*sin(j*.194)+.034*sin(j*3.7)
            if j in (4,16,17):end-=.132
            firstFold=len(V)
            V.extend([P(x,v,z) for v,z in [(.56,1.237),(.16,1.24),(y,1.23),(y-.04,1.15),
                    (y-.041,end+.11),(y-.042,end+.067),(y-.048,end)]])
            if prev is not None:
                for k in range(6):
                    polygon((prev+k,prev+k+1,firstFold+k+1,firstFold+k),
                        '875636' if k==4 or j in (2,23) else '602733' if k<5 else '42212d')
            prev=firstFold
    # Solid worktop stays clear of the lane, skirt and vertical boards meet the floor.
    for v in V[first:]:
        v.y=s*max(100.014,s*v.y)
    rng.setstate(state)

