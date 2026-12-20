"""Run Blender on MogStyle.blend. The local origin seats on the mace ferrule."""
from pathlib import Path
src=Path(__file__).with_name('mog_style.py').read_text()
exec(src[:src.index('def letters')])
drink=b.data.objects['Ultra']
for o in list(scene.objects):
    if o!=drink:o.hide_render=True;o.hide_set(True)
keys=drink.data.shape_keys
keys.animation_data_clear()
basis,opened,crushed=keys.key_blocks
for key in keys.key_blocks:
    for p in key.data:
        x,y,z=p.co
        p.co=(x*5.48,y*5.48,4.55*(z+(-.062 if key==crushed else .213)))
for i,p in enumerate(drink.data.vertices):p.co=basis.data[i].co
# Socket with raised gold bands, a deep teal recess and twelve chased leaf tips.
begin()
lathe([(-.21,.10),(-.17,.146),(-.09,.193),(-.024,.40),(.026,.488),(.10,.51),(.11,.488),(.06,.36),(.04,.001)],ink)
lathe([(-.165,.128),(-.155,.166),(-.128,.173),(-.12,.153)],gold)
lathe([(-.023,.385),(-.006,.47),(.012,.503),(.029,.50)],shade)
lathe([(.027,.488),(.031,.507),(.054,.509),(.057,.50)],chrome)
lathe([(.054,.502),(.063,.518),(.083,.522),(.094,.50)],aqua)
lathe([(.091,.50),(.101,.544),(.133,.55),(.143,.53)],gold)
for j in range(12):
    a=j*tau/12
    rows=[]
    for z,r,w in [(-.114,.177,.038),(-.038,.411,.079),(.009,.501,.035),(.061,.519,.001)]:
        rows.append([((r+h)*cos(a)-u*w*sin(a),(r+h)*sin(a)+u*w*cos(a),z)
                     for u,h in ((-1,0),(0,.03),(1,0))])
    for k in range(3):
        for i,c in enumerate([gold,shade]):
            face([add(rows[k][i]),add(rows[k][i+1]),add(rows[k+1][i+1]),add(rows[k+1][i])],c)
socket=finish('Crown collar')
for frame,value in [(1,0),(31,0),(33,.37),(38,.25),(61,.25),(63,.72),(68,.58),(91,.58),(93,1)]:
    crushed.value=value
    crushed.keyframe_insert(data_path='value',frame=frame)
scene.frame_start=1;scene.frame_end=93
scene.frame_set(1)
scene.render.fps=30
sys.path.insert(0,str(root))
import royal_studio
royal_studio.out=root/'Refined';royal_studio.studio()
scene.cycles.samples=4
for obj in [socket,drink]:obj.location.z=.23
b.context.preferences.filepaths.save_version=0
exec(src[src.index('def xyz'):src.index("(root/'MogStyle.bytes')")].replace('drink,chain,cinch,jaw','drink,socket'))
for key in (basis,crushed):
    z=[p.co.z for p in key.data]
    print(key.name,min(z),max(z))
    assert abs(min(z))<.04
(root/'UltraCrown.bytes').write_bytes(raw)
for frame in [1,38,68,93]:
    scene.frame_set(frame)
    royal_studio.render('UltraCrown'+str(frame),300,370,2.68,(0,0,1.12),(.75,-10,2))
scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'UltraCrown.blend'))


