# City review 4

Read Docs/Tools/README.md. Root owns isolated Unity review. Compared Shell pass09, Claw Pass11 and Abbey Pass10. Preserved the central valley around the rose and flanking tower silhouettes so the face, gold tips and warm rose remain legible. Watch for cropped skyline, lost windows in fog and cliff edges exposed below the meadow.

Six Blender 5.3.1 passes in City.py. Ridge profile, keeps, town lights, forest, staggered foot of cliffs, ordered cliff rows. Viewed Pass2, Pass4, Pass5 and Pass6. The high straight cliff in Pass4 was distracting and Pass5 could overlap at its foot. Pass6 corrects the row order. Audit6.json records 32906 vertices, 57052 triangles with 5 material slots. Mesh validation passed. Blender reports node-use deprecation for 6.0. Geometry under the hill is for distance only. Unity fog, game camera and timing pending integration review.

Rebuild from this directory with Blender -b --factory-startup --python-exit-code 1 -P City.py -- --publish 6. Omit --publish to review only.
