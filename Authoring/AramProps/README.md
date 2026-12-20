# Parish props

The current editable sources are under Authoring/Source/AramProps. Keep Blender -Y forward, Z up, metres and object origins at ground level. Ford.blend holds the banks, rushes and water lilies. Use ford.py with -- --existing --publish to export edits. ParishStone animates the crossing on the paving bed.

The retired FirstPass runtime exports were removed. Relics.blend, Chuddle.blend and Knight.blend are earlier studies. Do not publish the old generators into Resources. Use topology.py to refresh the first-pass connectivity counts in topology.json.

## Connected meshes

Use the following commands from the project root with Blender 5.3.1 for the current models.

```powershell
blender -b --factory-startup --python-exit-code 1 -P Authoring/AramProps/skins.py -- --publish
blender -b --factory-startup --python-exit-code 1 -P Authoring/AramProps/stoneworks.py -- --existing --publish
```

The first command opens Chuddle2.blend and Knight2.blend, checks connectivity, manifold vertices, paint and weights, then writes skins.json and the two indexed skins. Keep Blender -Y forward and Z up. Vertex Color is a POINT attribute with alpha zero reserved for emissive detail. Export preserves parent relationships, bone head positions and four weights per point. WaveRig uses world-aligned rest axes. The idle, gait and attack curves run in Unity. chuddle2.py and knight2.py generate their respective sources from the earlier studies and can overwrite edits. The second command checks and exports the three remeshed models in Stoneworks.blend. AramProps shares coincident mesh vertices on load.
