"""Storm oak secondary forms. Executed by warden2.py before voxel welding.

Units are metres, Y up and positive Z toward the viewer. All volumes terminate
inside a supporting limb so the disconnected-component pass keeps their tips.
"""
def sculpt_warden():
    # Push old rib ends back to form a narrow socket for the sword. The scar
    # remains on the chest joint, in line with the blade as the torso pitches.
    for i,joint in enumerate(B):
        x,y,z=u(P[i])
        if joint in (1,2) and z>.54 and abs(x)<.39 and 2.35<y<3.51:
            recess=min(1,max(0,(.39-abs(x))/.16),max(0,(.61-abs(y-2.95))/.2))
            z-=recess*max(0,z-.715)*.84
            P[i]=b((x,y,z))
        if joint in (6,9) and y<1.24:
            # Retain a central palm with space for articulated knuckle ridges.
            x=math.copysign(2.07+(abs(x)-2.07)*.74,x)
            z=.46+(z-.46)*.82
            P[i]=b((x,.61+(y-.54)*.92,z))

    for side in (1,-1):
        arm=4 if side==1 else 7
        elbow=arm+1
        fist=arm+2
        def limb(bone,path,r,lobes=5,twist=.14,n=14):
            wood(bone,[(x*side,y,z) for x,y,z in path],r,lobes,twist*side,n)

        def slab(bone,rows,skew,seed):
            # Broken, pentagonal heartwood plates with a raised axial ridge,
            # broader across the shoulder than the forearm. Taper at the root.
            contour=[(-1,.22),(-.68,.69),(-.13,1.08),(.39,.89),
                     (.85,.51),(1,-.24),(.46,-.83),(-.42,-.94),(-.96,-.56)]
            n=len(contour)
            for row,(x,y,z,w,depth) in enumerate(rows):
                start=len(P)
                for j,(a,c) in enumerate(contour):
                    wear=1+.061*cos(seed*3+j*7.4+row*.69)
                    P.append(b((side*(x+a*w*wear),y+skew*a*w,z+c*depth*wear)))
                    B.append(bone)
                    h=start+j;g=start+(j+1)%n
                    if row:
                        face=(h-n,g-n,g,h)
                        T.append(face if side>0 else face[::-1])
                if row==0 or row==len(rows)-1:
                    face=tuple(range(start,start+n))
                    T.append(face if (row>0)==(side>0) else face[::-1])

        # Three broken staves make a sloping shoulder mantle. The tallest
        # crest sits behind the clavicle, exposing a bright bevel at the top.
        slab(arm,[(1.61,2.76,.01,.17,.22),(1.57,3.02,.03,.46,.47),
                  (1.47,3.41,.01,.65,.68),(1.41,3.68,-.05,.59,.64),
                  (1.54,3.91,-.16,.38,.48),(1.79,4.09,-.28,.115,.21)],.29,2)
        for j in range(3):
            z=.34-j*.41
            x=1.93-j*.09
            high=3.94+.18*sin(j*2.3+side*.72)
            slab(arm,[(1.69,2.67,z*.37,.14,.14),(1.77,2.92,z*.74,.28,.25),
                      (x,3.31,z,.342,.32),(x+.06,3.61,z-.06,.29,.255),
                      (x+.23,high,z-.14,.114,.123)],.48,j+4)
        limb([2,2,2,arm,arm,arm],[(.32,3.35,.49),(.69,3.56,.54),
             (1.06,3.7,.45),(1.49,3.62,.58),(1.71,3.38,.61),(1.93,2.95,.34)],
             [.106,.174,.213,.175,.131,.028],6,.21,18)
        # Sweep from the back into the sword recess. Stagger the inner tips
        # to avoid a mirrored breastplate. The blade exits at (.21,-.54,1).
        lean=.031*side
        limb(2,[(.13,2.32,.56),(.30,2.50,.74),(.42,2.81,.87),
                (.38,3.07,.895),(.33,3.33,.82),(.57,3.55,.55),(.98,3.57,.31)],
             [.063,.125,.131,.103,.078,.12,.069],6,.21,18)
        for k in range(3):
            y=2.33+.318*k+lean
            x=.31+.072*k
            limb([1 if k==0 else 2]*2+[2]*5,
                 [(.49+k*.13,y+.14,-.47),(.8+.13*k,y+.15,-.19),
                  (.89+.089*k,y+.2,.186),(.79+.08*k,y+.15,.51),
                  (.61+.04*k,y+.067,.731),(x,y,.857),(x-.056,y+.093,.919)],
                 [.105,.158,.15,.126,.105,.081,.02],4,.12,14)
        # Recessed inner ribs enclose the blade without obscuring the slit.
        limb(2,[(.51,3.32,.51),(.42,3.33,.76),(.301,3.24,.916),
                (.278,3.12,.953),(.32,3.064,.981)],
             [.126,.108,.073,.046,.011])
        limb([1,1,2,2],[(.14,1.86,.39),(.22,2.12,.55),(.26,2.31,.76),(.21,2.455,.846)],
             [.104,.151,.109,.023])
        # Broad split forearm cuffs and stumps. The wrist itself retains
        # its narrow waist so the hand can roll against the ground.
        slab(elbow,[(2.07,1.33,.42,.33,.31),(2.13,1.54,.37,.52,.48),
                    (2.13,1.96,.22,.56,.55),(2.07,2.22,.10,.48,.42),
                    (2.21,2.43,-.04,.23,.23)],.28,5)
        for j in range(3):
            z=.59-j*.35
            x=2.41+.135*sin(j*1.8)
            limb(elbow,[(2.22,1.43,z),(x,1.71,z),(x+.145,2.05,z-.15),
                         (x+.225,2.31+.14*j,z-.33),(x+.18,2.43+.17*j,z-.39)],
                 [.091,.148,.163,.078,.012],5,.1,12)
        # Palm and four hooked digits arranged over a common contact plane.
        # Each finger has a high dorsal ridge and a blunt load-bearing pad.
        slab(fist,[(2.08,.702,.455,.246,.31),(2.1,.89,.46,.49,.525),
                   (2.1,1.14,.48,.536,.588),(2.08,1.33,.46,.39,.415),
                   (2.07,1.5,.44,.283,.29)],.01,7)
        for j in range(4):
            z=.46+(j-1.5)*.332
            knuckle=2.51+.099*cos((j-1.5)*1.46)
            y=.71+.035*abs(j-1.5)
            limb(fist,[(2.225,1.35,z*.84+.07),(knuckle-.086,1.201,z),
                        (knuckle,1.004,z),(knuckle-.048,.829,z),
                        (2.285,y,z),(2.075,.712,z),(1.90,.805,z)],
                 [.113,.151,.163,.15,.135,.149,.04],4,.02,16)
        # Cross the four fingers with a broad, opposing thumb.
        limb(fist,[(1.99,1.373,.747),(1.784,1.244,.86),
                   (1.691,1.077,.987),(1.757,.907,1.022),(1.961,.835,1.002),
                   (2.11,.904,.946)],[.155,.193,.169,.142,.127,.037],5,.16,16)
        # Back roots carry the silhouette through a rear gameplay camera.
        limb(2,[(.205,1.81,-.36),(.43,2.31,-.534),(.575,2.76,-.753),
                (.905,3.24,-.785),(1.276,3.581,-.666),(1.601,3.784,-.474)],
             [.053,.133,.206,.236,.202,.043],6,.18,16)
        for i in range(3):
            y=2.03+i*.34
            limb(2 if i else 1,[(.086,y,-.52),(.275,y+.131,-.709),
                 (.529,y+.262,-.798),(.853+.14*i,y+.399,-.609)],
                 [.049,.12,.113,.033])
    for i,joint in enumerate(B):
        if joint in (6,9):
            P[i].z=max(.56,P[i].z)
    assert len(P)==len(B) and max(B)<len(bones)
    assert all(math.isfinite(c) for p in P for c in p)

sculpt_warden()
