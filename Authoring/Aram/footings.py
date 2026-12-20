"""Blend both counters into the terrain and architecture beyond the end line."""
saved=rng.getstate()
rng.seed(61)
ivyRows=[]
# A collapsed south aisle projects from the abbey around the surviving shop window.
for s in (-1,1):
    x=5+s*2.84
    rows=[]
    for k in range(22):
        y=101.22+k*.47
        h=5.84+.21*k+R(-.43,.47)
        if s>0 and 3<k<11:h*=.64+.28*cos((k-3)*pi/4)
        rows.append([pt(x+dx,y,z) for dx,z in [(-.51,.05),(.51,.05),(.51,h-.2),(-.51,h)]])
    tube(rows,'635e58')
    rows=[]
    for k in range(15):
        t=pi*.5*k/14
        p=pt(5+s*2.84*cos(t),101.22,4.78+3.86*sin(t))
        d=pt(s*cos(t),0,sin(t))
        rows.append([p+d*u+pt(0,v,0) for u,v in ((-.39,-.58),(.33,-.58),(.53,-.29),(.51,.8),(-.44,.83))])
        if k%3==0:ivyRows.append((p+pt(0,-.71,0),R(.81,2.22)))
    tube(rows,'988067')
    archway(pt(x,106.27,.04),pt(0,1,0),3.84,4,.42,'77675a')
    # The original moulding terminates above the vendor's lights.
    p=pt(x,101.22,.09)
    for k in [1,4.62,5.83]:block(p+up*k,1.53,1.46,.19,'82725d')
    for i in range(4):
        ivyRows.append((p+pt(R(-.51,.51),-.79,5.88),R(1,4.24)))
# Arch rises into a broken parapet behind the canopy.
rows=[]
for k in range(19):
    x=2.16+k*5.68/18
    h=8.65+.89*cos(k*.83)+R(-.67,.31)
    rows.append([pt(x,y,z) for y,z in [(101.63,4.76),(102.39,4.76),(102.39,h-.18),(101.63,h)]])
tube(rows,'544e45')
stem(pt(5,101.57,7.42),pt(5,101.27,7.42),0.64,0.64,'252225',24)
hoop(pt(5,101.21,7.42),pt(1,0),up,.64,.083,'bc9464',32)
hoop(pt(5,101.16,7.42),pt(1,0),up,.44,.069,'966636',32,6)
for j in range(2):
    q=pt(5,101.15,7.42)
    d=pt(.422,0,.422*(-1 if j==0 else 1))
    stem(q-d,q+d,.048,.054,'ac7d46')
# Interrupted east arcade meets the last broken gable.
for j in range(2):
    x=10.22+4.63*j
    archway(pt(x,104.27,.06),pt(1,0),2.38,3.51,.42,'6d6357')
    for k in range(6):ivyRows.append((pt(x+R(-1.54,1.54),103.88,5.89),R(.79,2.51)))
finish('Arcade')
for p,h in ivyRows:
    for i in range(int(h*3.6)):
        spray(p-up*i*.29,pt(0,-.17,-.92),pt(.59,0,.04),pick(greens))
finish('CanopySacristy')
# Bank cut away at the shop door. Continues under the feet of the trees and wraps the stipe.
rows=[]
for j in range(54):
    a=-1.12+5.38*j/53
    p=pt(-5,-104.63)
    row=[]
    for r,z in [(1.54,-.15),(2.57,1.89),(3.9,1.32),(5.16,.76),(6.27,.29),(7.1,-.1)]:
        q=p+xy(a,r+R(-.23,.23),z+R(-.07,.09))
        q.y=min(-100.19,q.y)
        if q.y>-102.7:q.z*=min(1,max(0,(abs(q.x+5)-1.84)/1.13))
        row.append(q)
    rows.append(row)
tube(rows,'45572a')
for s in [-1,1]:
    for j in range(7):
        p=pt(-5+3.21*s,-103.37,1.42)
        q=p+pt(R(.53,2.6)*s,R(.72,3.34),-.46)
        end=q+pt(R(.54,2.46)*s,R(-.71,1.09),-1.1)
        q.y=min(q.y,-101.04)
        end.y=min(end.y,-100.44)
        rows=[]
        for k in range(9):
            t=k/8
            c=p.lerp(q,t).lerp(q.lerp(end,t),t)
            axis=(q-p).lerp(end-q,t).normalized()
            u=up.cross(axis).normalized();v=u.cross(axis)
            rows.append([c+(.45-.35*t)*(u*cos(tau*n/6)+v*sin(tau*n/6)) for n in range(6)])
        tube(rows,'594730')
finish('FungalBank')
# Fairy ring at the base of the larger fungi. Connected stem, gills and convex cap.
tufts=[]
for s in (-1,1):
    for j in range(9):
        p=pt(-5+s*R(2.33,7.34),R(-102.1,-100.99),0)
        tufts.append(p)
        for k in range(rng.randint(3,6)):
            q=p+xy(R(0,tau),R(.06,.48))
            h=R(.27,.78)
            start=len(V)
            for z,w in [(0,.16),(.51,.09),(.58,.46),(.72,.41),(.94,.22),(1,.04)]:
                V.extend([q+xy(l*tau/9,w*h,h*z)+pt(z*z*h*.19*s,0,0) for l in range(9)])
            polygon(range(start+8,start-1,-1),'7f542b')
            for l in range(5):
                for n in range(9):
                    i=start+l*9+n;b=start+l*9+(n+1)%9
                    polygon((i,b,b+9,i+9),['b69b64','e1b974','a23c1f','af421e','da6637'][l])
            polygon(range(start+45,start+54),'cf713d')
finish('Chanterelles')
for p in tufts:
    for k in range(15):
        t=k*2.4
        spray(p+xy(t,.31),xy(t,R(.41,1),R(.29,1.23)),xy(t+pi/2,.58),pick(greens))
for s in [-1,1]:
    for j in range(54):
        p=pt(-5+s*R(2.41,6.9),R(-109.33,-102.71),R(.34,1.24))
        for k in range(5):
            t=k*2.4
            spray(p,xy(t,.92,R(.89,2.61)),xy(t+pi/2,1.03),pick(greens))
    for j in range(21):
        p=pt(5+s*R(2.43,3.87),R(100.13,102.24))
        for k in range(3):
            t=k*2.4
            spray(p,xy(t,.42,R(.26,1.11)),xy(t+pi/2,.641),pick(greens))
finish('CanopyFootings')
rng.setstate(saved)

# Counter skirts: creeping ivy over the exposed apron and drifts against the foot.
saved=rng.getstate()
rng.seed(814)
for s in (-1,1):
    def local(x,y,z):return pt((5+x)*s,(100+y)*s,z)
    for sign in (-1,1):
        for j in range(9):
            x=sign*(2.29-.122*j)
            top=1.19-.021*sin(j)
            length=(1.01-.079*j)*R(.47,1.11)
            for k in range(int(length*5)+1):
                p=local(x+R(-.033,.033),.107-.014*k,top-.184*k)
                spray(p,pt(sign*s*.061,-s*.085,-.394),pt(R(.172,.252),0,.03),pick(greens))
        for j in range(29):
            p=local(sign*R(1.82,3.67),R(.05,.67),.032)
            a=j*2.4
            h=R(.33,.94)
            spray(p,xy(a,.32,h),xy(a+pi/2,h*.66),pick(greens))
        for j in range(9):
            p=local(sign*R(2.23,2.76),R(.65,1.39),R(3.97,4.58))
            for k in range(rng.randint(2,7)):
                spray(p-up*.236*k,pt(.12,-s*.23,-.694),pt(.32,0,-.03),pick(ivy))
    for j in range(68):
        x=R(-2.31,2.31)
        h=R(.089,.33)*(.76+.27*abs(x))
        p=local(x,R(.012,.17),.016)
        spray(p,pt(R(-.15,.15),-.126*s,h),pt(.184,0,0),pick(greens))
finish('CanopyCounter')
rng.setstate(saved)

