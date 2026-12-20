# Castle passage
Titan Hunt cinematic only, from the rear approach to the first view into the court. The existing Abbey and Precinct have no matching intact walk-through. Check for an obstructed forward view from -60, missing masonry at the ends of the vault, and clipped banners or lamp cages along the party route. Use identical approach frames for the integrated camera review. The integration owner runs the worker and gameplay checks.

Run Blender 5.3.1 with -b --factory-startup --python-exit-code 1 -P Authoring/Source/Titan/Passage/passage.py from the repo root. This regenerates the editable blend, audits the FBX and renders four views. After inspection append -- publish to regenerate, audit and copy the FBX to Resources. Preserve any hand edits separately before regenerating.

## Gothic carving review

The old Walk view showed plain rectangular piers, a blank dado and straight lantern bars. Inspected Walk, Approach, Exit and Sconce after revealing the clustered columns, carving leaf capitals and blind arcades, doubling the standards' borders and adding pierced lanterns, quatrefoils and diamond leading. The grey opening is left for the court. The fixed camera lighting here excludes the runtime shader.

Blender 5.3.1 reimport passed at 83,200 triangles (previously 55,032), with unchanged bounds, clear route, UVs, five meshes and eight materials. The first trial extended the outer leaves beyond the bounds and into route clearance. Both checks now pass after curling them inward. Blender warns about the future removal of Material.use_nodes. Unity camera, performance, shader and gameplay checks remain with the integration owner.
