from pathlib import Path
import bpy as b, json, sys
root=Path(__file__).resolve().parent
exec((root/'royal_clearance.py').read_text().split('audit={}')[0])
body=region(obj,lambda k:k in ('Helm','Spine','Chest','Neck','Body','Knee1','Knee-1','Hip1','Hip-1'))
armor=region(obj,lambda k:k.startswith('Guard'))
hammer=region(weapon,lambda k:k=='Bell')
report={}
for clip,count in [('Gate',43),('Drain',40)]:
    rig.animation_data.action=b.data.actions['Spell_'+clip]
    hits={}
    for i in range(count):
        s.frame_set(i+1)
        v=coords(obj);w=coords(weapon)
        for part,a,c in [('body',body(v),pole(w)),('armor',armor(v),pole(w)),('guardBell',armor(v),hammer(w)),('faceBell',body(v),hammer(w))]:
            if a.overlap(c):hits.setdefault(part,[]).append(i)
    report[clip]=hits
    print(clip,hits,flush=True)
(root/'SpellClearance.json').write_text(json.dumps(report,indent=2))
if 'review' in sys.argv:
    sys.path.insert(0,str(root))
    import royal_studio
    royal_studio.out=root/'Refined'
    royal_studio.studio()
    s.cycles.samples=2
    for clip,f in [('Gate',15),('Gate',22),('Drain',17),('Drain',29)]:
        rig.animation_data.action=b.data.actions['Spell_'+clip]
        s.frame_set(f+1)
        royal_studio.render(clip+str(f),420,420,5.75,(-.45,-.45,2.347),(3,-10,1.8))
