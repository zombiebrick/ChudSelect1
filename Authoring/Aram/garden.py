greens=['364926','405f29','244226','405132','55702d','506922']
flowers=['ea5764','cc3554','f48a64','e6acd4','d374bd','9c6fb0','ffffff']
hedges=[]
def shrub(p,size,floral=False):
    hedges.append((p,size))
    if floral and R(0,1)<.18:
        col=pick(flowers)
        for i in range(12):
            a=i*2.4
            r=R(.37,.89)
            q=p+xy(a,r*size,(1.07-r*.415)*size)
            for j in range(3):
                m=q+xy(j*2.1,.046,R(-.03,.054))
                start=len(V)
                V.extend([m+xy(l*2.094,.078) for l in range(3)]+[m+up*.088])
                for l in range(3):polygon((start+l,start+(l+1)%3,start+3),col)
def garden(p,a):
    block(p+xy(a,1.04),2.77,.42,.62,'665641',a)
    for j in range(4):
        for k in range(2):
            pick([0,1,2]);R(-1,1)
        pick([0,1,2])
        shrub(p+xy(a,j*.69)+xy(a-pi/2,.24,.45),R(.76,1.69),j==1)
def alley(side,z):
    # One swept stepped bed, continuous sidewalls and wrought handrail.
    road=[];edges={-1:[],1:[]};rail={-1:[],1:[]}
    for j in range(14):
        x=side*(11.6+j*.84)
        y=z+.32*sin(j*.63)
        h=j*.128+.05
        for k in range(5):R(.061,.088);pick([0,1,2,3]);R(-.04,.04)
        for u in (-.407,.407):
            road.append([pt(x+u,y+v,w) for v,w in [(-1.8,-.04),(-1.8,h+.085),(1.8,h+.085),(1.8,-.04)]])
        for s in [-1,1]:
            p=pt(x,y+s*1.97,h)
            pick([0,1])
            edges[s].append([p+pt(0,v,w) for v,w in [(-.23,-h),(-.23,.61),(.23,.61),(.23,-h)]])
            rail[s].append([p+pt(0,v,w) for v,w in [(-.045,1.08),(-.045,1.17),(.045,1.17),(.045,1.08)]])
            if j%2==0:stem(p+up*.59,p+up*1.21,.044,.033,'2d3833')
            if j%3:shrub(p+pt(0,s*.32,.51),R(.73,1.3),j==7)
    tube(road,'857566')
    for s in (-1,1):
        tube(edges[s],'645b4b');tube(rail[s],'2d3833')
