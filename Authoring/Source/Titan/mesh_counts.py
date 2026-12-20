"""Audit published Titan models with Blender -b --python-exit-code 1 -P this_file."""
from pathlib import Path
import bpy
import json

root = Path(__file__).resolve().parent
assets = root.parents[2] / "Assets/ChudSelect/Resources/Titan"
report = {}
for path in sorted(assets.glob("*.fbx")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    assert meshes and all(len(o.data.polygons) for o in meshes), path
    # Slots are indicative only. Actual draws depend on culling, render passes
    # and runtime instances. Preserve separate pivots, rigs and shadow groups.
    report[path.stem] = dict(
        meshes=len(meshes),
        material_slots=sum(len(o.material_slots) for o in meshes),
        triangles=sum(len(o.data.loop_triangles) for o in meshes),
        breakable_pivots=sum(o.name.startswith("Fracture") for o in meshes),
        shape_key_meshes=sum(o.data.shape_keys is not None for o in meshes),
        no_uv=[o.name for o in meshes if not o.data.uv_layers],
    )
    entry = report[path.stem]
    print(path.stem, entry["meshes"], entry["breakable_pivots"], entry["triangles"])
    if path.stem == 'Abbey':
        assert entry["meshes"] == entry["breakable_pivots"] + 1
        assert any(o.name == "Foundation" for o in meshes)
    if path.stem == 'Keep':
        assert entry["meshes"] == entry["breakable_pivots"]
assert {"Abbey", "Keep", "Precinct"} <= report.keys()
(root / "mesh_counts.json").write_text(json.dumps(report, indent=2) + "\n")
