# Closed ring lofts share vertices along the full length of each moulding.
def loft(rows,colors,sides=(),cap=True):
    start=len(V)
    n=len(rows[0])
    for row in rows: V.extend(row)
    def polygon(indices,color,smooth=False):
        F.append(tuple(indices))
        C.extend([rgba(color)]*len(F[-1]))
        if smooth: soft.add(len(F)-1)
    for k in range(len(rows)-1):
        for j in range(n):
            a=start+k*n+j; b=start+k*n+(j+1)%n
            polygon([a,a+n,b+n,b],colors[j],j in sides)
    if cap:
        polygon(range(start,start+n),colors[0])
        polygon(reversed(range(len(V)-n,len(V))),colors[0])

def turned(x,y,profile,n=12):
    # Rings wound clockwise to face out on ascending sections.
    rows=[[(x+r*cos(tau*j/n),y-r*sin(tau*j/n),z) for j in range(n)] for z,r,c in profile]
    start=len(V)
    loft(rows,[blue]*n,range(n))
    for k,(_,_,c) in enumerate(profile[:-1]):
        offset=len(C)-2*n-4*n*(len(rows)-1-k)
        C[offset:offset+4*n]=[rgba(c)]*(4*n)

step=.154
for idx,center in enumerate([.03,1.31,2.65,3.94,5.13]):
    for j in range(-3,4):
        a=center+j*step
        rows=[]; trim=[]
        for k in range(15):
            theta=pi*k/14
            angle=a-step*.5*cos(theta)
            z=1.68+3.03*sin(theta)
            rows.append([polar(angle,r,h) for r,h in [
                (40.05,z+.08),(40.15,z),(42.85,z),(42.95,z+.08),
                (42.95,5.44),(40.05,5.44)]])
            outer=a-(step*.5+.007)*cos(theta)
            top=1.68+3.36*sin(theta)
            trim.append([polar(angle,39.85,z+.04),polar(angle,40.12,z+.04),
                         polar(outer,40.12,top+.08),polar(outer,39.85,top+.08)])
        loft(rows,[cream,'423d39',cream,cream,cream,'77746a'],(0,1,2,3,5))
        loft(trim,[gold,cream,cream,chalk],(0,1,2,3))
    for j in range(8):
        x,y,_=polar(center+(j-3.5)*step,41.5,0)
        turned(x,y,[(-2.35,1.65,deep),(-1.2,1.57,jade),(-.99,1.37,blue),
            (.94,1.07,blue),(1.32,1.25,gold),(1.45,1.56,cream),(1.72,1.63,cream),(2,1.41,cream)])
    rows=[]
    for k in range(43):
        a=center+step*(k/6-3.5)
        rows.append([polar(a,r,z) for r,z in [(39.84,5.4),(43.15,5.4),(43.15,6.1),
            (39.84,6.1),(39.76,5.96),(39.92,5.83),(39.92,5.61),(39.76,5.53)]])
    loft(rows,[cream,cream,cream,chalk,gold,red,gold,cream])
    for j in [-1,1]:
        x,y,_=polar(center+j*3.5*step,41.5,0)
        h=rand(8,14)
        turned(x,y,[(-3,2.86,blue),(-.5,2.56,cream),(5.9,1.93,red),(6.2,2.21,gold),
            (6.35,2.26,blue),(6.66,2.25,cream),(7.3,1.83,deep),(7.5,1.94,blue),
            (h,1.72,deep),(h+.18,1.88,gold),(h+.31,1.84,deep)],20)
        for k in range(9):
            t=k*tau/9
            post(x+1.46*cos(t),y+1.46*sin(t),h+.22,.37,rand(.3,2.4),blue,7,.26)
    finish('Arcade%02d'%idx)
