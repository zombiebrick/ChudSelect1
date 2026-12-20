import bpy,numpy as np
for name in ['Broccosloan','Brocclk']:
 bpy.ops.wm.open_mainfile(filepath='Authoring/Source/pickle/02-'+name+'.blend')
 o=bpy.data.objects[name]
 for m in [o.data,o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data]:
  print('mat',sum(f.material_index for f in m.polygons),len(m.polygons),len(m.vertices))
  p=np.array([v.co[:] for v in m.vertices][-3285:])
  print(p.min(0),p.max(0),p[0])
  print('uv',m.uv_layers[0].data[-1].uv[:])
 print('bone',bpy.data.objects['BriarRig'].pose.bones['Portrait'].matrix)
 print(m.uv_layers[0].name,[(a.name,a.domain) for a in m.attributes],o.data.materials[1].node_tree.nodes.get("Image Texture").image.size[:])
