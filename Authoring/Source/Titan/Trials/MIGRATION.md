# Chuddle trial props

20 December 2026. Titan Hunt only. All kits and party roles share the same prop meshes. The Blender generator uses the material names from TitanCourt and retains existing Unity metadata when publishing.

Run Blender 5.3.1 with `-b --factory-startup --python-exit-code 1 -P Authoring/Source/Titan/Trials/trials.py` from the project root. Inspect Preview.png and append `-- publish` to regenerate Trials.blend and the runtime FBXs. The editable scene separates the three meshes for inspection. The generator restores a zero pivot on export.

Inspected the Cycles preview. Blender reimport checked each material list, UV availability, triangle count, height and zero origin. TrialBell passed at 2.6 metres and 10444 triangles, TrialSoul at 1.6 metres and 4782 triangles and TrialFault at 3 metres and 2400 triangles. No gameplay or input changes. Audit in audit.json. The Blender preview uses approximate lighting. Unity material binding, visibility during close combat, guest rendering and performance require the integration owner's worker.
