# Kacper · crab

## 2026-12-16 · first isolated port

The host advances KacperCombat at 60 Hz. The unmodified evidence is under PortReference/Reference/app. See src/combat.js (ON_FOOT, KITS.crab, hit, attack, cast, stepHero, stepBober, stepShot and stepZone), aim.js, mayhemTest.mjs, critters.js, dream.js, bober.js, fx.js and view.js. No crab-specific source test was supplied. The local oracle follows the Battle fixture pattern from mayhemTest.

Implemented the mounted 1,150 HP pool, third-page pierce and slow, Bober outbound and return hit sets, book orbit, owner-local Gnawed, six book pulls, shove and page pulses, champion-only single Q refund, eagle telegraphs and the ridden landing. On lethal mounted damage the human starts with saved HP (initially 550). Human ink, piercing Hardback, slam, heal, power from hits and kills, gated remount at 100, 575 restored cat HP and the remaining eagle cooldown are implemented. Duel champion hits use 0.74 and round to the closest integer. Sandbox removes this reduction, regeneration and skill cooldowns.

### Host integration

Use namespace ChudSelect.Champions.Kacper. Attach KacperController at runtime to a dedicated active unit-scale GameObject on a flat Y=0 training floor. It initializes in Awake. No scene or input hooks are installed. Example for the coordination chat, using System.Numerics.Vector2 for world XZ.

```csharp
var player = root.AddComponent<KacperController>();
player.Combat.Sandbox = true;
var target = new Enemy { Id = 42, Position = new System.Numerics.Vector2(0, 9) };
player.Combat.Targets.Add(target);
player.BindMarkers(dummy);

// Each accumulated host tick, supply a normalized aim and movement, held attack,
// sprint and duck, and latched jump and Cast edges. Zero Cast means no cast.
player.Step(new Command { Aim = System.Numerics.Vector2.UnitY, Cast = Cast.E, Distance = 9 });
dummy.position = new UnityEngine.Vector3(target.Position.X, target.Y, target.Position.Y);
// Draw player.DrawMarkers(camera, scale) inside the host OnGUI.
```

Use player.Receive(postMitigationDamage) for incoming damage. Combat.Events clears at the next Step. Cooldown slots are seconds in Q/E/C/R order, status and action countdowns are ticks. The controller plays cues immediately. A headless host can instantiate KacperCombat directly. Give each hostile proxy a unique stable Id, set Minion, Structure or Boss where appropriate, and set Height, Radius and Protected. Bounds default to duel half-extents (34,36).

The prototype owns target HP, displacement and status updates. Keep proxies per caster. Before multiplayer, separate shared victim updates from per-caster marks, resolve hits through shared mitigation, clear external CC on stand, and drive replay-safe client events from snapshots. No transport, team selection, world collision, revival, shop, augments, terrain, combat against structures with tower protection or enemy AI here. Status durations use whole ticks and boundary differences are possible. The clock for skill cooldowns uses repeated double subtraction to preserve the source's tick 301 buffered Q.

### Presentation and assets

Authoring/Champions/crab/build.py reads assets/crabPhoto.glb, kacper.glb and bober.glb only on first import. Subsequent builds use the editable packed .blend files here. Blender exports gzip mesh data with named node pivots, normals, vertex colours, UVs, submeshes and separate projected face textures. The runtime constructs rigid meshes without FBX importer or scene changes. Six local voice clips are decoded from calls.json key[0] as mono signed 16-bit 24 kHz PCM. Check rights before distribution.

Run from project root in PowerShell.

```powershell
$a='Authoring/Champions/crab'
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' -b --factory-startup --disable-autoexec -t 5 --python-exit-code 1 -P "$a/build.py"
node "$a/audit.cjs"
# Inspect crabPhoto.png, kacper.png and bober.png before publishing.
& "$a/Publish.ps1"
& "$a/Check.ps1"
```

Procedural pose layers move the flying book, ears/head area, forelegs, tail, human gait, handoff, throw return and Bober run. The original twelve Bober animation tracks are not played. One dynamic effects mesh draws cast radii, countdown arcs, field pages, wing silhouettes, trails, impacts, Gnawed, root and power. ChampionStatuses supplies slow and airborne timers on target zero. Additional concurrent sandbox Bobers and human books simulate independently but only the first of each has a full model. The eagle is a stylized silhouette. Full sound design, precise animation matching, dedicated status glyphs, HUD, hit reactions, death, LOD and pooling remain open.

### Verification

* Node source fixtures passed for all four mounted casts, Q+R, three pages, duel attack cadence, dismount, healing, remount and human HP carry. At nine units Bober struck on ticks 18/74. Eagle landed on 28/53/78. The book pulsed on 1/31/61/91/121/151.
* Unity's bundled Mono compiler and runtime passed 54 isolated C# assertions and compiled the controller and presentation with UnityEngine assemblies and shared ChampionStatuses, RatCombat and RatNicotine. These are standalone checks.
* Blender 5.3.1 generated the three source previews. Inspected the projected faces, open grimoire, cat and Bober. The binary audit checked node ordering, finite values and index ranges. Cat has 30 nodes and 90,149 triangles, human 31 and 195,344, Bober 12 and 36,378. Profile synchronous loading and rendering before spawning several champions.
* Unity Editor and Play mode unverified. Coordination owns refresh, .meta generation, shader import and console checks. Verify face orientation, lighting, animation and ground contact, handoff and book retrieval, telegraphs, audio levels, marker alignment and cleanup in Play. No shared files or saved scenes changed.

## 2026-12-17 · skinned forms, revision 04

The editable checkpoints live under Authoring/Source/crab. Both -00 copies matched the original .blend files by SHA-256. Versions 01 through 04 are separate files. Use kacper-04.blend and crabPhoto-04.blend for further editing. The earlier rigid assets remain available. No change to gameplay, shared front end, Bober, titan or Daniel.

* [Human comparison](Previews/kacper-comparison.png) shows the overlapping alternate coat, sleeves and hat in the previous prototype on the left and the ordinary hoodie and hair on the right. See grill.js lines 129–132 and 170–172, view.js around 821 and dream.js around 177. The photo's cheek whiskers are in the original texture. Preserved both supplied face textures. Adjusted head and shoulder proportions, stance and thumbs, added cloth vertex colour variation, ribbed hem and collar, continuous trouser loops across the knee and shaped pockets. First iteration looked above the book. Second exposed the left trouser top through the hem. Further passes corrected the gaze, taper and collar and narrowed the gap between folded covers. [Standing](Previews/kacper-1-1000.png) and [book glance](Previews/kacper-42-800.png).
* [Mounted comparison](Previews/crabPhoto-comparison.png) shows the earlier cat and the revised cat mid-idle. [Mounted beauty](Previews/crabPhoto-1-1000.png). The same face, paws, pendant and grimoire remain. The new hinge bones separate the right cover from LeafL following dream.js halves. The book remains part of the cat mesh and follows the human fist or projectile with the cat body scaled down. The human book previews append the book from the other file only at render time.
* One skinned mesh and one armature per editable form. Human has 14 bones, 87,664 vertices, 164,658 triangles and 3,665 dual-weight vertices. Cat has 32 bones, 142,157 vertices, 90,149 triangles and 29,446 dual-weight vertices. The meshes retain separate surface islands for clothing, hair, fur, accessories and pages. They are not watertight sculpts. Most rigid details use a single influence. Dense hair and fur still warrant profiling.
* Six-second Blender actions use frames 1–144 at 24 fps with a matching endpoint at 145. Human weight shift, breathing, raised arm and glance. Cat head tilt, paw lift, ear twitch, tail wave and page motion. KacperSkin.cs loads Skin_kacper.bytes and Skin_crabPhoto.bytes into native SkinnedMeshRenderers. KacperRig.cs samples the exported local transforms from simulation time, fades the idle during movement and casts and applies the existing procedural action layers. The existing rigid reader remains for other assets.

### Reproduction and checks

From project root, use the following commands. The two-thread setting also applies to previews. The make command builds a fresh numbered variant from -00 and refuses to overwrite existing versions. To retain manual edits, use export on the desired revision via PublishSkin.ps1.

```powershell
$a='Authoring/Champions/crab'
$blender='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b -t 2 --factory-startup --disable-autoexec --python-exit-code 1 -P "$a/skin.py" -- compare 04
& $blender -b -t 2 --factory-startup --disable-autoexec --python-exit-code 1 -P "$a/skin.py" -- beauty 04 1 1000 kacper crabPhoto book
& "$a/PublishSkin.ps1" -Version 04
# Inspect both PNGs and stage/Skin_*.json before copying.
& "$a/PublishSkin.ps1" -Version 04 -Publish
& "$a/Check.ps1"
```

Ran Blender 5.3.1 export and verification separately and matched staged and published bytes by SHA-256. Decompressed the payloads and independently reconstructed every vertex using the serialized parent hierarchy, two bone weights and sampled transforms at frames 1, 22, 42, 62, 82, 104, 125 and 144. Maximum per-coordinate deviations from evaluated Blender geometry were 5.06e-7 human and 8.80e-7 cat. Loop endpoints matched within 6e-17. Inspected the PNGs. The sandbox prevented Blender's external thumbnail cache write during saves. The numbered files themselves saved and reopened successfully. Original Node fixtures and 54 C# checks passed and standalone presentation compilation passed.

Unity editor and Play mode remain with integration. Verify runtime skinning and portrait framing including HeroStage.BakeMesh, book alignment through dismount and return, camera-side hand contact, crouch, extreme casts and sprint deformation, URP lighting, memory use and bounds for book throws. The PNGs are Cycles renders. No in-engine visual verification this pass.

### Shared guard review · 19 December 2026

Checked the book and ward against Chomp. The ear tip can touch the upper letterbox during the close camera move. See [arena footage](../../Previews/Blocking/Arena/Guard.mp4), [defenders](../../Previews/Blocking/Arena/Defenders.png), [Play](../../Previews/Blocking/Arena/Play.txt) and [Edit](../../Previews/Blocking/Arena/Edit.txt). Solo bridge captures, normal forms only. See the [integration log](../../../MIGRATION.md) for coverage and outstanding multiplayer checks.

### Shared combat art pass

Tome page baked from LeafR and textured flight silhouette. See [source, Blender studies and checks](../kaiser/CrickVFX.md#textured-combat-art-revision). Standalone compilation passed. Muted Unity review remains with the integration owner.
