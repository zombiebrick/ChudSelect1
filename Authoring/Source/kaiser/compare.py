import bpy as b,sys
from pathlib import Path
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from studio import studio,render
mog='mog' in sys.argv
name='Mog' if mog else 'Warden'
old=b.data.objects['Regalia'];old.location.x=-2
for p in old.pose.bones:
 if p.name.startswith(('Eclipse','Infernal','Mantle')) and not mog:p.scale=(.0001,)*3
 if p.name.startswith('Guard') and mog:p.scale=(1.47,)*3
with b.data.libraries.load(str(root/('03-'+name+'.blend'))) as (source,dest):
 dest.objects=source.objects
for o in dest.objects:
 b.context.scene.collection.objects.link(o)
 if o.type=='ARMATURE':o.location.x=2
studio()
b.context.scene.frame_set(18)
render(name+'Compare',1180,565,8.45,(-.19,0,1.68),(0,-10,1.1))
