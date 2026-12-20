"""Final ARAM objective and wave asset audit. Run with Blender in background."""
import bpy,bmesh,json
from pathlib import Path
from mathutils import Vector
here=Path(__file__).resolve().parent
src=here.parent/'Source/AramProps'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
results={}
for name in ['Sentinels','Ford2','Knight3','Chuddle3']:
    with bpy.data.libraries.load(str(src/(name+'.blend'))) as (ref,to):
        to.objects=ref.objects
    for ob in to.objects:
        sc.collection.objects.link(ob)
        if ob.type!='MESH':continue
        m=ob.data;m.calc_loop_triangles()
        bm=bmesh.new();bm.from_mesh(m)
        pool=set(bm.verts);parts=0
        while pool:
            q=[pool.pop()];parts+=1
            for v in q:
                for e in v.link_edges:
                    u=e.other_vert(v)
                    if u in pool:pool.remove(u);q.append(u)
        results[ob.name]=dict(triangles=len(m.loop_triangles),parts=parts,bad=sum(not v.is_manifold for v in bm.verts),badWinding=sum(not e.is_contiguous for e in bm.edges))
        bm.free()
        if name!='Ford2':
            assert parts==1 and results[ob.name]['bad']==0 and results[ob.name]['badWinding']==0
        if name.endswith('3'):
            assert all(0<len(v.groups)<=4 and abs(sum(t.weight for t in v.groups)-1)<1e-4 for v in m.vertices)
            results[ob.name]['bones']=len(ob.parent.data.bones)
            ob.parent.location=(-2.28 if name=='Knight3' else 2.22,-3.3,0)
        if name=='Ford2':ob.location=(0,-7.7,0)
print(results)
(here/'Review.json').write_text(json.dumps(results,indent=2))
sc.world=bpy.data.worlds.new('Dusk');sc.world.color=(.22,.31,.42)
bpy.ops.object.light_add(type='SUN',rotation=(.7,-.49,-.3))
bpy.context.object.data.energy=3.4
bpy.ops.object.camera_add(location=(2,-30,14))
cam=sc.camera=bpy.context.object
cam.rotation_euler=(Vector((0,-2.1,2.31))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=19.1
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2
sc.render.resolution_x=1220;sc.render.resolution_y=674
sc.render.filepath=str(here/'Review.png')
bpy.ops.render.render(write_still=True)
