# Periodic multiscale pitting, vein mask and streaks. Stored as sRGB data.
import numpy as np
def weather():
    size=512
    R=np.random.default_rng(634)
    def noise(n,m):
        a=R.uniform(size=(n,m))
        def interp(a,k):
            t=np.arange(size)*k/size
            i=t.astype(int); t-=i
            t=t*t*(3-2*t)
            return (a[:,i]*(1-t)+a[:,(i+1)%k]*t).T
        return interp(interp(a,m),n)
    broad=noise(5,5)*.46+noise(14,14)*.32+noise(43,43)*.22
    fine=noise(512,512)*.42+noise(120,120)*.32+noise(47,47)*.26
    vein=np.exp(-70*abs(.6*broad+.4*noise(9,9)-.5))
    streak=.48*noise(18,138)+.32*noise(5,32)+.2*fine
    rgb=np.stack([fine,broad,streak,vein],axis=-1)
    im=bpy.data.images.new('Salt patina',size,size,alpha=True)
    im.colorspace_settings.name='Non-Color'
    im.alpha_mode='CHANNEL_PACKED'
    im.pixels.foreach_set(rgb.astype(np.float32).ravel())
    im.filepath_raw=str(out/'Patina.png')
    im.file_format='PNG'
    im.save()
    return im
patina=weather()
def wear(mat,attr,name):
    if name=='Lagoon': return
    nodes=mat.node_tree.nodes
    link=mat.node_tree.links.new
    coords=nodes.new('ShaderNodeTexCoord')
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=patina
    tex.projection='BOX'
    scale=nodes.new('ShaderNodeVectorMath')
    scale.operation='SCALE'
    scale.inputs[3].default_value=.21
    link(coords.outputs['Object'],scale.inputs[0])
    link(scale.outputs[0],tex.inputs[0])
    channels=nodes.new('ShaderNodeSeparateColor')
    link(tex.outputs[0],channels.inputs[0])
    mix=nodes.new('ShaderNodeMixRGB')
    mix.blend_type='MULTIPLY'
    mix.inputs[0].default_value=.88
    link(attr.outputs['Color'],mix.inputs[1])
    ramp=nodes.new('ShaderNodeMapRange')
    ramp.inputs[1].default_value=.22
    ramp.inputs[2].default_value=.78
    ramp.inputs[3].default_value=.34
    ramp.inputs[4].default_value=1.58
    link(channels.outputs[1],ramp.inputs[0])
    link(ramp.outputs[0],mix.inputs[2])
    bsdf=nodes.get('Principled BSDF')
    link(mix.outputs[0],bsdf.inputs['Base Color'])
    bump=nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.37
    bump.inputs['Distance'].default_value=.028
    link(channels.outputs[0],bump.inputs['Height'])
    link(bump.outputs[0],bsdf.inputs['Normal'])
