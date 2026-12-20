import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
for f in ['Assets/ChudSelect/Art/Rat/Daniel.fbx','Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/LanternQuay.fbx']:
    bpy.ops.import_scene.fbx(filepath=f,use_anim=False)
for ob in bpy.context.scene.objects:
    if ob.type!='MESH' or not ob.name in ['Daniel','Quay']: continue
    print(ob.name, len(ob.data.vertices))
    for a in ob.data.color_attributes:
        print(a.name,a.domain,min(v.color[3] for v in a.data),sum(v.color[3]<.96 for v in a.data),tuple(a.data[0].color))
