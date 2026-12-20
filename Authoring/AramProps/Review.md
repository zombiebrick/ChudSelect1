# Lane objectives and waves

The first Unity pass covered Scuttle, Vanguard, City, Woods, Wild, River, Ford, Hollow, Belfry and Spawn. The two teams shared a repeated crystal silhouette. Bright flat cores lost their facets, metal read as paint, and the banks had regularly spaced round stones and rigid straight reeds. Chuddle and the knight remained identifiable in gameplay screenshots. The partially submerged crabs in Ford coincide with the staggered spawn countdown. The water surface continued across the channel.

The nature side now has a root-wrapped turret and a lotus supporting a luminous seed. The city has a bell tower and a brass astrolabe. Both maintain the original height and lane positions. New indexed geometry stores enamel and emission per vertex. The shared material uses directional highlights and filtered patina. The ford uses irregular stone contours, moss, bent rushes, cattails and lilies. The channel coordinates and combat rules are unchanged.

The final Blender pass reopened the four objectives, both skinned minions and the ford together. See [Review.png](Review.png) and [Review.json](Review.json). Each interactive model passed connectivity, manifold and winding checks. Both wave rigs have normalized weights with at most four influences per vertex. The ford is a scatter of separate plants and rocks. Static reeds and small details at distance remain limitations. Blender shows the sculpt paint, while Unity applies the face projection, fog, foliage movement, water and splash effects.

Run Blender 5.3.1 in background from the project root with `--factory-startup --python-exit-code 1 -P Authoring/AramProps/recheck.py`. To republish reviewed edits to Sentinels.blend or Ford2.blend, substitute `sentinels.py` or `ford.py` and append `-- --existing --publish`. Keep the existing resource names. The older Stoneworks export uses a different format and would overwrite the new assets.

