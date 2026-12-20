# Chud Select • Unity migration

Keep this folder as PortReference beside Assets, Packages and ProjectSettings. Work locally in the existing Unity project. Confirm ProjectVersion.txt (expected 2022.3.62f3) and URP in Packages/manifest.json. Preserve existing scenes, settings and user edits. Guide the owner one step at a time.

## First playable milestone

After the owner requests implementation, build a separate Rat training scene under Assets/ChudSelect in native Unity C# and URP. Copy only the two UnityReady/Rat files to start. Use Generic rig, preserve the bone hierarchy, disable root motion for script-driven movement. Inspect clip names for RAT_ suffixes, loop Scurry. Check vertex colors and UVs in the material, normals, scale and ground contact before adding controls. Verify in Play mode and check the Unity console. Never assume a successful Blender reimport proves Unity works.

Daniel.fbx was exported from Authoring/Daniel21.blend. The 60 bones include RatTail0 through RatTail17. Nine actions cover BiteL, BiteR, Emerge, Hit, Inhale, Light, Lunge, Scurry and Victory. Movement blending, grip, gait and secondary motion still need runtime code. Use late chain updates with inertia, collision and teleport resets. Check idle, turns, jumping, landings and fast dives from side and rear.

## Reference map

Reference/app/src is the original game logic. Use combat.js and its tests for timings, stats and interactions. Consult view.js, critters.js, digits.js, gait.js, tail.js and nicotine.js for presentation. Read only relevant sections of embedded data files. Keep the original Blender and GLB files outside Assets. Unity may need separate conversion of other GLBs. Reference/app/build.mjs is for source verification only. No HTML wrapper is needed in Unity.

Start with a target dummy, third-person camera, movement and a bite. Then implement Q stacks and bite detonation, E first-contact burrow, single-cigarette moving C timing input by C or left click, pack and withdrawal, and R Niccy Rush. No old smoke vision. Next bring over Ben (burger), Broccosloan (pickle), Kacper (crab), Crickykaiser (kaiser), then ARAM progression, shop, augments, party lobby and the single Chuddle Crab encounter. Exclude Royale and unfinished bosses. Plan network authority before implementing combat replication. Target Windows x64. Profile frame times on first cast as well as sustained play. Check distribution rights for reference media before publishing.
