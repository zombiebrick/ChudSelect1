"""Build C without touching the Warden or shared RootMotion stream."""
from pathlib import Path
source=(Path(__file__).parent/'weight.py').read_text()
exec(source.split('def kneel(')[0])
rows={'Stillgrove':[]}
with (out/'Stillgrove.bytes').open('wb') as stream:
    stream.write(struct.pack('<i',181))
    for j in range(181):
        W=[m.copy() for m in orig]
        bob=.064*sin(j*tau/76)
        hover,lean,pitch,azimuth,gy,gz=curve(j,[
          (0,0,14,12,150,.93,-.43),(9,-.09,23,-18,77,.98,.05),
          (21,.06,-6,-76,24,1.46,.45),(34,.34,-9,-90,9,1.81,.53),
          (54,.27,3,-87,3,1.68,.52),(153,.31,2,-88,-2,1.72,.55),
          (166,.17,-7,-66,34,1.65,.58),(174,-.07,18,-15,92,1.03,.1),(180,0,10,8,155,.9,-.48)])
        flow,=curve(j,[(0,0),(31,1),(153,1),(180,0)])
        lift=hover+bob*flow
        pelvis=V((-.09*flow,.85+lift,0))
        trunk=R(lean,14+3*sin(j*.08),-4*flow)
        W[27]=T(pelvis+trunk@V((0,.6,0)))@trunk
        for s,a,b,c in [(1,33,31,29),(-1,39,37,35)]:
            W[a].translation=pelvis+V((.194*s,0,0))
            ankle=V((s*(.21-.09*flow),.11+max(0,lift)+flow*(.11 if s>0 else .04),flow*(-.24+s*.09+.045*sin(j*.07))))
            ik(W,a,b,c,ankle,V((s*.27,0,1)))
            W[c]=T(ankle)@R(flow*38,s*12,0)
        W[2]=T((.58+.044*sin(j*.06),gy+bob*flow,gz))@R(pitch,azimuth,85+9*sin(j*.044))
        W[7]=W[27]@loc[7]
        grip=W[2]@T((-.011,-.041,-.054))
        ik(W,7,6,4,grip.translation,V((.86,-.65,-.51)))
        W[4]=grip
        W[14]=W[27]@loc[14]
        palm=V((-.51+.43*flow,1.02+lift+.22*flow,.24+.29*flow))
        ik(W,14,13,11,palm,V((-.82,-.53,-.55)))
        W[11]=T(palm)@R(31,-29,40)
        L=[m.copy() for m in loc]
        for i in [2,4,6,7,11,13,14,27,29,31,33,35,37,39]:
            L[i]=W[parents[i]].inverted()@W[i]
        neck=T((0,.18,.018))
        L[26]=neck@R(14*flow+2*sin(j*.08),-8,5*flow)@neck.inverted()@loc[26]
        rows['Stillgrove'].append(L)
        for m in L:
            q=m.to_quaternion()
            stream.write(struct.pack('<10f',*m.translation,q.x,q.y,q.z,q.w,*m.to_scale()))
assert (out/'Stillgrove.bytes').stat().st_size==181*41*40+4
if '--blend' in sys.argv:
    code=source.split("if '--blend' in sys.argv:")[-1]
    exec("if True:"+code.replace("12-Hollow.blend","Stillgrove.blend").replace("frame_end=147","frame_end=180"))
