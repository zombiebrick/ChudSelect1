# Blender background authoring. Linear RGB pigments, wrapping world-space tiles.
import bpy, numpy as np
from pathlib import Path
out=Path(__file__).parent/'Tiles'
out.mkdir(exist_ok=True)
rng=np.random.default_rng(57233)
N=1024
v,u=(np.indices((N,N),dtype=np.float32)+.5)/N
def ramp(x):
    x=np.clip(x,0,1)
    return x*x*(3-2*x)
def mix(a,b,t): return a+(b-a)*t
def noise(nx,ny=None):
    ny=ny or nx
    a=rng.uniform(-1,1,(ny,nx)).astype('f')
    x=u*nx;y=v*ny
    i=x.astype(int);j=y.astype(int)
    s=ramp(x-i);t=ramp(y-j)
    return mix(mix(a[j,i],a[j,(i+1)%nx],s),mix(a[(j+1)%ny,i],a[(j+1)%ny,(i+1)%nx],s),t).astype('f')
def rgb(c): return np.array(c,dtype='f')
def save(name,c):
    c=np.clip(c,0,1)
    im=bpy.data.images.new(name,width=N,height=N,alpha=False,float_buffer=True)
    im.colorspace_settings.name='Linear Rec.709'
    im.pixels.foreach_set(np.dstack((c,np.ones_like(u))).astype('f').ravel())
    im.filepath_raw=str(out/(name+'.png'))
    im.file_format='PNG'
    im.colorspace_settings.name='sRGB'
    im.pixels.foreach_set(np.dstack((np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055),np.ones_like(u))).astype('f').ravel())
    im.save()
    print(name,c.mean(),c.std())
    bpy.data.images.remove(im)
def mul(c,a):return c*a[...,None]
def blend(a,b,f):return a+mul(b-a,f)
broad=noise(5)*.55+noise(11)*.29+noise(24)*.16
dry=noise(55,128)*.51+noise(123,250)*.32+noise(420)*.17
brush=noise(12,46)*.64+noise(20,100)*.36
dust=noise(580)
x=u+.004*broad+.0009*dry
y=v+.004*noise(7)+.0009*dry
def stone(name,n,m,tint,grout,amount,scatter,stagger=.5,warp=1):
    X=(u+(x-u)*warp)*n;Y=(v+(y-v)*warp)*m
    X+=np.floor(Y)*stagger
    d=np.minimum(abs((X+.5)%1-.5)/n,abs((Y+.5)%1-.5)/m)*N
    shade=rng.uniform(-1,1,(m,n))[np.floor(Y).astype(int)%m,np.floor(X).astype(int)%n]
    wash=1+shade*scatter+.13*broad+.055*brush+.075*dry+.016*dust
    pigment=mul(rgb(tint),wash)
    bevel=np.exp(-((d-5)/2.6)**2)
    level=ramp((d+.8*dry-1.3)/3.6)
    save(name,blend(rgb(grout),pigment,1-amount*(1-level))+mul(rgb(tint),bevel*.105*amount))
stone('Slate',4,6,[.142,.192,.21],[.04,.061,.068],.55,.11)
stone('Chalk',4,4,[.31,.29,.239],[.095,.10,.085],.54,.075,0,.35)
stone('Brick',13,26,[.237,.112,.063],[.062,.035,.029],.78,.30,.5,.55)
stone('Basalt',6,8,[.067,.095,.122],[.012,.02,.04],.9,.19,.5,.6)
stone('Wall',5,10,[.24,.222,.196],[.094,.083,.067],.69,.2,.5,.6)
# Broken irregular plates. Distance to the second cell controls the joint.
k=7;X=x*k;Y=y*k;i=np.floor(X).astype(int);j=np.floor(Y).astype(int)
seed=rng.uniform(.1,.9,(k,k,3));a=b=np.full_like(X,50.);shade=0
for xx in (-1,0,1):
    for yy in (-1,0,1):
        ix=i+xx;iy=j+yy
        z=seed[iy%k,ix%k]
        d=np.sqrt((ix+z[:,:,0]-X)**2+(iy+z[:,:,1]-Y)**2)
        shade=np.where(d<a,z[:,:,2],shade)
        b=np.minimum(b,np.maximum(a,d));a=np.minimum(a,d)
gap=b-a
rock=mul(rgb([.164,.207,.184]),.86+.31*shade+.22*broad+.08*dry)
moss=mul(rgb([.081,.127,.044]),1+.32*brush+.18*dry)
save('Moss',blend(moss,rock,ramp((gap-.023-.053*broad-.027*dry)/.075)))
# Broad mineral wash with directional brush strokes.
save('Wash',mul(blend(rgb([.105,.135,.13]),rgb([.224,.242,.211]),ramp(.5+.63*broad+.2*brush)),1+.045*dry+.08*brush))
save('Bank',mul(blend(rgb([.043,.079,.062]),rgb([.128,.123,.058]),ramp(.5+.73*broad+.19*brush)),1+.13*dry+.14*brush))
# Glazed floor with an eight-point star and double border.
X=(u*3)%1-.5;Y=(v*3)%1-.5
r=np.hypot(X,Y);phi=np.arctan2(Y,X)
mark=np.minimum(abs(r-.38),abs(r-.415))
star=abs(r*(1.4+.42*np.cos(8*phi))-.29)
f=1-ramp((np.minimum(star,mark)-.005)/.009)
save('Inlay',blend(mul(rgb([.066,.127,.147]),1+.19*broad+.1*dry),rgb([.47,.282,.092]),f))

