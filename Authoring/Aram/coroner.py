"""The coroner. Cut three openings into the hood and extrude the boundary loops.
Region coordinates are stored on face corners so lens highlights stop at the bezels."""
stitch='ce9950'
patina='91602f'
burnish='efc883'
hide='613e30'
edgeHide='82573b'
pitch='221a1a'
glassTints=['18282d','233c42','314d50','4c6a69','728982']
bone=['a67d55','c0996c','866240','603a26','b68b5c']
def region(c):
    if c in (stitch,patina,burnish,'efa947','c5a56b'):return .5
    if c in glassTints:return .75
    if c in bone:return 1
    if c in (hide,edgeHide,pitch,'312323','261e20','412822','6c4833'):return .25
    return 0
def coroner(head,row,join):
    # High mantle with alternate rolls of boiled wool, leather piping and braiding.
    for z,w,d,c in [(1.921,.38,.33,'36202c'),(1.84,.695,.501,'2a1922'),(1.79,.778,.542,hide),
                    (1.808,.791,.55,patina),(1.835,.79,.55,'351922'),(1.863,.777,.544,'562132'),
                    (1.98,.548,.41,'421d29'),(2.048,.482,.389,'271926'),(2.061,.476,.39,hide),
                    (2.071,.468,.381,stitch),(2.079,.425,.352,pitch),(1.972,.364,.31,pitch)]:
        ring=[]
        for i in range(96):
            a=i*tau/96
            drop=max(0,cos(a))**6
            k=1+.047*cos(a*14+.28*sin(4*a))*(1 if z<2 else .45)
            ring.append(pt(w*sin(a)*k,-d*cos(a)*k,z-drop*(.26 if z<1.9 else .08)))
        r=row(ring)
        join(head,r,lambda i:stitch if z==1.835 and i%3 else c)
        head=r
    # Head lattice. Build only the vertices remaining around the aperture interiors.
    holes=[(-9,25,6,6),(9,25,6,6),(0,13,8,5)]
    lookup={}
    for j in range(42):
        for i in range(-48,48):
            if any(abs(i-u)<w and abs(j-v)<h for u,v,w,h in holes):continue
            a=tau*i/96
            t=j/41
            curve=sin(t*pi)**.75
            r=.336+.124*curve+.007*cos(7*a+6*t)+.005*cos(16*a-12*t)
            x=r*sin(a)
            y=-(r+.018)*cos(a)-.065*t
            z=1.967+.024*j
            if abs(i) in (17,19,32):ripple=1.026
            else:ripple=1
            lookup[i,j]=row([pt(x*ripple,y*ripple,z)])[0]
    def idx(i,j):return lookup[(i+48)%96-48,j]
    join(head,[idx(i,0) for i in range(96)],pitch)
    for j in range(41):
        for i in range(-48,48):
            if any(abs(i+.5-u)<w and abs(j+.5-v)<h for u,v,w,h in holes):continue
            k=min(abs(i),abs(i+1))
            c=hide if k<18 else '30242a'
            if k==17:c=stitch if j%3 else pitch
            if 23<=j<=26 and k>=15:c='6c4833' if j in (23,26) else pitch
            if j in (22,27) and k>=15:c=patina if i%2 else hide
            if k==0 and j>18:c=edgeHide if j%3 else stitch
            polygon([idx(i,j),idx(i+1,j),idx(i+1,j+1),idx(i,j+1)],c)
    for u,v,w,h in holes:
        # Each path begins at the lower left and goes counterclockwise.
        old=[idx(u+i,v-h) for i in range(-w,w)]+[idx(u+w,v+j) for j in range(-h,h)]
        old+=[idx(u+i,v+h) for i in range(w,-w,-1)]+[idx(u-w,v+j) for j in range(h,-h,-1)]
        n=len(old)
        if u:
            sign=1 if u>0 else -1
            centre=pt(sign*.216,-.486,2.567)
            right=pt(.961,.277*sign,0)
            normal=pt(.277*sign,-.961,0)
            # Rolled leather gasket, knurled brass retaining ring, inset domed dark glass.
            for r,d,c in [(.181,.004,pitch),(.192,.031,hide),(.194,.047,edgeHide),(.19,.055,stitch),
                          (.178,.067,pitch),(.179,.101,patina),(.183,.106,burnish),(.183,.126,stitch),
                          (.179,.132,patina),(.174,.135,burnish),(.16,.137,stitch),(.154,.13,patina),
                          (.149,.127,pitch),(.148,.112,pitch),(.136,.128,None),(.115,.146,None),
                          (.08,.16,None),(.041,.167,None),(.016,.169,None)]:
                pts=[]
                for i in range(n):
                    a=tau*i/n-.75*pi
                    rr=r+(.003*cos(24*a) if d==.126 else 0)
                    pts.append(centre+right*(rr*cos(a))+up*(rr*sin(a))+normal*d)
                new=row(pts)
                def optics(i):
                    if d==.055:return stitch if i%3 else pitch
                    if d==.135 and i%8==1:return pitch
                    if c:return c
                    a=tau*(i+.5)/n-.75*pi
                    return glassTints[max(0,min(4,int(1.6+sin(a)*1.45+(.6 if r>.13 else 0)+1.44*max(0,sin(a-.8))**18)))]
                join(old,new,optics)
                old=new
            polygon(old,glassTints[1])
        else:
            # Curved bill follows the local tangent through the hook. Raised stitched side gussets.
            for j,(y,z,w,d,bend) in enumerate([
                    (-.486,2.276,.227,.139,.03),(-.51,2.277,.242,.158,.06),(-.53,2.272,.239,.158,.06),
                    (-.548,2.27,.235,.153,.08),(-.563,2.27,.22,.149,.08),(-.582,2.27,.216,.147,.08),
                    (-.624,2.266,.205,.14,.085),(-.668,2.261,.191,.135,.1),(-.712,2.256,.177,.126,.12),
                    (-.756,2.25,.162,.119,.15),(-.795,2.242,.146,.113,.19),(-.84,2.231,.134,.104,.23),
                    (-.882,2.218,.123,.098,.31),(-.923,2.201,.112,.091,.4),(-.962,2.18,.102,.086,.53),
                    (-.998,2.154,.092,.079,.69),(-1.031,2.122,.081,.072,.79),(-1.056,2.09,.071,.064,.89),
                    (-1.078,2.054,.064,.058,.99),(-1.096,2.018,.055,.051,1.13),(-1.11,1.98,.047,.042,1.26),
                    (-1.116,1.949,.038,.036,1.41),(-1.118,1.919,.029,.029,1.57),(-1.115,1.883,.018,.017,1.72),
                    (-1.102,1.85,.005,.005,1.94)]):
                pts=[]
                for i in range(n):
                    a=tau*(i-8)/n-pi*.5
                    f=1+.047*cos(2*a)+.056*max(0,sin(a))**14
                    if i in (19,21,47,49):f+=.061
                    pts.append(pt(w*f*cos(a),y-d*f*sin(a)*sin(bend),z+d*f*sin(a)*cos(bend)))
                new=row(pts)
                def bill(i):
                    k=min(abs(i-20),abs(i-46))
                    if j<5:return [pitch,hide,edgeHide,stitch if i%3 else pitch,patina][j]
                    if k in (0,1):return stitch if j%2 else pitch
                    if i in (23,24,42,43) and j in (7,9,11,13):return pitch
                    if i in (32,33):return edgeHide
                    if j>19:return bone[3 if j>21 else 2]
                    return bone[0 if 21<=i<=45 else 2]
                join(old,new,bill)
                old=new
            polygon(old,pitch)
    head=[idx(i,41) for i in range(96)]
    # Hollowed felt crown, lifted front, crushed side and braided binding.
    for z,r,c in [(2.901,.409,pitch),(2.89,.59,'30252a'),(2.885,.818,'201b20'),(2.886,.914,hide),
                  (2.899,.926,edgeHide),(2.914,.925,patina),(2.925,.92,hide),(2.928,.898,'443539'),
                  (2.932,.756,'342831'),(2.933,.593,'3d3135'),(2.949,.49,'251c22'),
                  (2.969,.477,pitch),(2.981,.481,stitch),(3.007,.476,hide),(3.062,.472,'7b3230'),
                  (3.111,.469,'71302e'),(3.129,.463,stitch),(3.134,.454,pitch),
                  (3.171,.438,'322529'),(3.29,.417,'403438'),(3.38,.413,'382e34'),
                  (3.432,.432,'3d3337'),(3.457,.415,'554341'),(3.46,.377,'35292e'),
                  (3.413,.318,'251f25'),(3.397,.272,'281d22'),(3.42,.201,'382d30'),(3.43,.09,'302326')]:
        pts=[]
        for i in range(96):
            a=i*tau/96
            tilt=.123*sin(a+.37)+.053*cos(3*a)+.106*max(0,cos(a))**6
            radius=r*(1+.029*cos(4*a+.56)+.02*sin(3*a+9*z))
            pts.append(pt(radius*sin(a)-.26*max(z-3,0),-.081-radius*cos(a),z+tilt*r))
        new=row(pts)
        def band(i):
            if z==2.925 and i%3:return stitch
            if 3<z<3.13 and i in (5,6,12,13):return burnish
            if 3<z<3.13 and 6<i<12:return patina if z in (3.007,3.129) else pitch
            return c
        join(head,new,band)
        head=new
    return head
