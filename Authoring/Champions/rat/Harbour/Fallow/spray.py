"""Draw a leaf spray with branching stems and pointed leaves into an opacity atlas."""
import numpy as np
rr=random.Random(717)
S=512
img=np.zeros((S,S,4),np.float32)
img[:,:,:3]=.67
def mark(x,y,a,l,w,b,stem=False):
    m=int(l+w+2)
    x0=max(0,int(x)-m); y0=max(0,int(y)-m)
    region=img[y0:min(S,int(y)+m),x0:min(S,int(x)+m)]
    if not region.size: return
    Y,X=np.indices(region.shape[:2])
    X=X+x0-x;Y=Y+y0-y
    U=(X*cos(a)+Y*sin(a))/l
    W=(-X*sin(a)+Y*cos(a))/w
    mask=(np.abs(U)<1)&(np.abs(W)<(1 if stem else (1-np.abs(U)**1.42)*(1+.075*np.cos(19*U))))
    value=b*(.86+.14*U+.13*(W>.0)+.2*(np.abs(W)<.054))
    region[mask,:3]=np.minimum(value[mask,None],1)
    region[mask,3]=1
def twig(x,y,a,l,depth):
    X=x+cos(a)*l; Y=y+sin(a)*l
    mark((X+x)/2,(Y+y)/2,a,l*.51,1.25+depth*.44,.34,True)
    if depth:
        for j in range(4):
            t=.38+.2*j
            twig(x+(X-x)*t,y+(Y-y)*t,a+(-1 if j%2 else 1)*rr.uniform(.35,1.15),l*rr.uniform(.42,.71),depth-1)
    else:
        for j in range(7):
            t=rr.uniform(.2,1.12)
            angle=a+rr.uniform(-1.36,1.36)
            length=rr.uniform(10,24)
            mark(x+(X-x)*t+cos(angle)*length,y+(Y-y)*t+sin(angle)*length,angle,length,length*rr.uniform(.28,.64),rr.uniform(.58,1.09))
for j in range(7): twig(255,39,.48+j*.36,rr.uniform(145,188),2)
leaves=bpy.data.images.new('Autumn',S,S,alpha=True)
leaves.colorspace_settings.name='Non-Color'
leaves.alpha_mode='CHANNEL_PACKED'
leaves.pixels.foreach_set(img.ravel())
leaves.filepath_raw=str(here/'Autumn.png')
leaves.file_format='PNG'
leaves.save()
leaves.pack()
def spray(p,axis,side,c):
    start=len(V)
    V.extend([p-side,p+side,p+axis+side,p+axis-side])
    polygon(range(start,start+4),c)
def bind_leaves(mesh,bs,attr,nodes,links):
    uv=mesh.uv_layers.new()
    for l in mesh.loops: uv.data[l.index].uv=[(0,0),(1,0),(1,1),(0,1)][l.vertex_index%4]
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=leaves
    mix=nodes.new('ShaderNodeMixRGB')
    mix.blend_type='MULTIPLY'
    mix.inputs[0].default_value=1
    links.new(tex.outputs[0],mix.inputs[1])
    links.new(attr.outputs[0],mix.inputs[2])
    links.new(mix.outputs[0],bs.inputs['Base Color'])
    links.new(tex.outputs[1],bs.inputs['Alpha'])

