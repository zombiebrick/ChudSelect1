"""Basin cut by a ravine. Three depth bands with ridges drawn from the same fault field."""
from mathutils import noise
noise.seed_set(139)
for level,(radius,peak,width) in enumerate([(38,6,14),(61,18,22),(95,43,32)]):
    n=360
    heights=[]
    for i in range(n):
        a=tau*i/n
        fault=noise.fractal(xy(a,3.1+level)+up*(level+.6),.87,2.31,5)
        crest=peak*(.48+.23*sin(a*5+.6*level)+.69*abs(fault))
        if level<2: crest*=.42+.58*abs(sin(a*3+.85))
        heights.append(crest)
    rows=[]
    for j in range(12):
        row=[]
        for i in range(n):
            a=tau*i/n
            k=j/11
            r=radius-width*(1-k)+.12*width*sin(7*a+level)
            p=xy(a,r)
            f=noise.fractal(p*.15+up*level,.9,2.11,4)
            z=-2.36+(heights[i]+1.75)*(k**1.42)+f*k*(2.4+level*1.1)
            row.append(p+up*z)
        rows.append(row)
    # Closed radial cross section. The return faces descend behind the ridgeline.
    rows.extend([[xy(tau*i/n,radius+width*.45,-3.4) for i in range(n)],
                 [xy(tau*i/n,radius-1.19*width,-4) for i in range(n)]])
    for row in rows: V.extend(row)
    for j in range(len(rows)):
        for i in range(n):
            a=n*j+i; b=n*j+(i+1)%n
            c=(b+n)%len(V); d=(a+n)%len(V)
            height=rows[j][i].z
            tint=['455039','3c4649','555965'][level]
            if level==2 and height>25+R(-1.8,1.8): tint='adb2b6'
            polygon([a,d,c,b],tint)
    ob=finish('Ridge%02d'%level)
    for face in ob.data.polygons: face.use_smooth=True

# Serrated fir silhouettes on the distant slopes.
img[:,:,:3]=.59; img[:,:,3]=0
mark(256,238,pi/2,231,4,.4,True)
for j in range(72):
    y=66+j*5.94
    s=(-1)**j; size=(1-y/504)**1.16*rr.uniform(113,225)
    slope=rr.uniform(-.52,-.21)
    mark(256+s*size/2,y+size*slope/2,slope*s,size*.51,4,.55,True)
    for k in range(31):
        t=k/31
        mark(256+s*size*t,y+size*slope*t+rr.uniform(-6,6),rr.uniform(.85,2.1),
             2+size*rr.uniform(.025,.117),rr.uniform(1,4),rr.uniform(.31,.85))
fir=bpy.data.images.new('Fir',S,S,alpha=True)
fir.colorspace_settings.name='Non-Color'
fir.alpha_mode='CHANNEL_PACKED'
fir.pixels.foreach_set(img.ravel())
fir.filepath_raw=str(here/'Fir.png')
fir.file_format='PNG'; fir.save(); fir.pack()
for sector in range(6):
    for i in range(94):
        a=(sector+R(0,1))*tau/6
        r=R(31,61)
        height=R(4,15)*(1+.18*sin(11*a))
        foot=xy(a,r,-2+max(0,r-40)*.21)
        spray(foot,up*height,xy(a+pi/2,height*R(.21,.34)),pick(['2f4645','364347','405255','263331']))
    finish('Fir%02d'%sector)
