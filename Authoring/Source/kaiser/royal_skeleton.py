bone('Root',(0,0,0),(0,0,.2))
bone('Body',(0,0,1.78),(0,0,2.08),'Root')
bone('Spine',(0,0,2.08),(0,0,2.39),'Body')
bone('Chest',(0,0,2.39),(0,0,2.86),'Spine')
bone('Neck',(0,0,2.86),(0,-.04,3.08),'Chest')
bone('Helm',(0,-.04,3.08),(0,-.04,3.5),'Neck')
bone('Gaze',(0,-.2,3.29),(0,-.29,3.29),'Helm')
# The Iron Warden. Layer thick forged plates around the trapped soul.
steel=(.073,.106,.137);blue=(.027,.041,.064);black=(.009,.015,.021)
gold=(.42,.217,.079);edge=(.88,.574,.226);iron=(.29,.351,.381)
soul=(1,.505,.054) if mog else (.054,1,.666)
jade=(.041,.255,.219) if not mog else (.5,.091,.015)
def plate(k,pts,c=steel,trim=gold,ridge=.046):
 pts=[V(p) for p in pts];mid=sum(pts,V())/len(pts)
 if sum((pts[i-1]-mid).cross(pts[i]-mid).y for i in range(len(pts)))>0:pts.reverse()
 rows=[[mid+(p-mid)*scale-Y*d for p in pts] for scale,d in [(.96,-.051),(1,-.011),(.963,0),(.911,.009),(.71,.015),(.031,ridge)]]
 rings(k,rows,[blue,trim,trim,c,c],False)
def spear(k,a,bp,w,d,c=steel,accent=gold):
 a=V(a);bp=V(bp);v=bp-a;u=v.cross(Y).normalized()
 rings(k,[[a+v*m+u*w*f*cos(j*pi/3)+Y*d*f*sin(j*pi/3) for j in range(6)] for m,f in [(0,.5),(.19,.99),(.23,1),(.53,.66),(1,.008)]],[blue,accent,c,c],False)

