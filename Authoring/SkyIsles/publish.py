"""Publish the meshes in an open SkyIsles.blend, including local transform edits."""
import bpy, gzip, struct, os
from pathlib import Path
root=Path(__file__).resolve().parents[2]
target=root/'Assets/ChudSelect/Frontend/Stage/Resources/SkyIsles.bytes'
parts=[o for o in bpy.context.scene.objects if o.type=='MESH' and not o.hide_render]
slots=('Sandstone','Ivory','Bronze','Obsidian','Stained glass','Velvet','Wax','Fire','Marble','Slate','Basalt','Moss','Pine','Alder','River','Falls','Foam','Scarlet','Swallow','Sky','Autumn','Fir')
tmp=Path(__file__).with_name('Hall.tmp')
graphs=bpy.context.evaluated_depsgraph_get()
with tmp.open('wb') as destination, gzip.GzipFile(fileobj=destination,mode='wb',compresslevel=5,mtime=0) as f:
    f.write(struct.pack('<I',len(parts)))
    for obj in parts:
        evaluated=obj.evaluated_get(graphs)
        mesh=evaluated.to_mesh()
        faces=mesh.polygons
        if any(len(poly.vertices)>4 for poly in faces):
            mesh.calc_loop_triangles()
            faces=mesh.loop_triangles
        f.write(struct.pack('<II',len(faces),int(obj.name=='Swallows')))
        for tri in faces:
            mat=slots.index(mesh.materials[tri.material_index].name)
            f.write(struct.pack('BB',len(tri.vertices),mat))
            for idx in tri.vertices:
                x,z,y=evaluated.matrix_world @ mesh.vertices[idx].co
                f.write(struct.pack('<fff',x,y,z))
        evaluated.to_mesh_clear()
os.replace(tmp,target)



