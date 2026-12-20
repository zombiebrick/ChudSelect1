import bpy as b, sys
from pathlib import Path
root=Path(__file__).resolve().parent
exec((root.parent/'kaiser/studio.py').read_text().split("if __name__")[0])
out=root
for name in (['Breaker','Swing'] if '--iron' in sys.argv else ['Gnash','Breaker','Swing']):
    b.ops.wm.open_mainfile(filepath=str(root/(name+'.blend')))
    for o in list(b.context.scene.objects):
        if o.type in ('LIGHT','CAMERA'): b.data.objects.remove(o,do_unlink=True)
    studio()
    s=b.context.scene
    s.cycles.samples=2
    for frame in ([30,43,83] if name=='Gnash' else [30,36,43,83]):
        s.frame_set(frame)
        if name=='Gnash': render(name+str(frame),420,320,4.8,(0,-.32,1.2),(-9,-4,1.5))
        else: render(name+str(frame),420,320,7.45 if frame in (30,36) else 5.85,(0,-1,1.94),(8,-4,2))


