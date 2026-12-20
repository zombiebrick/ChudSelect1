"""Mist landmarks. Silhouette budget goes to pinnacles, rooflines and flying buttresses."""
def basilica(angle,d,scale,yaw,name):
    home=xy(angle,d)
    right=xy(angle-pi/2+yaw,scale)
    along=xy(angle+yaw,scale)
    def at(x,y,z):return home+right*x+along*y+up*z*scale
    def shaft(x,y,b,z,r,R,n=8):
        stem(at(x,y,b),at(x,y,z),r*scale,R*scale,'414055',n)
    def spire(x,y,b,h,r):
        shaft(x,y,-4,b,r,r*.91)
        shaft(x,y,b-1,b+.2,r*1.14,r*1.05)
        shaft(x,y,b,b+h*.19,r*.95,r*.91)
        shaft(x,y,b+h*.19,b+h*.245,r*1.14,r)
        shaft(x,y,b+h*.245,b+h*.34,r*.99,r*.63)
        shaft(x,y,b+h*.34,b+h*.91,r*.63,.18)
        shaft(x,y,b+h*.91,b+h,.12,.045,5)
        for j in range(4):
            a=j*pi/2+.785
            X=x+r*.94*cos(a);Y=y+r*.94*sin(a)
            shaft(X,Y,b-6,b+h*.29,.45,.29,5)
            shaft(X,Y,b+h*.29,b+h*.43,.36,.024,5)
    def nave(x,y,w,l,base,h,side=False):
        section=[(-w,-4),(w,-4),(w,base),(0,base+h),(-w,base)]
        if side:
            tube([[at(x+a,y+b,z) for b,z in section] for a in (-l,l)],'43445b')
        else:
            tube([[at(x+b,y+a,z) for b,z in section[::-1]] for a in (-l,l)],'38394e')
    nave(0,0,6.8,23,24,10)
    nave(0,-3,5.2,17,23,9,True)
    spire(0,-3,35,27,5.1)
    for s in (-1,1):
        spire(s*6,-21,28,22,3.4)
        spire(s*14,-3,24,15,2.32)
        nave(s*8,0,3.45,20,15,7)
        for i in range(7):
            y=-17+i*5.88
            shaft(s*12.8,y,-4,18,.93,.78,5)
            shaft(s*12.8,y,18,22,.95,.036,5)
            shaft(s*6.7,y,12,27,.51,.28,5)
            shaft(s*6.7,y,27,31,.42,.036,5)
            for j in range(3):
                def arch(u): return at(s*(12.8-6.3*u),y,14.2+9.2*u**.58)
                stem(arch(j/3),arch((j+1)/3),.71*scale,.76*scale,'46465a',5)
    for j in range(16):
        a=j*tau/16
        x=23*cos(a);y=30*sin(a)
        h=R(6,16)
        shaft(x,y,-5,h,4.2,3.5)
        shaft(x,y,h,h+R(4,13),3.68,.08)
    finish(name)
basilica(1.25,93,1.03,.82,'Minster')
basilica(4.1,112,.83,-.56,'Priory')
