import bpy,numpy as np
bpy.ops.wm.open_mainfile(filepath='Authoring/Source/pickle/04-Broccosloan.blend')
o=bpy.data.objects['Broccosloan']
idx=np.array([v.index for v in o.data.vertices if any(g.group==o.vertex_groups['FloretCaster'].index for g in v.groups)])
for i in range(0,240,12):
 bpy.context.scene.frame_set(i)
 m=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
 v=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',v);v=v.reshape(-1,3)[idx]
 print(i,v[:,2].min(),v[:,2].max())

