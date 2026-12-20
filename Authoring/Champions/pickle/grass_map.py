"""Run via Blender background from the project root. Reproduce the original court's turf coverage."""
from pathlib import Path
source=Path('Authoring/Champions/rat/Harbour/Fallow/meadow.py')
# Evaluate only the deterministic surface equations before the original texture writes.
import ast
tree=ast.parse(source.read_text())
tree.body=tree.body[:next(i for i,n in enumerate(tree.body) if isinstance(n,ast.Assign) and getattr(n.targets[0],'id','')=='lichen')]
exec(compile(tree,str(source),'exec'))
coverage=(turf*(1-stone)*(r<21.8)).reshape(256,8,256,8).mean(axis=(1,3))
Path('Assets/ChudSelect/Champions/pickle/Resources/BriarGrass.bytes').write_bytes(np.packbits(coverage>.54,bitorder='little').tobytes())
# Keep continuous stone coverage for the audio crossfade at paving edges.
paving=(stone*(r<21.8)).reshape(256,8,256,8).mean(axis=(1,3))
Path('Assets/ChudSelect/Champions/pickle/Resources/BriarPaving.bytes').write_bytes(np.rint(255*paving).astype(np.uint8).tobytes())
print('Turf, stone',coverage.mean(),paving.mean())
