"""blender -b --factory-startup -P Authoring/AramWildlife/Marshwing.py
Use -- --existing --publish to export editable Marshwing.blend."""
from pathlib import Path
import bpy,sys,struct
root=Path(__file__).resolve().parents[2]
name=next((n for n in ('Jewelwing','Lanternfly') if n in sys.argv),'Marshwing')
blend=root/f'Authoring/Source/AramWildlife/{name}.blend'
out=root/f'Assets/ChudSelect/Frontend/Resources/Aram/{name}.bytes'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
if '--existing' in sys.argv:bpy.ops.wm.open_mainfile(filepath=str(blend))
else:
    verts=[];faces=[];indices=[]
    def patch(c,pts,h=0,s=1):
        faces.append(tuple(range(len(verts),len(verts)+len(pts))))
        indices.append(c)
        verts.extend((x*s,-y,h) for x,y in pts)
    # Paired feelers and wings, a raised keel and a tapered abdomen.
    if name=='Lanternfly':
        patch(0,[(-.029,.02),(-.023,.06),(0,.078),(.023,.06),(.029,.02),(.038,-.03),(0,-.101),(-.038,-.03)])
        for s in (-1,1):
            patch(1,[(.01,.04),(.091,.054),(.143,.046),(.136,.014),(.087,-.011),(.02,-.014)],0,s)
        patch(3,[(0,-.108),(.026,-.082),(.031,-.042),(0,-.017),(-.031,-.042),(-.026,-.082)],.005)
    else:
        tail=.351 if name=='Jewelwing' else .178
        for s in (-1,1):
            patch(0,[(.001,.101),(.046,.047),(.019,-tail),(.001,-tail-.023)],0,s)
            patch(1,[(.001,.061),(.022,.043),(.001,-tail)],.002,s)
            verts[-2]=(.022*s,-.043,.031)
    if name=='Jewelwing':
        for s in (-1,1):
            patch(3,[(0,.098),(.016,.135),(.062,.111),(.054,.073),(.018,.069)],.009,s)
            for sign in (-1,1):
                def row(pts):
                    return [(x,y*sign+.029) for x,y in pts]
                patch(0,row([(.015,.012),(.346,.146),(.46,.148),(.48,.111),(.403,.061),(.285,.038),(.019,.004)]),0,s)
                patch(2,row([(.031,.018),(.345,.13),(.416,.138),(.36,.07),(.249,.044)]),.004,s)
                patch(3,row([(.133,.053),(.334,.13),(.34,.108)]),.007,s)
            for i in range(4):
                y=-.095-.065*i
                patch(2,[(0,y),(.02,y),(.02,y-.02),(0,y-.02)],.009,s)
    if name=='Marshwing':
        for s in (-1,1):
            patch(0,[(0,.068),(.066,.176),(.018,.07)],0,s)
            patch(0,[(.012,-.056),(.118,-.178),(.234,-.281),(.195,-.163),(.224,-.171),(.242,-.146),(.268,-.143),(.271,-.12),(.298,-.105),(.259,-.016),(.344,.018),(.409,.112),(.436,.186),(.421,.228),(.37,.238),(.321,.228),(.184,.183),(.015,.065)],0,s)
            patch(1,[(.029,.032),(.186,.141),(.306,.194),(.284,.145),(.095,.064),(.279,.122),(.286,.086),(.175,.049)],.004,s)
            patch(2,[(.031,.016),(.203,.032),(.291,.056),(.271,.009),(.18,-.021)],.004,s)
            patch(1,[(.028,-.008),(.214,-.041),(.245,-.093),(.169,-.137)],.004,s)
            patch(2,[(.028,-.024),(.146,-.134),(.098,-.12)],.004,s)
            for x,y,r in [(.359,.156,.027),(.328,.093,.019),(.213,-.1,.021),(.38,.205,.016),(.299,.022,.012),(.135,-.154,.013)]:
                patch(3,[(x-r,y),(x,y+r),(x+r,y),(x,y-r)],.009,s)
    m=bpy.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    obj=bpy.data.objects.new(name,m)
    bpy.context.collection.objects.link(obj)
    for c in ('140f22','15b9da','62efce','fff0bb'):
        mat=bpy.data.materials.new(c)
        mat.diffuse_color=(*[(v/255)**2.2 for v in bytes.fromhex(c)],1)
        m.materials.append(mat)
    for f,i in zip(m.polygons,indices):f.material_index=i
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
m=bpy.data.objects[name].data
m.calc_loop_triangles()
assert len(m.materials)==4 and 8<len(m.loop_triangles)<110
print(name,len(m.vertices),len(m.loop_triangles))
if '--publish' in sys.argv:
    data=bytearray(struct.pack('<i',len(m.loop_triangles)))
    for t in m.loop_triangles:
        data.append(t.material_index)
        for i in t.vertices:
            x,y,z=m.vertices[i].co
            data.extend(struct.pack('<fff',x,z,-y))
    out.write_bytes(data)


