from pathlib import Path
src=(Path(__file__).parent/'review_forms.py').read_text().replace('BriarForms.bytes','RootBody.bytes')
exec(src.split('def contact():')[0])
exec(src[src.index('for big in [False,True]'):src.index('    loops={}')]+ '    break')
for i in [2,4,6,11,13,27,17,29,35]:
    pts=p[ids[:,0]==i]
    if len(pts)==0:continue
    v=pts@bind[i,:3,:3].T+bind[i,:3,3]
    print(names[i],len(v),v.min(0),v.mean(0),v.max(0))
import mathutils
def check():
    from mathutils import Vector as V
    motion=io.BytesIO((out/'RootMotion.bytes').read_bytes())
    for name in ['Rest','Walk','Haul','Leap','Chop1','Chop2','Chop3','Heave','Tether','Slam']:
        size=struct.unpack('i',motion.read(4))[0]
        clip=np.frombuffer(motion.read(size*41*40),dtype='<f4').reshape(size,41,10)
        if name=='Heave':preload=clip[90:95].copy()
        if name=='Tether':
            assert np.array_equal(clip[-4:],preload[:4])
            print('E to vault matched four consecutive full-body keys')
        if name=='Slam':assert np.allclose(clip[0],preload[4],atol=1e-5)
        err=[];grip=[];tips=[];soles=[];drift=[]
        for j,tick in enumerate(clip):
            if name in ['Walk','Haul']:
                M=[Matrix.LocRotScale(V(t[:3]),rot(t[3:7]),V(t[7:])) for t in tick]
                for i in reversed(range(len(M))):
                    if parents[i]>=0:M[i]=M[parents[i]]@M[i]
                G=M[2]
                assert abs((G@V((-.439,0,2.83))).y-.04)<1e-4
                assert ((M[4]@V((.011,.041,.054)))-G.translation).length<1e-4
                gap=((M[11]@V((-.013,.035,.052)))-(G@V((.053,.035,-.319)))).length
                assert gap<1e-4 if name=='Haul' else gap>.25
                assert all((M[a].translation-M[c].translation).length<.81 for a,c in [(7,4),(14,11)])
                if name=='Haul':
                    head=M[26]@V((0,.40,.07))
                    lead=head-(M[33].translation+M[39].translation)*.5
                    assert lead.z>.42 and abs(lead.x)<.12
                    grip.append(G.translation.y)
                    if j==size-1:
                        assert max(grip)-min(grip)>.30
                        print('Sprint grip excursion',max(grip)-min(grip))
                if j==size-1:
                    assert np.allclose(tick,clip[0],atol=1e-5)
                    print(name,size,'grip, edge, arm reach and loop checks passed')
            if name not in ['Chop1','Chop2','Chop3','Heave','Tether','Slam']:continue
            # Runtime detaches the sword on vault and E. Check held samples only.
            if not (j<=44 if name=='Slam' else 10<=j<=116 if name=='Heave' else (8<=j<=23 or j>=54) if name=='Tether' else .15<=j/(size-1)<=.8):continue
            M=[]
            for t in tick:
                m=Matrix.LocRotScale(V(t[:3]),rot(t[3:7]),V(t[7:]))
                M.append(m)
            for i in reversed(range(len(M))):
                if parents[i]>=0:M[i]=M[parents[i]]@M[i]
            G=M[2]
            err.append(max(((M[11]@V((-.013,.035,.052)))-(G@V((.053,.035,-.319)))).length,((M[4]@V((.011,.041,.054)))-G.translation).length))
            tips.append((G@V((-.439,0,2.83))).y)
            if name=='Heave' and j in [42,79]:print('impact',j,'Y',tips[-1])
            soles.append(min(m.translation.y-.109 for m in (M[29],M[35])))
            if name=='Slam':
                if j==0:fixed=[M[i].translation for i in [29,35]]
                drift.extend((m.translation-x).length for m,x in zip([M[29],M[35]],fixed))
                if 32<=j<=41:assert abs(tips[-1]-.04)<1e-4
            if name=='Heave' and (13<=j<=57 or 85<=j<=101):
                if j in [13,85]:fixed=[M[i].translation for i in [29,35]]
                drift.extend((m.translation-x).length for m,x in zip([M[29],M[35]],fixed))
        if err:print(name,'frames',len(err),'palm error',max(err),'support foot clearance range',min(soles),max(soles),'plant drift',max(drift or [0]))
        assert max(err or [0])<1e-4 and max(drift or [0])<1e-4
    assert not motion.read()
check()
