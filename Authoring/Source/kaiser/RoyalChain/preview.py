from pathlib import Path
import bpy as b
folder=Path(__file__).resolve().parent
exec((folder.parent/'royal_studio.py').read_text().split("if __name__")[0])
out=folder
s=b.context.scene;rig=b.data.objects['Regalia']
studio();s.cycles.samples=3
for clip,t,target,cam,size in [
 ('SweepL',18,(0,-1.6,1.65),(6,-9,4.5),5.6),
 ('SweepL',26,(1.4,-.4,1.65),(3,-10,3.5),6.8),
 ('SweepR',18,(0,-1.6,1.65),(6,-9,4.5),5.6),
 ('SweepR',30,(-1.15,-.3,1.6),(-3,-10,2),5.9),
 ('Fault',4,(-.9,-.3,1.6),(-3,-10,2),5.4),
 ('Fault',16,(0,.1,3.2),(10,-3,2),7.6),
 ('Fault',24,(0,-1.9,1.63),(-10,-2,3),7.7),
 ('Fault',18,(0,-.5,3.2),(-10,-2,2),7.6),
 ('Fault',28,(0,-1.9,1.63),(10,-2,3),7.7),
 ('Guard',24,(-.78,-.6,1.9),(5,-10,2),6.2),
 ('Ascend',23,(0,-.5,3.2),(6,-10,2),7.6),
 ('Fault',34,(-.7,-.7,1.9),(-5,-9,3),5.7)]:
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 s.frame_set(1+(2*t if clip.startswith("Sweep") else t))
 render(clip+str(t),376,376,size,target,cam)






