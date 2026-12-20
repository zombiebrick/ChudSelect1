# Periodic oxide blooms, tiny pits, directional grind and hairline scratches
N=1024
npgen=np.random.default_rng(716)
def field(n,m):
 a=npgen.normal(size=(n,m))
 u,v=np.arange(N)*n/N,np.arange(N)*m/N
 i,j=u.astype(int),v.astype(int)
 f=(u-i)[:,None];g=(v-j)[None,:]
 mid=a[i]*(1-f)+a[(i+1)%n]*f
 return mid[:,j]*(1-g)+mid[:,(j+1)%m]*g
wear=field(7,7)*.067+field(28,28)*.074+field(111,111)*.056+field(612,20)*.043+field(N,N)*.045
wear-=np.maximum(0,field(252,252)-1.44)*.35
for i in range(330):
 t=np.arange(npgen.integers(7,97));a=npgen.uniform(0,pi)
 wear[((npgen.integers(N)+t*cos(a))%N).astype(int),((npgen.integers(N)+t*sin(a))%N).astype(int)]+=npgen.uniform(-.26,.31)
pixels=np.ones((N,N,4),'f')
pixels[:,:,:3]=np.clip(.719+wear,.11,1)[:,:,None]
im=b.data.images.new('Patina',width=N,height=N)
im.pixels.foreach_set(pixels.ravel());im.filepath_raw=str(root/'RoyalPatina.png');im.file_format='PNG'
if 'refine' not in sys.argv:im.save()
im.pack()
tex.image=im
def mapValue(src,start,end,low,high):
 node=nodes.new('ShaderNodeMapRange')
 for slot,val in enumerate([start,end,low,high],1):node.inputs[slot].default_value=val
 tree.links.new(src,node.inputs[0]);return node.outputs[0]
tree.links.new(mapValue(col.outputs['Alpha'],.47,.82,.35,1),mix.inputs[0])
metal=mapValue(col.outputs['Alpha'],.48,.85,0,.74)
tree.links.new(metal,p.inputs['Metallic'])
rough=nodes.new('ShaderNodeMath');rough.operation='ADD'
tree.links.new(mapValue(metal,0,.74,.753,.414),rough.inputs[0])
tree.links.new(mapValue(tex.outputs[0],.19,.98,.22,-.086),rough.inputs[1])
tree.links.new(rough.outputs[0],p.inputs['Roughness'])
bump=nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.33;bump.inputs['Distance'].default_value=.009
tree.links.new(tex.outputs[0],bump.inputs['Height']);tree.links.new(bump.outputs[0],p.inputs['Normal'])

