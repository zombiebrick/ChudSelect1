import numpy as np
def kit(names):
    from math import sin,cos,pi
    from random import Random
    rng=Random(387)
    iron=(.051,.079,.095); edge=(.24,.335,.36); brass=(.56,.286,.064)
    dim=(.009,.018,.025); cloth=(.017,.087,.061); hide=(.107,.038,.012)
    P=[];T=[];C=[];I=[];A=[]
    def grid(bone,n,m,fn):
        a=len(P)
        for j in range(m):
            for i in range(n+1):
                x,y,z,c=fn(j,i/n)
                P.append((x,y,z));I.append(names.index(bone))
                A.append([2,.02 if c==cloth else .14 if c==hide else .73])
                C.append(np.array(c)*rng.uniform(.55,1.29)*(.69+.3*sin(i*1.72+.06*j)**2+.13*sin(i*4+j)))
                if i and j:
                    k=len(P)-1
                    T.extend([(k-n-2,k-n-1,k),(k-n-2,k,k-1)])
    def shell(bone,cx,cz,rings,n=36,angle=pi,offset=0,flute=.014):
        def sample(j,u):
            h,w,r,sag,c=rings[j]
            t=(u*2-1)*angle
            a=t+offset
            scale=1+flute*cos(12*a)
            return cx+w*sin(a)*scale,h-sag*max(cos(a),0)**4,cz+r*cos(a)*scale,c
        grid(bone,n,len(rings),sample)
    def gem(bone,x,y,z,w,h,d,c):
        def sample(j,u):
            v=[-.97,-.57,0,.57,.97][j]
            return x+w*sin(2*pi*u)*(1-abs(v)),y+h*v,z+d*cos(2*pi*u)*(1-abs(v)),c if j>0 else dim
        grid(bone,8,5,sample)
    # Closed back helm shell with a sharply shaped open face cut.
    shell('Portrait',0,.006,[(2.037,.256,.314,.049,dim),(2.041,.289,.342,.05,brass),(2.056,.286,.331,.05,brass),(2.065,.269,.308,.05,dim),(2.105,.254,.293,.029,iron),(2.176,.204,.227,.019,edge),(2.217,.13,.158,.003,iron),(2.243,.009,.01,0,iron),(2.245,0,0,0,brass)],48,flute=.043)
    shell('Portrait',0,0,[(1.736,.265,.292,.0,brass),(1.754,.271,.29,0,edge),(1.905,.267,.304,0,iron),(2.051,.275,.315,0,dim)],32,2.34,pi)
    for side in [-1,1]:
        def cheek(j,u):
            t=(u if side>0 else 1-u)
            h,w,y0,y1,c=[(1.681,.152,.253,.087,brass),(1.704,.15,.264,.094,iron),(1.829,.162,.281,.103,edge),(1.918,.185,.245,.117,iron),(1.982,.17,.24,.12,brass),(2.046,.137,.275,.122,iron)][j]
            return side*(w+(.269-w)*t),h+.073*t*(1-j*.21),y0*(1-t)+y1*t+.033*sin(t*pi),brass if t<.05 else c
        grid('Portrait',6,6,cheek)
        gem('Portrait',side*.225,1.935,.218,.027,.043,.025,brass)
    gem('Portrait',0,2.104,.308,.056,.145,.045,brass)
    gem('Portrait',0,2.103,.34,.031,.101,.021,(.016,.35,.16))
    # Fluted cuirass, overlapping plackart and gorget, open at the rear.
    for j in range(3):
        y=.968+.096*j;w=.268+.016*j
        shell('Body',0,0,[(y,w,.264,.054,brass if not j else edge),(y+.012,w+.005,.267,.054,edge),(y+.067,w-.012,.248,.045,iron),(y+.152,w-.026,.237,.032,dim)],32,1.67,flute=.036)
    shell('Body',0,0,[(1.307,.333,.29,.097,brass),(1.325,.348,.297,.097,edge),(1.369,.36,.307,.088,iron),(1.484,.395,.317,.046,iron),(1.558,.364,.255,.02,edge),(1.614,.275,.217,.017,dim)],40,1.71,flute=.037)
    shell('Body',0,.003,[(1.611,.331,.283,.123,brass),(1.622,.334,.287,.121,edge),(1.647,.277,.259,.077,iron),(1.681,.242,.244,.052,dim),(1.698,.249,.244,.05,brass)],32,1.69)
    gem('Body',0,1.373,.329,.059,.155,.03,brass)
    gem('Body',0,1.38,.353,.035,.101,.026,(.014,.318,.158))
    for side in (-1,1):
        suffix=str(side)
        for j in range(3):
            x=side*(.553-j*.041);y=1.391+j*.09;r=.191+j*.036
            shell('Arm'+suffix,x,.046*side,[(y,r,r,.035,brass),(y+.016,r+.004,r+.004,.034,edge),(y+.083,r-.03,r-.03,.012,iron),(y+.122,r*.58,r*.58,.008,dim),(y+.139,0,0,0,iron)],24,flute=.029)
            gem('Arm'+suffix,x,y+.019,.046*side+r,.018,.021,.019,brass)
        shell('Knee'+suffix,.212*side,.031,[(.188,.106,.133,.026,brass),(.203,.109,.134,.025,iron),(.344,.14,.16,.037,iron),(.408,.164,.173,.038,edge),(.438,.154,.17,.026,dim)],22,2.63,flute=.035)
        shell('Knee'+suffix,.212*side,.034,[(.425,.137,.179,.052,brass),(.457,.148,.204,.061,iron),(.505,.169,.209,.048,edge),(.529,.166,.195,.003,iron),(.537,.156,.167,-.031,brass)],24,1.98)
        gem('Knee'+suffix,.212*side,.468,.237,.041,.081,.021,brass)
        for j in range(2):
            y=.638+j*.104
            shell('Hip'+suffix,side*.184,.029,[(y,.167,.199,.05,brass),(y+.015,.168,.202,.045,edge),(y+.078,.151,.18,.028,iron),(y+.138,.141,.157,.014,dim)],22,1.69,side*.68)
    shell('Body',0,0,[(.867,.304,.249,.021,brass),(.88,.307,.251,.021,hide),(.958,.293,.245,.022,hide),(.971,.291,.248,.023,brass)],32,1.78)
    gem('Body',0,.901,.277,.081,.084,.032,brass)
    gem('Body',0,.901,.295,.053,.057,.027,iron)
    def tabard(j,u):
        t=j/7
        x=(u*2-1)*(.124+.041*(1-t))
        y=.853-(1-t)*(.342-.127*abs(u*2-1)+rng.uniform(-.027,.064))
        z=.264+.018*cos(u*19)+.04*(1-t)
        return x,y,z,brass if u in (0,1) or (j==1 and .3<u<.7) else cloth
    grid('Body',18,8,tabard)
    for side in (-1,1):
        suffix=str(side)
        # Toe-caps and overlapping upper sabaton scales.
        foot='Foot'+suffix
        shell(foot,side*.208,.075,[(.021,.135,.203,.0,dim),(.035,.142,.212,.0,brass),(.051,.143,.213,.0,iron),(.087,.133,.192,.007,edge),(.135,.108,.133,.019,iron),(.16,.094,.097,0,hide)],24,flute=.019)
        shell(foot,side*.208,.048,[(.119,.124,.173,.033,brass),(.134,.126,.176,.035,edge),(.161,.112,.136,.026,iron),(.19,.103,.108,.012,dim)],24,flute=.016)
        # Articulated brass-edged elbow cup.
        shell('Arm'+suffix,.712*side,.121*side,[(1.259,.146,.154,.013,brass),(1.273,.153,.158,.014,edge),(1.422,.169,.176,.026,iron),(1.484,.147,.142,.018,dim),(1.517,.092,.088,.018,brass),(1.535,0,0,0,iron)],20)
        # Geometric incisions trace radial ribs of helm and breast.
        for k in range(3):
            def groove(j,u):
                t=j/6
                x=.068+.203*t
                y=1.311+.062*k+.101*t+.022*sin(pi*t)+.019*(u if side<0 else 1-u)
                z=.332-.12*t*t-.017*t
                return x*side,y,z,dim if u<.99 else brass
            grid('Body',2,7,groove)
        for k in range(3):
            def slit(j,u):
                t=j/5
                x=.070+.15*t
                y=2.063+.029*k+.046*t+.013*(u if side<0 else 1-u)
                z=.323-.155*t*t-.023*k
                return x*side,y,z,dim
            grid('Portrait',1,6,slit)
        for angle in (.3,.8,1.3):
            gem('Arm'+suffix,side*(.471+.24*sin(angle)),1.588,.046*side+.249*cos(angle),.017,.018,.016,brass)
    return np.array(P),T,np.array(C),np.eye(41)[I],np.array(A)

