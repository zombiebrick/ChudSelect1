"""Bake unique meadow, old paving and relief maps in linear distances."""
from pathlib import Path
import bpy, numpy as np
here=Path(__file__).resolve().parent
N=2048
rng=np.random.default_rng(224)
def noise(n):
    a=rng.random((n,n),dtype=np.float32)
    t=np.arange(N,dtype=np.float32)*((n-1)/N)
    i=t.astype(int)
    t=t-i.astype(np.float32)
    t=t*t*(3-2*t)
    for _ in range(2):
        a=(a[:,i]*(1-t)+a[:,i+1]*t).T
    return a-.5
def sat(v): return np.clip(v,0,1)
def save(name,rgb):
    img=bpy.data.images.new(name,N,N,alpha=False)
    img.colorspace_settings.name='Non-Color'
    buf=np.ones((N,N,4),np.float32)
    buf[:,:,:3]=sat(rgb)
    img.pixels.foreach_set(buf.ravel())
    img.filepath_raw=str(here/(name+'.png'))
    img.file_format='PNG'
    img.save()
x=np.linspace(-22,22,N,dtype=np.float32)[None,:]
y=x.T
r=np.sqrt(x*x+y*y)
broad=noise(10)+.55*noise(23)
patch=noise(54)+.48*noise(135)
moss=noise(248)+.67*noise(578)+.49*noise(1408)
speckle=rng.random((N,N),dtype=np.float32)-.5
track=np.minimum(abs(x-1.45*np.sin(.33*y)),abs(r-11-.7*np.sin(x*.6))+.42)
track=np.minimum(track,abs(y+2.2+.88*np.sin(.5*x))+.7)
edge=track+.93*patch+1.4*broad+.55*moss
turf=sat((edge-.92)*1.7)
# Irregular slate pavers. Distance to second site reveals seams.
xx=x*1.58+patch*.23+moss*.045+42
yy=y*2.02+noise(56)*.19+moss*.044+56
ix=xx.astype(int); iy=yy.astype(int)
sites=rng.random((120,110,3),dtype=np.float32)
one=np.full_like(xx,100); two=one.copy(); layer=one.copy()
for a in [-1,0,1]:
    for b in [-1,0,1]:
        u,v,k=sites[iy+b,ix+a].transpose(2,0,1)
        d=abs(xx-(ix+a+.1+.8*u))**3+abs(yy-(iy+b+.1+.8*v))**3
        d=d.astype(np.float32)
        layer=np.where(d<one,k,layer)
        two=np.minimum(two,np.maximum(one,d))
        one=np.minimum(one,d)
gap=np.cbrt(two)-np.cbrt(one)
stone=sat((gap-.016)*17)*sat((1.33-edge+(layer-.5)*.85)*3)
lichen=sat((patch+moss*.8-.32)*4)
def mix(a,b,w):
    return np.array(a,np.float32)+(np.array(b,np.float32)-np.array(a,np.float32))*w[...,None]
grass=mix([51,69,35],[137,120,50],sat(.42+broad*.73+patch*.72+.19*moss))
earth=mix([53,40,32],[99,74,49],sat(.45+patch+moss*.55))
rock=mix([64,69,76],[139,133,117],sat(.24+.58*layer+patch*.27))
rock=mix(rock,[95,105,51],lichen*.52)
rgb=mix(mix(earth,grass,turf),rock,stone)
rgb*=((.86+.21*broad+.22*moss+.26*speckle+.14*patch)*(1-.53*sat((r-18)/5)))[...,None]
height=.072*stone+.032*turf+.022*moss+.008*speckle+.037*patch
dy,dx=np.gradient(height,N**-1*44)
normal=np.stack([-dx,-dy,np.ones_like(dx)],axis=-1)
normal/=np.linalg.norm(normal,axis=-1)[...,None]
save('Moor',rgb/255)
save('Relief',normal*.5+.5)
print('Grass coverage',float(turf[r<21].mean()),'stone',float(stone[r<21].mean()))
