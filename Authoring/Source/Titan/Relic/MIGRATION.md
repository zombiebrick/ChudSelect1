# Holy Crick amulet · review six

Root owns the isolated worker per Docs/Tools/README.md. Inspected Abbey/Pass10.png for the rose tracery, City/Pass6.png for silhouette against stone and kaiser/Film/0000.png and frame.png for the Warden breastplate. The jade lozenge, three swept brass bars and hanging drop carry the Warden emblem through the rose window motif.

Blender 5.3.1 renders from the same camera. Pass1 has clear centre contrast but a plain outer rim. Pass2 adds twelve facets and four amber points. Pass3 gives the emblem its wings and a light inset to separate the jewel in low light. Both faces carry the same relief for rotation. Audit3.json confirms one UV set, six named slots, 8,796 triangles and height 1.1 m. Exported Relic.fbx. Relic.blend is editable.

From project root run Blender with -b --factory-startup -noaudio --python-exit-code 1 -P Authoring/Source/Titan/Relic/Relic.py -- 3 to render and audit. Append --publish to save and export. Blender warns that use_nodes will change in 6.0. No Unity interaction. Check visibility at long range, edge-on rotation and carried height with each hero in Play.

### Awakening — 2026-12-20

Blender 5.3.1 Reliquary.py and Reliquary.blend author the eight hinged supports. Reviewed Authoring/Build/Reliquary/1.png, 55.png and audit.json before FBX publication. 18,700 triangles, UVs, four named materials, Unseal frames 1–3. Blender reported a use_nodes deprecation warning. RitualPaint.py bakes the two 2048-square painted relic and cradle textures with occlusion, oxidised gold and veined jade. Unity review progressed from flat gold in Library/WakeA through the painted WakeC and cleaned WakeD. Final in-engine shots in Docs/Review/Titan/HuntAudit/Entrance.jpg and Awakening.mp4.
