# Background mood proof only. In game Squall evaluates this in the sky pass.
n=world.nodes
link=world.links.new
coords=n.new('ShaderNodeTexCoord')
sep=n.new('ShaderNodeSeparateXYZ')
link(coords.outputs['Normal'],sep.inputs[0])
cloud=n.new('ShaderNodeTexNoise')
cloud.inputs['Scale'].default_value=4
cloud.inputs['Detail'].default_value=6
link(coords.outputs['Normal'],cloud.inputs[0])
add=n.new('ShaderNodeMath')
add.operation='MULTIPLY_ADD'
link(sep.outputs['Z'],add.inputs[0])
add.inputs[1].default_value=-.58
link(cloud.outputs[0],add.inputs[2])
ramp=n.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color=(.98,.74,.43,1)
ramp.color_ramp.elements[1].color=(.064,.1,.23,1)
for pos,col in [(.19,(1.8,1,.46,1)),(.36,(.75,.39,.34,1)),(.45,(.38,.27,.42,1)),(.64,(.16,.21,.35,1))]:
    ramp.color_ramp.elements.new(pos).color=col
link(add.outputs[0],ramp.inputs[0])
link(ramp.outputs[0],n.get('Background').inputs[0])
# Approximate the dynamic sedge in static shots.
for j in range(1760):
    a=j*2.39996+R(-.044,.044)
    p=xy(a,21.65*((j+.5)/1760)**.5)
    gap=min(abs(p.x-1.45*sin(.33*p.y)),abs(p.y+2.2+.88*sin(.5*p.x))+.7,abs(p.xy.length-11-.7*sin(.6*p.x))+.42)
    h=R(.14,.56)*max(.08,min(1,gap-.69))
    for k in range(7):
        q=p+xy(R(0,tau),R(.02,.23))
        w=xy(R(0,tau),R(.016,.041))
        tip=up*h*R(.54,1.25)+xy(R(0,tau),h*R(.12,.72))
        a=len(V)
        V.extend([q-w,q+w,q+tip*.63+w*.56,q+tip*.63-w*.56,q+tip+xy(0,.09)])
        c=pick(['515427','717732','79752a','af8e39','4d562a'])
        polygon([a,a+1,a+2,a+3],c)
        polygon([a+3,a+2,a+4],c)
finish('GrassProof')
