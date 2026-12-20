"""Broken forest edge. The river and playing surface stay clear of woody geometry."""
seed=rng.getstate()
for s in (-1,1):
    # Curved bank, one sheet, feathered into the road.
    grid=[]
    for j in range(146):
        z=-108+j*.73
        river=min(1,max(0,(abs(z+79)-4.35)/2.3))
        row=[]
        for k in range(14):
            u=k/13
            x=width(z)+u*11+1.2*sin(z*.56)*u
            y=(.92+.36*sin(z*.51+u*4.1)+.25*sin(u*12+z*.34)+.13*sin(4*u-z*1.1))*sin(u*pi)**1.68
            row.append(pt(s*x,z,(y+R(-.095,.17)*sin(pi*u))*river-.055))
        grid.append(row)
    first=len(V)
    for line in grid:V.extend(line)
    for j in range(len(grid)-1):
        for k in range(13):
            i=first+j*14+k
            polygon([i,i+1,i+15,i+14],pick(['374623','394827','40472b','43512b']))
    finish('Banks'+str(s))
    # Curled woodland ferns in broken drifts and the occasional foxglove.
    for j in range(65):
        z=R(-103,-2)
        if abs(z+79)<4.7:continue
        x=width(z)+R(.18,2)
        p=pt(s*x,z,-.04)
        m=R(.54,1.19)
        for frond in range(7):
            a=frond*2.4+j
            q=m*R(.63,1.27)
            reach=xy(a,q*.82)
            horizontal=xy(a+pi/2,.155*q)
            start=len(V)
            col=pick(['6a8b2c','769d37','598234','426f27','588d3d'])
            for k in range(7):
                t=k/6
                b=p+reach*t+up*(q*(2.61*t-1.88*t*t))
                d=horizontal*(.034+sin(pi*t)**.68)
                V.extend([b-d,b+d])
                if k:
                    i=start+2*k
                    polygon([i-2,i-1,i+1,i],col)
        if j%3==1:
            # Bell-shaped bloom tapering to a curved spike.
            rows=[]
            for k in range(24):
                t=k/23
                q=p+xy(j,.31*m*t*t,m*t*1.74)
                w=.014 if t<.5 else (.095 if k%2==0 else .064)*(1.3-t)
                rows.append([q+xy(a*tau/6,w) for a in range(6)])
            first=len(V)
            for line in rows:V.extend(line)
            tint=pick(['bd739a','a65779','ba89c4','bf9cd5'])
            for k in range(23):
                for l in range(6):
                    a=first+k*6+l;b=first+k*6+(l+1)%6
                    polygon([a,b,b+6,a+6],tint if k>=11 else '556330')
    finish('Ferns'+str(s))
    for j in range(86):
        z=R(-106,1)
        if abs(z+79)<5:continue
        p=pt(s*(width(z)+R(.44,2.2)),z,.01)
        for k in range(7):
            a=k*2.4
            spray(p,xy(a,R(.28,.83),R(.46,1.35)),xy(a+pi/2,R(.32,.66)),pick(['437a35','507832','6b8035']))
    # Bright understory behind the edge and cool leaves on the floor.
    for j in range(238):
        z=R(-107,0)
        if abs(z+79)<6:continue
        p=pt(s*(width(z)+R(3.97,19)),z,.06)
        for k in range(5):
            a=k*2.4
            spray(p,xy(a,R(.75,2.87),R(1.72,4.75)),xy(a+pi/2,R(.92,1.87)),pick(['577825','264d22','4d842c']))
    finish('CanopyBracken'+str(s))
rng.setstate(seed)

