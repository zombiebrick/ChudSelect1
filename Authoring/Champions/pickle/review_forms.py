"""Read back the exact Unity payload, audit skinning and render hero/action views."""
import bpy,numpy as np,struct,json,sys,math,io
from mathutils import Vector,Quaternion,Matrix
from pathlib import Path
root=Path(__file__).resolve().parents[3]
out=root/'Authoring/Source/pickle'
preview=root/'Docs/Champions/pickle/Previews'
f=io.BytesIO((out/'BriarForms.bytes').read_bytes())
def num():return struct.unpack('<i',f.read(4))[0]
def arr(n,w=1,fmt='<f4'):
    a=np.frombuffer(f.read(n*w*np.dtype(fmt).itemsize),fmt).reshape(n,w)
    assert np.isfinite(a).all()
    return a
count=num();assert count==41
names=[];parents=[];track=[]
for i in range(count):
    names.append(f.read(f.read(1)[0]).decode());parents.append(num())
    track.append([arr(num(),k) for k in [3,4,3]])
assert f.read(num())==(out/'Portrait.jpg').read_bytes()
assert len(f.read(num()))>0
audit={}
convert=np.array([[-1,0,0],[0,0,-1],[0,1,0]])
def rot(q):return Quaternion((float(q[3]),*q[:3]))
def pose(key,idle=None,step=None,local=False):
    mats=[]
    for i,n in enumerate(names):
        d,r,scale=[a[min(key,len(a)-1)] for a in track[i]]
        d=d*[-1,1,1]
        q=rot(r*[1,-1,-1,1])
        if n=='Crest':scale=[.74]*3
        if n=='Growth':scale=[1]*3
        if idle!=None and i in loops:q=q@rot(loops[i][idle])
        if step!=None:
            d+=walk[i,step,:3];q=q@rot(walk[i,step,3:])
        mat=np.eye(4);mat[:3,3]=d;mat[:3,:3]=np.array(q.to_matrix())@np.diag(scale)
        mats.append(mat)
    if local:return mats
    for i,j in enumerate(parents):
        if j>=0:
            assert j>i
    for i in reversed(range(count)):
        if parents[i]>=0:mats[i]=mats[parents[i]]@mats[i]
    return np.array(mats)@bind
def contact():
    # Translate each hip along the stance vertical using the weighted sole samples.
    for suffix in ['1','-1']:
        hip=names.index('Hip'+suffix)
        foot=names.index('Foot'+suffix)
        mask=(ids[:,0]==foot)&(p[:,1]<.10)
        ix=ids[mask];wt=w[mask];samples=p[mask]
        assert len(samples)>10
        def lowest(j):
            mats=pose(rest,step=j)[ix]
            h=np.einsum('ijk,ik->ij',mats[:,:,1,:3],samples)+mats[:,:,1,3]
            return float(np.min((h*wt).sum(1)))
        errors=[]
        for j in range(61):
            swing=max(0,math.cos(j*math.tau/60)*(1 if suffix=='1' else -1))
            target=.003+(.095 if big else .14)*swing**2
            walk[hip,j,1]+=target-lowest(j)
            errors.append(abs(target-lowest(j)))
        assert max(errors)<.002
        print('Sole',suffix,'max error',max(errors),flush=True)
    f.seek(-walk.nbytes,1);f.write(walk.tobytes())
def library():
    # Convert the game-local channels back to Blender rest-relative bone keys.
    arm=bpy.data.objects['BriarRig']
    idle=arm.animation_data.action
    idle.use_fake_user=True
    idx=[names.index(b.name) for b in arm.pose.bones]
    change=np.eye(4);change[:3,:3]=convert
    restInv={}
    for i in idx:
        b=arm.data.bones[names[i]]
        restInv[i]=np.linalg.inv(np.array(b.matrix_local))
        if b.parent:restInv[i]=restInv[i]@np.array(b.parent.matrix_local)
    clips=[('Stride',0,60),('Transform',0,93)]
    if big:clips+=[('ClawL',96,136),('ClawR',137,177),('Slam',178,218),('Meteor',219,259),('Quake',260,300)]
    else:clips+=[(n,301+41*i,341+41*i) for i,n in enumerate(['Cut','Sweep','Crush','Fault','Roots','Spin'])]
    for title,first,last in clips:
        action=bpy.data.actions.new(label+' '+title);action.use_fake_user=True
        arm.animation_data.action=action
        lastq={}
        for tick in range(first,last+1):
            vals=pose(rest,step=tick,local=True) if title=='Stride' else pose(tick,local=True)
            for i in idx:
                b=arm.pose.bones[names[i]]
                local=restInv[i]@change@vals[i]@change.T
                b.matrix_basis=Matrix(local.tolist())
                if i in lastq and lastq[i].dot(b.rotation_quaternion)<0:b.rotation_quaternion.negate()
                lastq[i]=b.rotation_quaternion.copy()
                for path in ['location','rotation_quaternion','scale']:b.keyframe_insert(path,frame=tick-first)
    arm.animation_data.action=idle
    for b in arm.pose.bones:b.matrix_basis=Matrix.Identity(4)
    s.frame_set(20)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/('06-'+label+'.blend')))
def deform(mats):
    q=np.zeros_like(p)
    for j in range(4):
        ix=w[:,j]>0
        a=mats[ids[ix,j]]
        q[ix]+=(np.einsum('ijk,ik->ij',a[:,:3,:3],p[ix])+a[:,:3,3])*w[ix,j,None]
    return q@convert.T
def shot(file,eye,aim,width,key,idle=None,step=None,ratio=.72):
    q=deform(pose(key,idle,step))
    assert np.isfinite(q).all() and np.max(np.abs(q))<7
    ob.data.vertices.foreach_set('co',q.astype('f').ravel());ob.data.update()
    cam=s.camera;cam.location=eye
    cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=width
    s.render.resolution_x=960;s.render.resolution_y=int(960*ratio)
    s.render.filepath=str(preview/(file+'.png'))
    s.cycles.samples=9
    bpy.ops.render.render(write_still=True)
for big in [False,True]:
    label='Brocclk' if big else 'Broccosloan'
    n=num()
    p=arr(n,3);norm=arr(n,3);col=arr(n,3);uv=arr(n,2)
    ids=arr(n,4,'B');w=arr(n,4)
    assert ids.max()<count and np.min(w)>=0 and np.max(abs(w.sum(1)-1))<1e-6
    tris=[arr(num(),1,'<i') for i in range(3)]
    assert all(len(a)%3==0 and ((a>=0)&(a<n)).all() for a in tris)
    bind=arr(count,16).reshape(-1,4,4)
    loops={}
    for i in range(num()):
        j=num();loops[j]=arr(241,4);assert np.allclose(loops[j][0],loops[j][-1])
    walk=arr(61*count,7).reshape(count,61,7).copy()
    assert np.allclose(walk[:,0],walk[:,-1])
    bpy.ops.wm.open_mainfile(filepath=str(out/('05-'+label+'.blend')))
    s=bpy.context.scene;s.render.threads_mode='FIXED';s.render.threads=2
    ob=bpy.data.objects[label]
    assert len(ob.data.vertices)==n
    s.frame_set(20)
    evaluated=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    original=np.zeros(3*n,'f');evaluated.vertices.foreach_get('co',original)
    rest=93 if big else 341
    error=np.linalg.norm(deform(pose(rest,20))-original.reshape(-1,3),axis=1)
    print(label,'max skin error',error.max(),'at',names[ids[error.argmax(),0]],flush=True)
    assert error.max()<.001
    stats=audit[label]=dict(vertices=n,triangles=sum(map(len,tris))//3,blended=int(sum(w[:,1]>0)),maxError=float(error.max()))
    contact()
    if '--library' in sys.argv:library()
    ob.modifiers.clear()
    if not big:
        index=names.index('FloretCaster')
        blade=p[ids[:,0]==index]
        def height(m):return float(np.min(blade@m[1,:3]+m[1,3]))
        stats['idleClearance']=min(height(pose(rest,i)[index]) for i in range(241))
        print(stats,flush=True)
        assert stats['idleClearance']>0
    if '--step' in sys.argv and not big:
        shot('Stride',(-3,-8,3),(-1.24,0,1.32),5.9,341,42,10)
    if '--render' in sys.argv:
        if big:
            shot('Brocclk',(3,-8,2.6),(0,-.23,1.26),4.16,93,20,ratio=.81)
            shot('Ripper',(-4,-7,3.8),(0,-.4,1.18),4.8,117)
            shot('Earthshatter',(4,-7,3),(0,-.4,1.25),4.8,200)
        else:
            shot('Broccosloan',(-2,-8,3.3),(-1.37,0,1.25),5.47,341,20,ratio=.65)
            shot('Heart',(-1.7,-5,5),(-1.28,.05,1.21),2.38,341,20)
            shot('Cut',(7,-3,4),(0,-1.35,1.35),5.7,317)
            shot('Stride',(-3,-8,3),(-1.24,0,1.32),5.9,341,42,10)
assert not f.read(1)
(out/'BriarReady.bytes').write_bytes(f.getvalue())
(out/'audit.json').write_text(json.dumps(audit,indent=2))
