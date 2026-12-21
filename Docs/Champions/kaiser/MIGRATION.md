# Crickykaiser · kaiser · 2026-12-16

## Native training prototype

KaiserController has no Unity dependency. The host advances Step once per 1/60 s, owns the enemy list and supplies world directions, cast edges and held attack. Use a new instance on spawn. Duel is the default. Choose BattleMode.Sandbox for base health, no passive regeneration and free casts. Enemy defaults to a base-health champion dummy. Set Health to 3640 for a duel mirror and Champion to false for nonchampions.

```csharp
using ChudSelect.Champions.Crickykaiser;
using V2 = System.Numerics.Vector2;

// Once, on a dedicated active object with unit scale
var kit = new KaiserController(BattleMode.Sandbox);
var enemies = new[] { new Enemy { Position = new V2(0, 3) } };
var view = gameObject.AddComponent<KaiserView>();
view.Bind(kit);

// Each host tick, substituting the actual command
if (kit.Freeze <= 0) enemies[0].Step();
kit.Step(new Command { Aim = V2.UnitY, Attack = true }, enemies);
```

Map original slots 0–3 to Spell.Q, E, C, R. Default Command means idle. Distance uses world metres. X and Y map to Unity X and Z. Set view.Ground to terrain height. The view drives its own child transforms. The host places the dummy and camera. Call kit.Receive with damage after attacker and mode modifiers, before Mog reduction and ward. Set Disabled, Rooted, SlowBy and Vault from host statuses. ResolveCollision runs before shots and impact. For real units adapt Enemy.Receive to return damage after absorption, capped to remaining health, before rounding. Keep target objects stable while shots are live. Consume PullVelocity, Pull, Air and Slow once per world tick. Append KaiserMarkers to a shared ChampionStatuses target row after clearing, then call RenderBodies and DrawMarkers. The self view supplies ward, prime, soul warning and drain indicators.

Freeze is the remaining throne pause. Advance the caster during this pause while suspending other world simulation. A shared authority must arbitrate simultaneous transformations, synchronize projectiles and zones after all movement, and replicate snapshots and cues separately. No shared files, scene setup, input polling, editor control or network transport in this milestone.

## Source and verification

Read Reference/app/src/combat.js, especially lines 64–73, 208, 306–387, 667–707, 750–805, 1055–1189, 1243–1262, 1373–1390 and 1677–1686. nicTest.mjs uses kaiser as Daniel's opponent and mayhemTest.mjs includes him in the roster. Neither supplies a full kit test. Authoring/Champions/kaiser/oracle.mjs runs the supplied Battle directly with explicit duel inputs. Run `./Authoring/Champions/kaiser/Verify.ps1` at the project root. This uses Node, Unity's standalone Mono compiler and the existing Assembly-CSharp.dll for the shared marker API. It does not start Unity.

* Node duel matched hit ticks 13, 40, 80 and 113 for held attack then Q tapped on tick 70. Damage was 74, 74, 137 and 444 with souls 14, 28, 42 and 64. The original Battle also resolves unit separation. The isolated test checks unobstructed leap travel separately.
* E absorbed 250, storing 162.5 and gaining 30 souls. C restored shield to 218 and healed the caster from 1500 to 1538.518 including regen. C drains within 7 or 11 metres, uses 20-tick pulses and only enters six-second cooldown on depletion.
* R enters the throne pause 675 ticks after casting. Ghost time stays at 10 during the 66 paused ticks. The shade uses homing shots and occupies no unit slot.
* 57 isolated native assertions passed, including missed third, shield break, rooted leap, multi-target Q, mode scaling and freeze. Standalone compilation of controller, view and markers passed. No Unity editor test or shader compilation claimed.

## Art and next pass

Reference/lord/assets/lord.glb was converted through Blender 5.3.1. The generated editable copy is Authoring/Champions/kaiser/Lord.generated.blend. Save manual variants under a new name before rebuilding. The generated FBX was reimported, audited and [rendered](../../../Authoring/Champions/kaiser/Lord.png). One skinned mesh, 94,002 vertices, 24 bones, normalized weights, linear vertex colours and 3.523 m height. Removed a Blender helper sphere and verified colour binding on the reimport. From the project root run Blender in background with `--factory-startup --disable-autoexec --python-exit-code 1 -P Authoring/Champions/kaiser/model.py` for staging. Inspect Lord.png before adding `-- --publish`. Run `node Authoring/Champions/kaiser/audio.cjs` for the five original 24 kHz voice clips from ironvoice.json and four synthesized effects. The kaiser selection line is reserved.

KaiserView uses the source hierarchy and procedural poses inspired by kaiser.js, the scale curve from mog.js, casting voice triggers from view.js, and pooled arcs and impacts inspired by fx.js. The coordination chat should refresh Unity, check console and URP shader import, bind in training and verify front direction, colour space, animation contacts, status rows, voice timing, Q forecast versus impact and shade shots in motion. The current prototype lacks exact two-hand IK, planted feet, cloth deformation, death and respawn presentation, full cinematic/music, terrain sampling, audio mixing and a performance pass. Shared battle work includes team filtering, perks, structure protection, raid rules, world collision, deterministic replay across platforms and common HUD integration.
## Crickykaiser and Lord Mogkaiser · 17 December 2026

The match view now loads two independent skins. Warden is the base form and shade. Mog has the additional horns, eclipse and fiery mantle from kaiser.js, with the original 1.47 shoulder scale. KaiserView scales the regalia during the original 1–2.5 growth curve. It samples the exported four-second idle and blends it with the procedural combat rig. Both LocalArena and BattleActor already bind this view. The shared HeroStage still requests the original Kaiser/Lord and uses its own poses. Coordinate a gallery update separately. No shared source, original FBX, scene, settings or PortReference edits.

### Editable assets and method

Authoring/Source/kaiser holds the unchanged 01-Reference.blend checkpoint, 02-Warden and 02-Mog mesh checkpoints and the 03-Warden and 03-Mog animated .blend files. Keep independent copies of manual edits before rerunning. KaiserView.cs and Regalia.shader in this authoring directory are pre-pass backups. The current runtime files live under Assets/ChudSelect/Champions/kaiser.

This is a source-based rebuild. It preserves the supplied face sculpture, plate designs, chain, mace and cape insignia. Welded split vertices per rigid group, reconstructed quad patches, built anatomical torso, neck and limb sections with blended joint loops under the armour, added collar and cuff edging and reshaped the cape folds. One skinned mesh object per form contains separate articulated shells, not a watertight single surface. The original vertex paint now carries form-specific eyes, cooler facial planes and a darker hair treatment. A packed tiled brushed-metal texture uses bind-space box UVs. The new Spine, Neck and Hem bones separate the head turn, breath, gauntlet shift and trailing cloth. The two idles look in different directions and Mog additionally flexes its mantle and rocks the halo.

### Evidence

* [Base comparison](Previews/WardenCompare.png) and [Mog comparison](Previews/MogCompare.png) show the original on the left at source form scales and the rebuild on the right. The poses differ. [Base front](Previews/Warden.png), [base rear](Previews/WardenBack.png), [Mog front](Previews/Mog.png) and [Mog rear](Previews/MogBack.png) are Blender Cycles renders. Reviewed the first draft and revised collar coverage, surface grain and the studio floor before publication.
* Blender 5.3.1 used two CPU threads. Clean FBX reimport preserved 62,365 vertices and 48,016 quads for Warden and 66,567 vertices and 51,734 quads for Mog. Both have 27 bones, 5,510 blended vertices, normalized weights, UVs and vertex colours. Both exported actions passed 121 evaluated samples from start through the repeated endpoint at 30 fps. Maximum foot drift and loop closure error were zero, maximum adjacent displacement 0.02182 m. See Warden.json, Mog.json and the Loop reports in the source folder.
* Published Warden.fbx, Mog.fbx and Forged.png to Resources/Kaiser with matching SHA-256 hashes. Authoring/Champions/kaiser/Verify.ps1 passed the JS reference scenarios, 57 native checks and isolated C# presentation compilation against the installed Unity assemblies.
* No Unity editor refresh or Play run in this chat. Integration should check generic clip import and sampling, texture and URP shader compilation, crown growth on R, idle to attack transitions, overlaps during moving swings, and the shade in both arenas. Blender timings do not verify Unity compression, root transforms or rendering.

### Reproduction

Run from the project root. Scripts regenerate staging files only. After reviewing reports and PNGs, publish the two FBXs and Forged.png without replacing any metadata.

```powershell
$a='Authoring/Source/kaiser'
$b='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$env:BLENDER_USER_RESOURCES="$PWD/Authoring/Champions/kaiser/Cache"
foreach($mode in 'base','mog'){
    foreach($file in 'forge','compare'){
        & $b -b --factory-startup --disable-autoexec -t 2 --python-exit-code 1 "$a/01-Reference.blend" -P "$a/$file.py" -- $mode
        if($LASTEXITCODE){throw $file}
    }
}
& $b -b --factory-startup --disable-autoexec -t 2 --python-exit-code 1 -P "$a/verify.py"
./Authoring/Champions/kaiser/Verify.ps1
```
 
## Holy revenant redesign · baseline
Tools selected from Docs/Tools/README.md and Docs/READ_FIRST_VISUALS.md are the offline combat checks, Animation Workshop, Replay Inspector and visual checklist. Integration owns the worker. Existing kaiser registration includes Warden, Mog and Regalia. Prior comparison evidence is Previews/Warden.png, Mog.png and Stomp43.png. Failures to fix are the short shins and oversized head, the forward dangling mace during locomotion, and the missing belt helmet and pickup. Proposed matched host capture for kaiser with target (0, 2.5), yaw 0 and side orbit 90 at distance 7, pitch 10. Walk 60 ticks, idle 12, cast Q, inspect ticks 15, 33, 34, 43, 55 and 60. Check both hands, sole drift, ground contact, physical recovery and camera occlusion. Repeat with R and in the brightest and darkest lanes.

### 2026-12-18 • Warden stomp animation test

Blender 5.3.1 used the 27-bone 03-Warden.blend. The editable [04-Stomp.blend](../../../Authoring/Source/kaiser/04-Stomp.blend) retains Vigil and adds Warden_Stomp. The 79 samples at 60 Hz include boot plant at frame 39 and mace contact at 43. Stomp.json records frame, lowest spike and boot offsets. Minimum spike clearance 0.012 m. Supporting foot drift below 7 mm. Inspected [lift](Previews/Stomp31.png), [plant and impact](Previews/Stomp43.png) and [recovery](Previews/Stomp65.png). [Half-speed preview](Previews/Stomp.mp4) is silent.

Run Blender in background on 03-Warden.blend with -P Authoring/Source/kaiser/stomp.py and optional -- --movie to rebuild the action. To preserve manual edits run only bake_stomp.py against 04-Stomp.blend. Copy the audited Stomp.bytes to Assets/ChudSelect/Champions/kaiser/Resources/Kaiser preserving its meta. The staged skeleton FBX had scale and axis issues in Unity. The practice rig now consumes 16 bind-relative turns plus body height from the editable action. Existing Warden and Mog FBXs are unchanged. No live Q balance or timing changes.

Verify.ps1 passed 57 checks and presentation compilation. Reviewed the isolated Unity [unblocked side view](../../Previews/Blocking/Slam-Side.png) and [block](../../Previews/Blocking/Slam-Brace.png). The trial advances the visible model toward its dash endpoint before the authoritative Q. Check foot travel and mace penetration before promoting it to live gameplay. See the main migration log for shared evidence.

## Iron Warden redesign · 18 December 2026

Crick retains the supplied face and curls. The body, proportions, mantle, gauntlets, boots, mace and belt helm are newly modelled in Blender. The first [cloth draft](Previews/WardenPlate.png) was rejected. The final design removes the tabard, crosses and neck rings. It uses layered drake plate, dark forged steel, an exposed throat, a soul seal at the chest and a suspended four-jawed maul. The halo, light and flared horns distinguish Lord Mogkaiser. Both forms use one skinned mesh object, including the helmet and weapon. Independent rigid shells sit over flexible weighted linings.

[Base](Previews/IronWarden.png) · [Rear](Previews/IronWardenBack.png) · [Mog](Previews/IronMog.png) · [Mog rear](Previews/IronMogBack.png) · [Visor](Previews/IronMasked12.png) · [Wind-up](Previews/IronFault13.png) · [Contact](Previews/IronFault24.png)

[Motion preview](Previews/IronMotion.mp4) and [frame strip](Previews/Review.png) show a Blender Workbench study at 24 fps with the slam slowed for inspection. It uses the in-place walk, Fault Line, equip and release. Beauty stills use Cycles. No Unity frames or effects in that movie. An independent review identified Fault 13/40 masking the face and sliding feet through the impact. The revised wind-up shifts toward the loaded shoulder. The lead boot lifts into a stagger and remains planted through the strike. The leap tuck now ends at contact. The render loop also exposed a duplicate weapon seal, a blank rear mantle, forward shoulder interference, and excessive collar height. The current exports include the revisions.

### Editable files

Use Authoring/Source/kaiser/08-Warden.blend and 08-Mog.blend. Pick a Crick_ action in the Action Editor, start on frame 1 and set the playback end to the last key for that action. There are 60 runtime bones plus eight animation handles. The baked two-link solve plays by default. For manual adjustments enable the IK override constraint on the appropriate Elbow or Knee and animate its matching IK_Gauntlet or IK_Sole and Pole control. Turn the constraint back down to return to baked playback. The mace and visor have their own keyed paths. Moving a wrist control alone does not reauthor those props. The source has separate finger and tip bones and rigid jaw armour. No facial blend shapes.

06 files contain the deform rig and actions before the interactive controls. 07 adds handles. 08 includes tested pole angles. Save manual revisions to a new file. The generators overwrite numbered stages. From the project root run Authoring/Source/kaiser/iterate.ps1 to assemble cathedral.py from local modelling sections. Run Blender 5.3.1 with -b --factory-startup --disable-autoexec -t 2 --python-exit-code 1 on 03-Warden.blend and -P Authoring/Source/kaiser/cathedral.py -- base, then repeat with -- mog. controls.py builds the 08 sources from 07. film.py runs against 06-Warden.blend. Production FBXs include the four-second idle. The other animations are baked as character-space samples by bake.py and read by IronMotion.cs. Changes made directly to a Blender action need rebaking before game use.

### Isolated checks

* IronWarden.fbx and IronMog.fbx reimported individually. Base 77,377 vertices, 150,968 triangles. Mog 88,881 vertices, 172,616 triangles. Both have 2,904 multi-weight vertices, one to four normalized influences, UVs, colour, a 60-bone rig, zero measured idle foot drift and zero closure error across 121 evaluated samples. See IronWarden.json and IronMog.json in the source folder.
* controls.py moved all four targets on both rigs at idle frame 4. Endpoint errors stayed below 0.006 mm. This checks endpoint tracking, not the elbow direction through every possible manual pose. WardenIK.json and MogIK.json store the results.
* The 24 actions include eight idle/ground movement takes, Jump, Land, two sweeps, Crush, Fault, Leap, the 78-tick defence Stomp, Gate, Drain, Ascend, Crown, Masked, Unhelm, Recoil and Fall. Some actions are authoring variants only. Both motion files matched byte-for-byte. node Authoring/Source/kaiser/testMotion.cjs passed finite sample checks, normalized rotations, primary grip, selected loop endpoints and two-hand contact plus foot lock for four impacts. The computed lowest weapon point was at ground level on each contact. All 57 isolated controller assertions, reference JS scenarios and standalone C# presentation compilation passed with Authoring/Champions/kaiser/Verify.ps1.

### Integration handoff

KaiserView uses new Resources/Kaiser/IronWarden, IronMog and IronMotion assets in the champion folder. No previous character FBX, scene, shared frontend file or PortReference asset was replaced. The visor hangs at the belt through ordinary movement, rises during R entry and comes off during the throne pause. The shade retains the base mesh. The match view retains TestFrame and BraceMace hooks and adds a pooled stone burst for Crush and Fault. Combat inputs, balance, host and guest rules are unchanged. HeroStage still loads the earlier Warden. The integration owner should adapt its gallery poses and bounds before switching the gallery. A direct alias will leave the weapon detached during the procedural salute.

Docs/Tools/README.md and Docs/READ_FIRST_VISUALS.md reviewed. The existing shared HeroVisualChecklist registers kaiser and the older Warden/Mog. Integration owns the checklist and worker. Add the IronWarden.fbx, IronMog.fbx and IronMotion.bytes requirements there. No Unity commands or live Play actions issued here. No new editor report available. Run the baseline sequence above in the isolated worker, including live visual scan, frame, Animation Workshop, replay and profiler. Verify asset import and shader masks, grip and plate intersections in all camera angles, helmet transfer, drill frame 42, root orientation, guest replication, hit debris, scale transition and first actionable frame. Check for foot skating against world speed and inspect dark and bright lanes, crowds, overlap, attack interrupts and performance settings. The meshes remain high detail and have no lower LOD. Runtime frame cost, compression, imported animation and camera clearance are unmeasured.

## Royal refit baseline
Reviewed Docs/Tools/README.md and Docs/READ_FIRST_VISUALS.md. Integration owns the isolated worker and shared HeroVisualChecklist. Baseline IronWarden, IronMog, IronMotion and Review under Previews. Three failures are the luminous mechanical chest and shoulders, stiff plated back, and a front-loaded strike with no natural two-hand ready pose. Compare kaiser idle 60, walk 60 ticks, settle 36, Q for 56 ticks vs dummy at z 2.5. Inspect yaw 0 and 90 degrees at distance 7 pitch 10. Look for weight transfer, pommel clearance, cloak penetration and planted feet at tick 34. Keep Blender reviews separate from actual Play evidence.

### Block replay integration • 18 December 2026

The earlier Stomp test remains editable. The current match model uses the IronWarden rig and its Stomp action in F8. For block cinematics use [Swing and Breaker](../../../Authoring/Source/Blocking/README.md), including all 60 joint transforms and the independent Mace, Bell and Impact. The first integration showed the shaft pointing away from the bell. Recovered actual skin bind transforms before pivot and joint initialization in both IronMotion sources. The replay places the actor by the bell after sampling, preserving the solved hands. Blender check.py measured 1.94 m from grip to bell and sub-millimetre secondary grip error during contact. The 57 checks and standalone presentation compile passed. Unity isolated review captured [swing](../../Previews/Blocking/HeldGuard/Swing-Bind.png), [overhead](../../Previews/Blocking/HeldGuard/Slam-Gather.png) and [intercept](../../Previews/Blocking/HeldGuard/Slam-Bind.png). Check the extreme top of the mace at full lift and hand intersection at unusual angles. Live Q damage timing, gallery model and balance are unchanged. Other IronWarden acceptance work remains separate.

## Royal Warden and Royal Mog

The new match assets use Crick’s original face, a close helm with horsehair crest, rounded lion harness, crimson riding coat and cape, square-toed steel sabatons and a six-flange iron maul. The ascended version retains the halo, horns and back spines. The belt helm and clothing are islands of the body skin. Kingsbane is a second mesh on that same skeleton. This supersedes the earlier one-object specification. Neither mesh is a continuous watertight solid. UV wear uses a packed, repeatable field of oxide, grain, pits and scratches with the metal mask in vertex alpha. Blender also has bump and roughness. Regalia in Unity uses separate cloth and metal highlights and retains HeroLighting passes.

Authoring/Source/kaiser/royal.py runs against 03-Warden.blend in Blender 5.3.1 with -- base or -- mog, one at a time with -t 2. Checkpoint 09 has the baked actions. 10 adds target and pole tracks. Run royal_controls.py for calibrated 11 copies. Keep IK override at zero for playback, raise it for editing. The engine uses the separate sampled motion bank. Artist edits to actions require rebaking the bank. royal_install.ps1 checks the bank, copies the staged resources and compares their hashes. Earlier authoring files and runtime variants are retained.

Round-trip evidence in RoyalWarden.json and RoyalMog.json covers two meshes each, normalized weights, UV and colour layers, 60 bones and 121 idle samples. Body counts are 92,512 and 99,252 vertices, plus 4,071 weapon vertices each. 18,428 body vertices have blended weights. Idle closure error was zero and maximum boot travel about 0.0000012 m. RoyalWardenMotion.bytes and RoyalMogMotion.bytes are identical. testRoyal.cjs checks all 26 clips for finite values, unit rotations, arm segment lengths, shaft contact and sudden elbow and wrist changes, nine closed loops and four planted impacts. royal_verify.py compared saved action channels with solved joint endpoints on seven clips before saving, maximum error under 0.000015 m.

The first fault strike inherited an implausible wrist orientation and missed the clavicle translation during baking. The new solve chooses elbow swivel over the complete two-arm arc and rolls each palm on the shaft. The largest single-frame rear-hand change fell from 151.3 to 42.6 degrees on Fault. At sample 24 of 40 the elbows flex 71.3 and 63.5 degrees, palm heel to forearm alignment errors are about 24 and 9 degrees, grip spacing is 0.497 m and the bottom of the striking head touches z=0. The solve measures synthetic joint geometry. It does not validate muscle loading, every finger contact or all armour collisions.

KaiserView now loads RoyalWarden, RoyalMog, RoyalMotion and RoyalPatina. IronMotion carries the mace across movement, blends the lower body independently during pickup and rebuilds the sliding grip and Bell on a rigid axis. No controller timing changes. Authoring/Champions/kaiser/Verify.ps1 passed the source oracle, 57 checks and isolated presentation compilation. The gallery, blocking data and shared tools remain with integration. Refresh and Play were not run here. Use the Royal resource names in HeroVisualChecklist and recheck the earlier baseline, F8 at Stomp 42, cast interruption, equipment transfer, dash and blend clearance, authoritative movement speed, shared replay offsets and import bounds. Profile both high-detail skins and the shade together. LODs and Unity shader/import validation are outstanding.

### Final movement and clearance pass

Both 11- files passed live control offsets in Blender on all four chains, with endpoint errors under 0.00001 m. Review RoyalWardenIK.json and RoyalMogIK.json. The helmet moved 0.118 m farther out in guard, the hook lengthened and the shaft now follows ribcage pitch during locomotion. RoyalClearance.json reports no overlapping triangles between the Visor and the Hip1/Knee1-weighted side of the garment and leg or between the Mace shaft and Guard-1. This covers four Vigil poses and each integer sample in Walk, Sprint, Creep, Retreat, Left, Right and Fault on Warden. This excludes the helmet donning transition, fingers, other armour panels and game interpolation. Sampled handle vertices retain roughly 0.046–0.063 m clearance to the pauldron in royal_gap.log. The carry is animated with clearance, not a physical resting contact.

After reviewing the overhead recovery and both sweeping cuts, the solver now turns the hips and chest through the sweeps. Maximum palm heel to forearm angle in the revised bank is 44.83 degrees on SweepL, 40.97 on SweepR, 45.93 on Fault and 4.29 on Walk. testRoyal.cjs checks those measures and primary contact, with secondary contact on two-handed actions. The limits are regression checks for this rig, not anatomical standards. Brace now solves the off arm where reachable and leaves unreachable corrections alone. The runtime blends the beginning of the slam before locking the strike. No Unity editor verification of these adjustments.

[Guard](Previews/RoyalWarden.png) · [Helmet](Previews/RoyalMasked.png) · [Stride](Previews/RoyalWalk.png) · [Impact](Previews/RoyalFault.png) · [Ascended](Previews/RoyalMog.png) · [Motion review](Previews/RoyalMotion.mp4) · [Sweeps](Previews/RoyalSweeps.mp4). The 30 fps Blender workbench review shows the guard, lift, walking cycles, lowering, front and side slam retimed for inspection and donning the helmet. The two cuts play at half speed. These are vertex colour motion studies with fixed floor and no game VFX. Still renders use Cycles. Gameplay timing, grip during interrupted blends, physical mass and cloth behaviour in extreme poses remain separate checks.

### Shared guard review · 19 December 2026

Inspected the Royal Warden swing, overhead and Chomp defence. Corrected the initial boot sink, the stomp hitting the floor before the catch and the head crop. The training stomp can contact the ground three ticks after a miss. Recheck transformed armour and extreme ranges. See [arena footage](../../Previews/Blocking/Arena/Guard.mp4), [defenders](../../Previews/Blocking/Arena/Defenders.png), [Play](../../Previews/Blocking/Arena/Play.txt) and [Edit](../../Previews/Blocking/Arena/Edit.txt). Solo bridge captures, normal forms only. See the [integration log](../../../MIGRATION.md) for coverage and outstanding multiplayer checks.


### Crick · Royal Warden follow-up · 19 December 2026

* The gallery and match share Royal Warden. [Gallery](../../Previews/Blocking/Crick/gallery.png), [portrait](../../Previews/Blocking/Crick/portrait.png) and [hall](../../Previews/Blocking/Crick/hall.png) came from isolated Unity Play. Compared the same views across four lighting and material passes. White stone lost the carved shadows, then the mottling overwhelmed the cheeks. Normalizing head space restored visible grain on the moving sculpture. The final review found clear eyes, weathered curl detail and a complete weapon silhouette. Kept earlier source assets for historical work.
* [Editable combo](../../../Authoring/Source/kaiser/RoyalChain/RoyalChain.blend) derives from the Warden rig. The countercut now crosses 34 cm lower. Both joins match all 60 joints within 0.000001 m. The clearance test caught shaft intersections at Fault 33–34 and Crush 25. Retested all four revised clips after correction. No tested shaft intersections at sampled poses. Interpolated interrupts and every possible armour contact remain outside this test. Node checked grip, 26 clips, finite transforms and 22 unchanged clips. Verify.ps1 passed 57 controller checks and the isolated presentation compile.
* Reviewed walk, sprint, jump, landing, turns, planted soles, cape follow-through and guard entry. Kept the raised carry across takeoff after the first review caught an abrupt drop. Crick shares aiming and input behaviour with Sloan and retains a dedicated mace rig. E and C remain unchanged. Front views can hide the face behind the overhead weapon.
* [Impact](../../Previews/Blocking/Crick/Impact.png) shows the final telegraph and landing. Revised the flash, dark ground patch, edge heat, trail, shattered rim and dust after repeated match captures. Dust now follows the combat presentation clock so short bursts survive paused captures. The foot ring and impact pulse can appear as separate centres. [FaultGround](../../../Authoring/Source/kaiser/FaultGround.blend) supplies visual rubble only. Up to 16 scars persist before reuse. Healing begins around 20 s and finishes by 30 s. Collision and navigation stay intact.


* [Chain](../../Previews/Blocking/Crick/Chain.png) and [motion checks](../../Previews/Blocking/Crick/Motion.txt). At 60 Hz the first link lingered over the same key. Retimed the end of the first two sweeps and accelerated the entry into the return cut. The nominal first transition now covers 0.637 m over ten intervals, previously 0.174 m, with no stationary steps. This is a bone-space sampling check, separate from visual review. The reviewer verified continued motion at frames 166–176 and headroom at 226–227. Reel04 and Reel05 kept contacts at frames 150, 191 and 232. Reel05 releases held attack earlier to avoid requesting another buffered swing and uses a wider side view. The shot changes between drills are for review only.


* RoyalReview05 passed the fresh offline Unity Play check. Q missed at 53 and hit once at 54. [Ground](../../Previews/Blocking/Crick/Ground.png) shows the break and restoration. [Controls](../../Previews/Blocking/Crick/Controls.png) show ordered strikes, held guard strafing at yaw 84°, walk, sprint, jump and landing. [Play checklist](../../Previews/Blocking/Crick/Play.txt) returned zero review items. The close diagnostic camera crops the weapon above the lift. For the complete motion see [game speed](../../Previews/Blocking/Crick/Crick.mp4) and [half speed](../../Previews/Blocking/Crick/Study.mp4). Both contain 417 real bridge captures from Reel05. Blender encoded the former at 60 fps with offline game cues and the latter at 30 fps silent. Stereo audio decoded with a peak of 0.329. Muted worker, no hardware listening test or live multiplayer. See [integration results](../../../MIGRATION.md) for the scripted balance warning.


### Planted Crick · 19 December 2026

[Game-speed reel](../../Previews/Blocking/Crick/Planted/Crick.mp4) · [model](../../Previews/Blocking/Crick/Planted/Gallery.png) · [stone detail](../../Previews/Blocking/Crick/Planted/Portrait.png) · [motion](../../Previews/Blocking/Crick/Planted/Motion.png) · [Q and C](../../Previews/Blocking/Crick/Planted/Spells.png) · [E](../../Previews/Blocking/Crick/Planted/Ward.png)

Compared Reel05 to Reel06 with the same movement sequence and earlier attacks. Moved the target six metres closer for planted Q, widened the shot for the high draw and added E and C. The 567 frame clip has offline sound cues, with illustrative step timing. Unity hardware audio wasn't auditioned. The supplied walk, swing, Q and aura GIFs informed timing and silhouette. No reference art ships in game.

* Blender [12-Warden](../../../Authoring/Source/kaiser/12-Warden.blend) and 12-Mog have flared gilt pauldrons, articulated gauntlets and no helmet or hook. Retain the empty bone and prior clips for compatibility. Both round trips passed. Normal and transformed bodies use darker marble in combat. Replaced helmet animation selection and removed voice playback. Legacy sound assets remain on disk.
* Revised RoyalChain [source](../../../Authoring/Source/kaiser/RoyalChain/RoyalChain.blend). Blender and Node verified the left and right sweeps at 6.17 and 5.95 m wide. Q draws the head 1.30 m behind the root, then the knee reaches 0.31 m. No tested shaft, torso or head collisions over 154 samples. Separate shoulder checks covered 234 gait samples and 279 refined rig samples. The 57 controller checks and standalone compile passed. Added delayed cape response, shoulder seating, extra sprint lean, leg drive, 320 ms landing compression, footfall and plate cues. Extreme capes, emotes, ascended combat and interrupted blends still need player review.
* [Iron Ward](../../../Authoring/Source/kaiser/IronWard.blend) uses its own 43-sample clip via iron_ward.py. [Pommel test](../../Previews/Blocking/Crick/Planted/Ward.txt) initially measured 205 mm of clearance. Adjusted two-hand placement until the mesh rested on the ground. E retains the immediate shield and emits three timed visual fronts. C uses the shared host's existing heal and shows an inward spiral. It no longer depends on a second presentation-only soul check. New step cues were generated with plate_steps.py.


### Weight, timing and cape review · 19 December 2026

The earlier Reel06 passed contact checks but missed the reference motion. The next two Unity takes repeated the same strike inputs, planted Q and walk into sprint. The combo camera moved to an elevated three-quarter angle to expose depth. See the [Blender timing and grip results](../../Previews/Blocking/Crick/Weight/Chain.txt), [154-pose clearance test](../../Previews/Blocking/Crick/Weight/Clearance.json), [stride log](../../Previews/Blocking/Crick/Weight/Stride.txt) and [movement samples](../../Previews/Blocking/Crick/Weight/Gait.png).

1. Compared the uploaded Q GIF's frame delays with Unity. The original release took about 217 ms versus roughly 60 ms in the GIF. Started the hips down before the hands and moved the last overhead arc into four 60 Hz ticks. Retained host tick 54.
2. The attack GIF concentrates motion in the last 120 ms and sends sparks through the target. Late acceleration now crosses the target at tick 18. Added a rocking dummy, hit flash and feedback. The existing game chain is faster than the GIF's roughly 1.32 s repetition.
3. The previous 35% walking stance caused unintended flight. Walk now uses 51% at a 3.12 m cycle and sprint 36% at 4.5 m. The [stride bank](../../../Authoring/Source/kaiser/RoyalStride.blend) has nine revised clips. Tested the Bell and shaft against the pauldron across 421 samples. Shaft angle measures 17.4–19° walking and 15.5–17.1° running in Blender.
4. The rigid cape pierced the back plate. Separated the velvet from the coat in [13-Warden](../../../Authoring/Source/kaiser/13-Warden.blend) and 13-Mog. In Play, 23 damped cross sections with a pinned collar replace the separate panel. The cloth uses approximate chest and belt constraints. There is no full mesh collision solver.
5. Q recovery rebounded too far upwards. Lowered the return and added a diagonal pull. The first attempts failed elbow and shaft checks. Rebuilt until the checks passed.
6. Fixed stale cape resets, guarded the renderer lookup and moved the yoke centre out from the steel. Checked both banks against the same 60-joint order.
7. [Q review](../../Previews/Blocking/Crick/Weight/Strike.png). Reel07 confirmed a 67 ms release but the wake had bright angular edges. Reel08 interpolates the arc, fades the rear and moves the brightest effect to the floor.
8. [Autos](../../Previews/Blocking/Crick/Weight/Sweeps.png). Lowered the countercut load, shortened the star, carried sparks along the strike and softened cape twist. A more extreme load grazed the shoulder and was dropped. From the elevated side view the weapon can still pass behind the torso.
9. The first sprint-stop recording ran into the arena boundary. Moved the run back to open ground, reversed travel after the turn, added world-space follow-through in the hem and increased ribcage expansion and delayed weapon settlement in the idle loop.

10. Final independent review confirmed the improved Q sequence, shoulder carriage, planted gait and cape settling through the turn. No steel penetrating the yoke in the sampled views. Idle breathing remains subtle at distance. With the elevated camera the countercut is obscured at frames 160–185 and the upper cloth twists at the waist. A separate [default camera capture](../../Previews/Blocking/Crick/Weight/Player.mp4) with the same dummy distance and attack hold verified three hits at 18, 59 and 100 and the mace visible to the left across the reload. At contact the shoulders briefly obscure the dummy. Further camera work would need to account for both angles.

[Comparison](../../Previews/Blocking/Crick/Weight/Comparison.mp4) · [Match](../../Previews/Blocking/Crick/Weight/Crick.mp4) · [Two idle loops and turn](../../Previews/Blocking/Crick/Weight/Mantle.mp4). Blender replayed all four strike actions against the new 13-Warden mesh with no tested hard contacts in RoyalChain/mantle_clearance.json. See [Unity checks](../../../MIGRATION.md) for scope and caveats.


## Tank • rest-rig rebuild

The shared match now alternates two horizontal strikes at 100 damage each. They hit on tick 32, with 72 ticks between starts. The retired third launch and its damage bonus do not occur. Walk/sprint base speeds are 4.4/8.4 m/s. Q holds aim through tick 126, hits at 66 in a 3.6 × 5.45 m rectangle and finishes recovery at 162. E shields at start and drives the mace base down at tick 48, with visual ground damage out to 6.65 m and recovery through 96. It adds no attack damage. The separate historical KaiserController harness retains its original prototype rules. Match play uses SharedBattle.

Authored [stride](../../../Authoring/Source/kaiser/RoyalStride.blend), [strikes, guard and rise](../../../Authoring/Source/kaiser/RoyalChain/RoyalChain.blend), [fall](../../../Authoring/Source/kaiser/RoyalChain/RoyalFall.blend), [spells](../../../Authoring/Source/kaiser/RoyalSpells.blend) and [fracture mesh](../../../Authoring/Source/kaiser/FaultTear.blend). Check exported banks against 13-Warden.blend with check_match_motion.py. 22 actions and 1,021 sampled poses passed [8,168 segment checks](../../Previews/Blocking/Crick/Tank/JointCheck.txt). See [movement](../../Previews/Blocking/Crick/Tank/StrideRebuild.md), [combat](../../Previews/Blocking/Crick/Tank/ChainRebuild.md) and [spells](../../Previews/Blocking/Crick/Tank/SpellRebuild.md) for individual Blender checks. The normalized Gate clip in the spell notes uses the match clock above. The .76 s clock only applies to the local preview.

The first muted capture (Tank09) exposed reversed calves despite clean origin checks. Corrected armature-space rest vectors and repeated the movement inputs and camera in Tank10. Examined the leg chain and cloth at matching frames 350, 389 and 399. Changed the auto and E review angles to separate the target and caster. [VFX](CrickVFX.md) and [audio](CrickAudio.md) came from separate workstreams. The new cue log tracks Crick's actual clip, tick, gain and pitch. The rendered reel uses the V2 WAVs at these times at 73% gain and excludes other audio and spatial attenuation.


### Unity review

[Reel](../../Previews/Blocking/Crick/Tank/Crick.mp4) · [limb comparison](../../Previews/Blocking/Crick/Tank/Legs.png) · [guard and movement](../../Previews/Blocking/Crick/Tank/Movement.png) · [E](../../Previews/Blocking/Crick/Tank/Ward.png) · [Q hold](../../Previews/Blocking/Crick/Tank/Pin.png). Play and edit checklists returned zero review items. The muted worker verified the Q pin and release, alternating 1/2/1/2, heading while strafing, gait, release and landing. No compiler errors, shader errors or exceptions found in the final worker log. Guard and gauntlet run details are in the root migration entry. The 13-Warden leg gaps were gone in the repeated walk, sprint and jump frames 389, 418 and 442. Watch for clipping between cloth, weapon and armour during blends. The long cape still uses the existing procedural solver. E briefly obscures the caster. Other VFX edits after capture and the live audio mix are unverified.

### Shared combat art pass

Patinated lion wings, nave window and cyan ward wave. See [source, Blender studies and checks](../kaiser/CrickVFX.md#textured-combat-art-revision). Standalone compilation passed. Muted Unity review remains with the integration owner.


## Divine Mog • mobile combat

[16-second reel](../../Previews/Blocking/Crick/DivineMog/Crick.mp4) · [E](../../Previews/Blocking/Crick/DivineMog/Shield.png) · [C](../../Previews/Blocking/Crick/DivineMog/Divine.png) · [stance expired](../../Previews/Blocking/Crick/DivineMog/MogExpired.png).

The current match, picker and HUD supersede Tank's kit. Attacks permit movement through windup, contact and follow-through. Q allows slow walking during the lift and an indefinite hold at tick 39. The final descent commits at 61, contact lands at 66, and movement can start recovery at 70. Standing still keeps the one-second floor pin. The new attack keys and handoffs retain the 32/72 tick auto contract. Divine Mog locks its variant at attack start. See [match controls](../../Frontend.md).

E drinks even at full meter, shields immediately, pushes at 48, awards up to 60 Mog at 150 and ends at 192. Only C at 100 starts Divine Mog. Its 90-tick flex leads to 1,200 ticks of empowerment. The HUD uses a 100-point scale, with 12 simulation units per point. Crick's unused vault and tether fields carry the meter and flex. Input bit 64 requests a held Q. The 87-byte snapshot is preserved. Use matching builds. No active R in SharedBattle. The historical reference harness still contains retired abilities.

Authored [drink and flex](../../../Authoring/Source/kaiser/RoyalSip.blend), [can and accessories](../../../Authoring/Source/kaiser/MogStyle.blend) and the opposing attack variants via RoyalChain/bake.py. The can uses the user-supplied photo. See [fit](../../Previews/Blocking/Crick/DivineMog/MogStyle.md), [clip checks](../../Previews/Blocking/Crick/DivineMog/MogChain.md) and [audio](../../Previews/Blocking/Crick/DivineMog/MogSip.md). The original aura prototype in MogPilot was replaced with art from the shared Brushwork sheet in Mog01. Unity batches and animates these motifs around the posed rig. The shield uses the VFX team's Parish art. The separate, transparent layer-30 lens draws the hand and jaw during E and C. The glove masks much of the can label at the mouth. The aura can partially cover the weapon silhouette during the brightest hits.

Reviewed Mog01 at swings 16/52 and 357/393, held lift 119, Q impacts 133/447, shield around 212, drink, crush, full normal meter and C activation from 290, plus expiry. The footage uses two simulation ticks per image. Sound is the offline reconstruction from logged events, including the temporary original instrumental. The YouTube source was inaccessible. After the reel, addressed the can's depth, SSAO and shadow checklist flag and guaranteed a four-tick Q contact window before early recovery. Repeated the [sip](../../Previews/Blocking/Crick/DivineMog/MogCheckSip.png) and moving charge with the refreshed worker. The held sample remained at 39 and travelled to Z -4.60. The recovery sample reached 142 and Z -2.75. No verification of live Relay, device sound, all camera occlusions, full-team overdraw or the OnGUI bar in the orbit reel.

## 2026-12-19 · Grip01

- Rebuilt the normal and Divine left and right cuts and their second pair in Blender. The combo flag travels in snapshot bit 32. Swings stay below the head, lead with alternating feet and hips, and continue behind the body. Confirmed contact resists for 72 ms in presentation. Cadence, walking and simulation stay live.
- Q reaches 7.25 m from Crick, 3.6 m wide. Shared footprint, warning, ground strip and debris agree. No extra charge scaling. The physical bell still strikes at the end of its authored arc.
- Low palm grip and tab pose, can-facing inset before and after the sip, folded metal compressing to 25% height. Compared Mog01 frames 201 and 274 against Grip01 253 and 326–328. Claw and lettering visible, folded rim visible above fist. Right cuff can still intersect the pauldron near the tab pose. Divine halo crosses the shoulder silhouette at some angles.
- Blender passed 14,168 segment checks across 31 actions. Eight cuts passed 648 sampled clearance poses. Champion verify passed 57 checks and isolated compile. Frontend 352 PASS including guest replication and Q boundaries.
- Muted offline Unity worker passed verify, smoke and Play visual checklist with zero review flags. Inspected alternating cuts, 7.2 m Q launch (400 → 545 damage), moving E and all four Divine contacts plus Divine Q. Mace head stationary at ages 32 and 35 on confirmed hits, moving by age 40. Both misses already moved by age 35. Live Relay and speaker output untested. Restored live Unity application audio and left system volume unchanged.
- [Review](../../Previews/Blocking/Crick/Grip/Crick.mp4) uses 354 Unity frames at 30 fps with cue-based offline mix. See adjacent Contacts.txt, Take.txt, Play.txt and Blender notes. Reproduce via Docs/Tools/README.md.

## 2026-12-19 · March and Divine Mog drop

Root owned the isolated Unity 2022.3.62f3 worker through Docs/Tools/README.md. The previous Grip01 and user recording are the visual baselines. See [Divine Mog](../../Previews/Blocking/Crick/Drop/DivineMog.mp4), [movement](../../Previews/Blocking/Crick/Drop/Movement.mp4), [all eight portrait angles](../../Previews/Blocking/Crick/Drop/Portraits.png) and the accompanying authoring notes.

### Rules

- One confirmed strike grants 22 Mog per auto or 30 per Q once per cast. Three successive strikes start a 4.5 m, four-second aura with eight 18-damage pulses. Stacks expire after four idle seconds. The aura costs at most 16 Mog, does not double-drain C and allows 90 ticks to activate C on reaching 100. The fifth consecutive auto reached full in practice.
- Either horizontal auto buffers Q during its arc and cancels recovery into the final 16 ticks of Q. An unchained Q retains its aim and charge. Both reach 8 m. E spends all stored Mog on an equal base shield, boosts attack cadence for six seconds and allows one-handed attacks while drinking. E at zero offers no shield. E during C cashes out the stance.
- C preserves the attack clock and movement. Empowerment starts immediately. The 20-second duration includes the portrait. After eight kicks and the one-second transformation, the next three confirmed auto or Q casts progressively crush and eject the can. Misses, blocks and passive damage do not count. State uses unused Warden snapshot bits. A guest-side inherited combo bit initially delayed the crush by 32 ticks, corrected and covered by all three replication checks.
- 367 frontend PASS lines, 57 champion checks, isolated C# compile, 31 Blender actions and 14,168 segment checks. Separate offline worker Play captures and [rules trace](../../Previews/Blocking/Crick/Drop/Rules.txt). Live Relay and end-device playback untested.

### Presentation and audit

Blender source under Authoring/Source/kaiser includes revised gait, cuts, crouched guard, CrownMarch, MogReliquary, UltraCrown and CanBurst. The 31-frame impact geometry is a baked point cache. Unity samples the artwork, uses URP response on the enamel and drives detachment, lighting and timing. Existing weapon trails and shoulder effects still use runtime drawing. The supplied MP3 excerpt begins at 11.041 s. First kick at 2.2 s after C, then seven more at 145 BPM. The player hears the music locally. Can impacts have a spatial kick. The review MP4 is a cue-based offline mix with all eleven transients checked in the encoded track.

Three independent reviews of March01 identified a disappearing rear arc and excess glow. Raising the crown alone did not solve the issue. Drop02 showed deformed shards and obstructed portrait cuts 4 and 5. Isolated the billboard offset from solid art, provided explicit UV1, moved those two shots and reduced shoulder fog. All three reviewers accepted the revised Drop03 aura. The first worker refresh retained stale assemblies, so we restarted the isolated worker and verified timestamps. Fixed a destroyed inset camera reference on shutdown.

Remaining flags include momentary white-out over the bell at Q contact, some mist softening the head silhouette during the low hold, possible cuff overlap and the cosmetic spent can using a local ground plane. Orbit captures omit the normal OnGUI layer, so final guard UI, pips, cross-resolution HUD overlap, slopes and busy team fights need live visual review. No user scene, system volume or live Play state changed.

Final Drop03 and Follow01, 342 and 232 frames at 30 fps. Reviewed the portrait sheet, can attach, impacts and ejection, E with three overlapping autos, F stance and transition from walking to sprint. Offline review mix peaks measured 0.949 and 0.871 after lowering the second reel gain to avoid clipping. Unity verify and smoke passed. Play and Edit checklists both review=0. Final worker log clear of C# errors, shader errors and exceptions. Worker closed, live Unity session untouched.
## 19 December · Ascension, movement and attack handoff

Root owned the isolated Unity worker per Docs/Tools/README.md. See Docs/Previews/Blocking/Crick/Ascension for MP4s, frame logs, Rules.txt, visual checklist and Blender evidence. Reviewed the recorded feedback, previous front door baseline and matched Drop inputs. No live editor or Relay test.

- Rebuilt Fault and DivineQ in Blender with rear travel before release. Chained Q enters at 34, leaving 32 ticks to impact versus 66 from rest. Late clicks blend the previous carry into the next alternating attack. Included the chain flag and independent X/Ctrl crouch in replication. Extended strides, deeper crouch and stronger knee lifts use 14 authored actions. Match camera starts at 12 m.
- E shields at four per Mog percentage point up to 400 base. Empty meter still yields zero. Early attacks buffer through 24 ticks of pickup and toss the can without deleting the shield. Stun clears the sip. Successful autos and Q refresh four seconds of aura without resetting pulse cadence.
- Kick eight fills the gold rails and triggers the authored wing fan, halo and flare. Removed jaw change. Kept music, portrait cuts and three successive can hits. See Payoff.md and StrideNew.md for mesh and motion checks.
- Verified 57 checks and standalone compile, 386 PASS lines in RevisionChecks, 31 actions and 14168 segment checks, Blender normal and divine checks. Muted Unity Play and Edit hero reports review=0, smoke passed. Reviewed Ascension frames 52, 195 and 205, E toss, crouch and both jumps. Movement edit ends before a tree occludes the orbit. These two captures precede the late click blend correction. Repeated with the updated worker for Clicks, four hits then standalone Q contact at 192. Capture resumed from paused simulation tick 141 after a file read collision. Bridge retries the same reply. Reviewed 16–57, 99–135 and 165–197 samples. Decoded offline audio peaks .949, .564, .513 respectively. End-device playback and live network feel remain untested.

### E portrait after an early auto

MogInset tracks the live SipFrame until the world rig changes to an auto, then finishes on presentation time through frame 192. No change to BattleActor, combat state, timers or packets. Death clears the insert and Divine Mog takes priority. Repeated CrickAction at target Z 3.55 after Drop tick 1029 in the muted isolated worker. E at 262, hold starting 266, same orbit yaw 142 minus .21 per frame from 220, pitch 21 and distance 9.7. Compared Action13 and Sip14. All 14 logged samples to 360 matched. Previously gone at 281. Reviewed 272, 281, 297, 313, 333, 340, 346, 350 and 360. Live auto continued through the sip, crush and fade.

Docs/Previews/Blocking/Crick/Ascension/CanToss.mp4 and CanToss.txt cover the opening 104 frames of the repeated take. CrickAction.ps1 -DrinkOnly selects this section for drop_review.py. Verified 30 fps and decoded peak .564 with offline cues. Play hero review zero flags. Hidden Unity GUIStateObj warnings persist. Blender 5.3 warns about a future video strip API removal. No Relay or hardware audio test.

Worker smoke passed animation, VFX, environment, creator and sound checks. Edit hero checklist also returned zero flags.

### 19 December · Shared guard pass

See MIGRATION.md at project root and Docs/Previews/Blocking/EnemyGlint for rules, paired Unity evidence and open issues. Early F cancels mace windups, with separate steel responses for teeth, sweeps and slams. The muted Unity replay shows auto and Q interrupts.

### 20 December · Guard contact

Rebuilt Swing and Breaker on 11-Warden. Both hands stay 65–69 cm apart on the loaded strike. Removed the second wrist override on Guard. The strike now meets the animated shaft between the palms. See the root migration log and Docs/Previews/Blocking/WeaponContact for Unity evidence and remaining visual spacing limitations.

## Titan Hunt roll footing

A roll onto raised stairs should leave the Warden centered on the interpolated player body throughout tuck, recovery and interruption. Inspection found that KaiserView.LateUpdate re-posed IronMotion at jump height above world zero on every match frame. The roll then rotated this displaced mesh around the correct elevated pivot. BattleActor now passes its interpolated world position for that pose and the authoritative deck for floor effects. Standalone previews keep their existing floor plus jump. No rules or snapshots changed.

The Unity 2022.3.62f3 bundled Roslyn compiler completed the runtime assembly using the local editor response with output redirected to Library/CrickGround.dll. Scoped git diff --check passed. Integration owns the isolated Play worker and the frontend matrix. Visual verification pending there for titan-kaiser rolling uphill, crater edges and interruption. No exact reproduction coordinates were supplied.
