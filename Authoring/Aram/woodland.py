"""Forest trees. Sweep every limb from an open quad on its trunk."""
def tree(root,h,s):
    color=pick(['52402e','453528','433629','61503a'])
    n=10
    angle=R(0,tau)
    p1=root+xy(angle,h*.059,h*.36)
    p2=p1+xy(angle+1.86,h*.083,h*.34)
    p3=p2+xy(angle+1.11,h*.06,h*.29)
    def ring(points):
        k=len(V);V.extend(points)
        return list(range(k,len(V)))
    def connect(row,new):
        for j in range(4):
            k=(j+1)%4
            polygon([row[j],row[k],new[k],new[j]],color)
        return new
    def limb(face,path):
        row=face
        for p,r in path:
            centre=sum((V[i] for i in row),Vector())*.25
            axis=(p-centre).normalized()
            u=axis.cross(V[row[0]]-centre).normalized()
            v=u.cross(axis)
            row=connect(row,ring([p+(v*cos(k*pi/2)+u*sin(k*pi/2))*r for k in range(4)]))
        polygon(row,color)
    prior=None
    for level,(centre,r) in enumerate([(root,.097),(root+up*h*.13,.063),(p1,.043),(p1.lerp(p2,.68),.039),(p2,.032),(p3,.014)]):
        row=ring([centre+xy(k*tau/n,r*h*R(.87,1.14)) for k in range(n)])
        if not prior:polygon(row[::-1],color)
        else:
            for k in range(n):
                a=k*tau/n
                j=(k+1)%n
                face=[prior[k],prior[j],row[j],row[k]]
                if level==1 and k%2==0:
                    q=root+xy(a,h*R(.16,.23),.77)
                    t=q+xy(a+.6,h*.113,-.56)
                    for v in (q,t):
                        if v.y>-101:v.x=s*max(abs(v.x),width(v.y)+.96,17.5 if abs(v.y+79)<5 else 0)
                    limb(face,[(q+up*.35,.47),(t,.14)])
                elif level>=3 and (k+level)%3==0:
                    q=centre+xy(a,h*R(.081,.126),.25)
                    t=q+xy(a+.4,h*R(.076,.152),h*R(.069,.17))
                    tip=t+xy(a-.16,h*.08,h*.043)
                    limb(face,[(q,h*.021),(t,h*.012),(tip,.053)])
                    crowns.extend([t,tip])
                    if R(0,1)<.22:vine.append((t,a,R(2,h*.39)))
                else:polygon(face,color)
        prior=row
    polygon(row,color)
def grove():
    for side in (-1,1):
        for j in range(124):
            z=R(-117,1)
            x=width(z)+R(1.68,15)
            if x<20 and abs(z+79)<5:continue
            h=R(.7,4.7)
            x=max(x,width(z)+3.36)
            stone(pt(x*side,z,-h*.48),R(2.16,4.21),R(2.25,5.46),h,R(0,tau),pick(['424532','52603c','505243','555442']))
        # Wooded folds beyond the treeline.
        for j in range(14):
            stone(pt(side*R(61,95),R(-144,1),-7),R(18,46),R(22,56),R(10,25),0,'35482d')
        finish('Glen'+str(side))
    for section in range(6):
        crowns.clear()
        for side in [-1,1]:
            for j in range(9):
                z=-110+section*18+R(0,18)
                x=width(z)+R(4.6,33)
                if j==0:x=width(z)+5.5
                if abs(z+79)<8:x=max(22,x)
                if section==0 and j<3:x=R(2,17);z=R(-119,-112)
                tree(pt(side*x,z,-.51),R(21,32) if j%4==0 else R(8,19),side)
        finish('Yew'+str(section))
        for p in crowns:
            tones=pick([greens,['56782f','799b4c','46752a'],['293f28','23552c','426332']])
            for k in range(7):
                a=k*tau/7
                spray(p-up*.87,xy(a,R(1.6,3.54),R(1.74,3.4)),xy(a+pi/2,R(1.66,2.31)),pick(tones))
        for j in range(290):
            z=-110+section*18+R(0,18);x=width(z)+R(-.47,19)
            if x<18 and abs(z+79)<4:continue
            p=pt(pick([-1,1])*x,z,-.034)
            h=R(.54,3.73) if x>width(z)+1 else R(.32,.85)
            for k in range(4):
                a=k*tau/4+R(-.4,.4)
                spray(p,xy(a,h*.69,h),xy(a+pi/2,h*.73),pick(greens))
        finish('CanopyWild'+str(section))
crowns=[]
grove()

