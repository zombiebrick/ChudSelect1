"""Bake the ParishStone.shader forest floor for footfalls. Blender -b -P parish_grass.py -- --publish"""
import bpy,sys
import numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[3]
heroes=root/'Assets/ChudSelect/Champions'
tex=bpy.data.images.load(str(heroes/'rat/Resources/DanielHarbour/Patina.png'))
W,H=tex.size
rgb=np.empty(W*H*4,np.float32)
tex.pixels.foreach_get(rgb)
rgb=rgb.reshape(H,W,4)
def sat(t):return np.clip(t,0,1)
def step(a,b,x):
    t=sat((x-a)/(b-a))
    return t*t*(3-2*t)
def sample(x,z,scale,c):
    u=x*W*scale-.5;v=z*H*scale-.5
    i=np.floor(u).astype(int);j=np.floor(v).astype(int)
    dx=u-i;dz=v-j
    f=sum(rgb[(j+b)%H,(i+a)%W,c]*(dx if a else 1-dx)*(dz if b else 1-dz) for a in range(2) for b in range(2))
    return np.where(f<.0031308,12.92*f,1.055*f**(1/2.4)-.055)
def landscape(x,z):
    grain=sample(x,z,.17,1)
    lip=11+7*sat((30-abs(z))/18)-abs(x)
    wild=step(-.6,1.7,-z+3.2*(grain-.5))
    damp=sample(x,z,.054,2)*.56+grain*.31+sample(x,z,.76,1)*.13
    wet=1-step(0,4.8,lip)
    # Use shader's distant seam coverage so individual mortar lines do not grow flowers.
    moss=step(.59,.77,damp+.26*.16+.21*wet+.094*wild-.1*(1-step(0,4,abs(x))))
    moss*=sat(.15+.8*.16+.58*wet)*(1-wild)+wild
    wood=wild*sat(.48*moss+(1-step(-4,4,lip))*.83+step(8,56,-z)*step(.32,.68,damp)*.57)
    bank=2.92+.39*np.sin(.78*x)-abs(z+79-.46*np.sin(.45*x))+.28*(sample(x,z,.17,0)-.5)
    return (bank<-.24)&((wood>.3)|(moss>.68))
x=(np.arange(704)+.5)/8-44
z=(np.arange(1936)+.5)/8-121
grass=landscape(x[None,:],z[:,None])
packed=np.packbits(grass,bitorder='little').tobytes()
assert len(packed)==170368
def field(x,z):
    i=int((x+44)*8)+704*int((z+121)*8)
    return bool(packed[i>>3] & (1<<(i&7)))
for z0 in (-98,-79,-54,-25,0,52):
    print(z0,sum(field(i/8,z0) for i in range(-80,80)))
assert all(not field(i/8,-79) for i in range(-80,80))
assert np.mean(grass[:800,272:432])>.1
assert np.mean(grass[1160:,272:432])<.1
(root/'Authoring/Source/pickle/BriarParish.bytes').write_bytes(packed)
if '--publish' in sys.argv:(heroes/'pickle/Resources/BriarParish.bytes').write_bytes(packed)
