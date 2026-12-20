import bpy, numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[3]
out=root/'Authoring/Source/pickle'
preview=root/'Docs/Champions/pickle/Previews'
for label in ['Broccosloan','Brocclk']:
    bpy.ops.wm.open_mainfile(filepath=str(out/('06-'+label+'.blend')))
    s=bpy.context.scene
    arm=bpy.data.objects['BriarRig']
    ob=bpy.data.objects[label]
    assert len([o for o in s.objects if o.type=='MESH' and o.modifiers.get('Briar skin')])==1
    print(label,[a.name for a in bpy.data.actions])
    def coords(t):
        s.frame_set(t)
        mesh=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        a=np.empty(3*len(mesh.vertices),'f');mesh.vertices.foreach_get('co',a)
        assert np.isfinite(a).all()
        return a.reshape(-1,3)
    for action in bpy.data.actions:
        arm.animation_data.action=action
        a,b=map(int,action.frame_range)
        start=coords(a);end=coords(b);middle=coords((a+b)//2)
        drift=np.linalg.norm(end-start,axis=1).max()
        swing=np.linalg.norm(middle-start,axis=1).max()
        print(action.name,round(float(drift),6),round(float(swing),4))
        if action.name.endswith(('Idle','Stride')):assert drift<.0001
        assert swing>.001
    # Lay out the two camera-matched Cycles renders without resampling.
    images=[bpy.data.images.load(str(preview/(label+'-'+n+'.png'))) for n in ['original','rebuilt']]
    w,h=images[0].size
    result=bpy.data.images.new(label+' comparison',w*2+6,h,alpha=True)
    pixels=np.ones((h,2*w+6,4),'f')
    pixels[:,:,:3]=.09
    for x,image in zip([0,w+6],images):
        plane=np.empty(h*w*4,'f')
        image.pixels.foreach_get(plane)
        pixels[:,x:x+w]=plane.reshape(h,w,4)
    result.pixels.foreach_set(pixels.ravel())
    result.filepath_raw=str(preview/(label+'-comparison.png'))
    result.file_format='PNG'
    result.save()
