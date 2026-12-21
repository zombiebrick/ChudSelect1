# Ben Burgerbuns · burger · 2026-12-16

## Native prototype

BenController runs at 60 Hz with explicit world-space input. It has no Unity dependencies. BenView poses the supplied photo model, plays audio, switches the costume during R and draws projectiles, markers and impacts. No shared scene, setting, reference file or common script was changed.

The baseline is PortReference/Reference/app/src/combat.js (KITS.burger, readInput, attack, cast, stepHero, hit, stepShot, stepZone and step). See aim.js for body heights. The isolated Battle fixture follows comboTest.mjs. The listed source tests use Ben mainly as opponent. New traces exercise Ben directly.

| Action | Baseline before mitigation |
| --- | --- |
| Scroll Wheel | 28, then 83 on every sixth shot with 24% slow for 0.62 s |
| Burger Toss | Three 93 splashes at angles −0.184, 0 and 0.184 radians. Radius 3.05, 36% slow for 1.35 s |
| Chud Attack | Four 137 stomps at 4, 8, 12 and 16 m. Radius 3, launch for 0.43 s on eligible targets |
| Gem Alarm | 23 at 6, 7.5 and 9 m around current position. Refresh a 2.6 s owner mark. Sauce consumes it before damage, then shatters for 62 primary and 34 nearby with 29% slow. Four seconds of faster movement and fire |
| SPACEGLIDER | Seven seconds at 1.55× speed and 15 Hz or 20 Hz with C. Shots retain 76% damage through each victim and stop at four or a structure |

Duel hits round individually after the 0.74 champion modifier. Sandbox removes that modifier, cast lock and ability cooldowns. Integer durations include the extra tick observed in Battle at some floating-point expiry boundaries.

## Training handoff

Use namespace ChudSelect.Champions.Ben. Create one BenController per owner with a unique ID and the current shared world tick. Add BenView to a dedicated empty unit-scale root. Example host loop for one Ben follows.

```csharp
// Once per world tick, before any actors act
foreach (BenTarget enemy in enemies) enemy.Advance();
// Once per Ben
var input = new BenInput {
    Move = new System.Numerics.Vector2(moveX, moveZ),
    Aim = new System.Numerics.Vector2(aimX, aimZ),
    Slope = slope, Cast = pressedSkill, Attack = heldAttack,
    Jump = jumpEdge, Sprint = heldSprint, Duck = heldDuck
};
ben.Step(input, enemies);
view.Present(ben, enemies);
```

Use Skill.None between tap edges, then Skill.Q, E, C or R. Button values are not zero-based slot indices. Cooldowns are in Q/E/C/R order. Pass only enemies in stable order with unique Id, current position, height, Y and radius. Keep instances across steps for marks and timers. Use NonChampion for minions. Set Immune for locked or invincible units. Feed AirTicks into attack interruption and stun, Slow into movement, and reflect Hp to the host. Set Disabled, Dead and Rooted from the host. Events last one tick and damage cues have positive Damage. Present consumes each tick once. Render each authoritative step even during catch-up to retain cues. A fresh view and controller are appropriate on match reset.

This is a standalone flat-floor slice. Host work remains for map and unit collision, damage mediation across champions, incoming CC, death and respawn policy, team filters, perks, tower protection, destructibles, item effects, networking and HUD. Resolve shots and zones globally when combining multiple actors. Independent controller calls currently resolve their own effects in call order. The target row in ChampionStatuses currently depends on RatCombat. BenSignals keeps gem, slow and airborne visuals local pending a common status interface.

## Art and sound

Source/Ben.blend under Authoring/Champions/burger is editable. build.py seeds it from burgerPhoto.glb only if absent. It stages the model and face, renders both outfits, then checks hierarchy, head height, vertex paint and face UVs after FBX reimport. Preserve named pivots and Unity GUIDs. Run from project root.

```powershell
$env:BLENDER_USER_RESOURCES=(Resolve-Path Authoring/Champions/burger/Build).Path
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 -P Authoring/Champions/burger/build.py
# Inspect Build/Preview.png and Build/Glide.png before repeating with -- --publish
node Authoring/Champions/burger/audio.cjs
./Authoring/Champions/burger/check.ps1
```

BenView uses the shared ChudSelect/Coat shader and RatAudio effects. Keep that shader in the player build. Original mod, mod2 and rush1–3 from calls.json were decoded as mono 24 kHz PCM. Poses are procedural, inspired by grill.js, with original split mesh pivots. The bell, trails, warning circles and impact shards share one dynamic mesh. The source clips.js screen overlays, exact fx.js mixes, full foot planting and animation polish remain open.

## Verification

* Blender 5.3.1 passed the 31-object round trip and both Cycles renders were visually inspected. [Base](../../../Authoring/Champions/burger/Build/Preview.png) and [alternate outfit pose](../../../Authoring/Champions/burger/Build/Glide.png) are Blender previews.
* check.ps1 passed seven tick-by-tick damage comparisons against read-only Node Battle and four cooldown and buff lifetime comparisons. Additional Mono assertions cover piercing cap and attenuation, owner isolation, lethal shatter, expiry, movement, moving bells, buffering and nonfinite input.
* Isolated C# library compilation passed against Unity 2022.3.62f3 managed assemblies. No Unity editor refresh, console inspection or Play mode verification was performed here. Coordination owns those steps. Check imported mesh names and scale, shader availability, face UVs, rear and front orientation, grip and foot contact in motion, C bell alignment, telegraphs, audio balance and sustained C+R frame cost. Verify visibility and timing from the training camera before signoff.

## Tailored Ben · 2026-12-17

Editable checkpoints live in `Authoring/Source/burger`. Start new edits from **Ben_07_Weights.blend**. 01 archives the supplied photo model conversion, 02 adds the constructed skin, 03 adds motion, 04 adjusts fit, 05 refines the shoulders and adds the second idle, 06 fills the nape and tapers the waistband, and 07 refines joint and coat weights. The earlier Ben.blend, Ben.fbx and Face.png are preserved.

The old 31-object pivot model remains the source for the photo face and UVs, the original curl silhouette, hoodie and chest ornament, coat and hat, shoes, pocket details and Vintage. The new character has a 22-bone rig shared by two skinned objects. Each includes its own outfit, head and gun. Treat is a separate throwable prop. Garments and accessories have separate surface islands within each skin. Continuous trouser rings run from the ankles through a shared crotch seam to the waist. The sleeve loops follow each arm through the elbow to the cuff. Finger curls are modelled in the grip pose and follow the wrist. The face remains photo textured without facial animation.

The first rear render exposed bare scalp between curls and cargo cloth crossing the hoodie hem. The final pass adds 175 tapered locks and narrows the hidden waistband. Earlier comparisons also led to lowering the shoulder line and moving the coat pockets down. Twill.png is a repeating cloth tile multiplied with vertex colour. The other two slots use plain vertex paint and the supplied face map.

### Reproduce

Run from the project root. The generator writes only absent checkpoint names and regenerates preview PNGs. Use inspect_export.py directly on a saved Blender file for manual edits. Run Blender commands sequentially.

```powershell
$blender='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$tools='Authoring/Champions/burger'
$env:BLENDER_USER_RESOURCES=(Resolve-Path "$tools/Build").Path
& $blender -b --factory-startup --disable-autoexec -t 2 Authoring/Source/burger/Ben_01_Archive.blend --python-exit-code 1 -P "$tools/tailor.py"
& $blender -b --factory-startup --disable-autoexec -t 2 Authoring/Source/burger/Ben_07_Weights.blend --python-exit-code 1 -P "$tools/inspect_export.py"
& $blender -b --factory-startup --disable-autoexec -t 2 Authoring/Source/burger/Ben_07_Weights.blend --python-exit-code 1 -P "$tools/pose_check.py"
# Review Build/Tailored.json and Previews before repeating the second command with -- --publish
./Authoring/Champions/burger/check.ps1
```

[Hoodie](Previews/Everyday.png) · [SPACEGLIDER](Previews/Glider.png) · [Portrait](Previews/Portrait.png) · [Rear](Previews/Back.png) · [Hoodie comparison](Previews/CompareEveryday.png) · [Coat comparison](Previews/CompareGlider.png). Original on the left and rebuilt skin on the right in each rest comparison.



### Verification and integration

* Blender 5.3.1, two threads. Rendered and inspected the comparisons, beauty views and [toss and crouch check](Previews/PoseCheck.png). Beauty views and rest comparisons show 06. PoseCheck shows the last weight pass on 07. The pose check places the lower ankle at its original height after crouching. The generated checkpoints loaded successfully despite a sandbox warning about Blender's external thumbnail cache.
* The exported Tailored.fbx passed clean Blender reimport. BenEveryday has 90,421 vertices including 5,934 with blended weights. BenGlider has 25,324 including 3,515 blended. All weights sum to one within 0.00000005. Bone hierarchy, UV and paint presence, material order and vertex counts passed. BEN_Idle and BEN_GliderIdle run for 180 intervals at 30 fps with breathing, glances, nod, grip adjustment and a distinct left arm gesture. Both showed 14 moving bone transforms, identical endpoint matrices and zero measured root or foot drift at six-frame intervals.
* deformation.py compared imported mesh edges longer than 3 mm with their rest lengths. Peak stretch across the two skins fell from 3.34× to 1.73× for stride, 2.12× to 1.80× for toss and 2.39× to 2.28× for crouch after redistributing weights at the inner thigh, coat hem and elbow. These are isolated pose checks. The rear coat hem remains the largest outlier. Review in motion for clipping.
* Published Ben/Tailored and Ben/Twill. BenView switches skinned renderers, maps Twill, BenPaint and BenFaceSkin in order, samples the idle clips by suffix on the existing simulation clock, and blends into the procedural gameplay poses. The grounded crouch adjustment affects the displayed model only. The reference gameplay suite and isolated Unity assembly compilation passed again.
* No editor control or Unity runtime verification in this chat. Integration should refresh, confirm Generic clip import, slot order, face and twill appearance, shader inclusion, culling, animation blending, crouch and gait contacts, throw socket, outfit changes and frame cost. Shared HeroStage still loads Ben/Ben and expects the old separate rigid parts. Keep that resource until the integration chat adapts the stage. No change to shared scenes, code or other champions.


### Shared guard review · 19 December 2026

Checked the raised forearms, Chomp catch and recovery. From behind the lift reads less clearly than it does from the side. See [arena footage](../../Previews/Blocking/Arena/Guard.mp4), [defenders](../../Previews/Blocking/Arena/Defenders.png), [Play](../../Previews/Blocking/Arena/Play.txt) and [Edit](../../Previews/Blocking/Arena/Edit.txt). Solo bridge captures, normal forms only. See the [integration log](../../../MIGRATION.md) for coverage and outstanding multiplayer checks.

### Shared combat art pass

Exported bell and crystal signals with textured accents. See [source, Blender studies and checks](../kaiser/CrickVFX.md#textured-combat-art-revision). Standalone compilation passed. Muted Unity review remains with the integration owner.

### Ben rework plan • 20 December
Normal frontend currently skips burger. In solo training, ARAM and Hunt, R at tick 1 should give seven seconds of 1.55× travel and aimed piercing fire every four ticks, three with C. Preserve shared guard, roll, attack edges and existing Unity base tuning. Check snapshot, reset, HUD and gallery. Compare Everyday 14° frame 40 and Glider −23° frame 146 against Previews. Watch for flat fringe, distorted smile and indistinct gun at gameplay scale. The integration worker is occupied. No takeover.

### Ability revision plan
Replace shared E dash with 18.75 s Maximum Chud. Cue the supplied track locally, lean into the reference pose and make every third round heavy. Preserve the neutral and smiling PNG outside E. C locks the ground under a forward target up to 12 m away, warns for 42 ticks, then strikes once. Keep C shield and R synergy. Check movement after lock, impact, guests, overlapping Q/R and reset. Compare Motion11 at E/C and repeat. For both ranged picks, taper direct boss damage beyond 5 m from contact, reaching 35% by 15 m, without changing training, PvP, close shots or other picks.

### Passive plan
Burger Bulk is Ben-only in every mode. Run into two personal pickups, check armor stacks and respawns and verify both peers. Strike Ben through shield then fat then HP. Check the gaunt, neutral and large bodies, costume changes, revival and fresh starts. Same training spawn and 151 degree orbit as Motion11.

## 2026-12-20 · Ben playable and Burger Bulk

Ben is selectable under the existing burger ID in training, ARAM and Titan. Kacper remains locked. The shared battle is authoritative. The standalone BenController.Step still describes the old HTML kit for trace comparisons. Live presentation follows the shared battle via Mirror.

* Run through either personal floating burger. It flies into Ben's mouth with a bite cue and NOM sticker. Each grants 65 fat, capped at 390. They respawn in five seconds, relocate beyond 16 m and check ground, walls and floor. Personal positions, meals and armor replicate. Temporary shield goes before fat, excess goes to HP. Health below 80% progressively narrows an unarmored Ben. Both meshes use smooth Feast and Hungry weights. Hitbox and speed stay unchanged. The HUD shows armor and the next heavy round.
* Tommy fires on the move with two-handed kick, casings and a heavy sixth. Q fans burgers in the shared cone. E Maximum Chud lasts 18.75 s and makes every third shot heavy. The local track, animated keyboard GIF, snow, Chud mask and headlines follow the timer. Original neutral and smile PNGs remain intact.
* C marks the closest forward contact within 12 m or ground 8 m ahead. It grants 205 shield and drops a bronze bell 42 ticks later. Ring, ground warning, gems and transparent live Ben pulling a bell accompany the hit. The supplied doorbell GIF informed the performance. R switches to the coat and grants 55% speed for 7 s. Hold attack for 15 shots/s piercing up to four targets. C boosts this to 20/s for its four-second buff. Shared hits resolve immediately, unlike the HTML projectile simulation.
* Direct Ben and Kacper Titan hits taper from full existing damage at 5 m to 35% at 15 m from contact. Standard hunts measure the struck arm. Melee, PvP and damage over time keep their rules. Balance values await human playtesting.

### Production and evidence

Authoring/Champions/burger scripts spaceglider.py, motion.py, bulk.py and inspect_export.py take the weighted 07 source through 08, 10 and 11. Ben_09_Motion is an intermediate. Editable final source is Authoring/Source/burger/Ben_11_Bulk.blend. Reimport verified 63,881 everyday vertices, 28,888 coat vertices, two shape keys each, 16 clips, hierarchy, weights, material slots and both idle seams. See Build/Tailored.json. The shared roll supplements locomotion, jumps, landings, recoil, toss, alarm, pull, Chud and launch. Some coat stretching remains at extreme poses.

* Native and reference checks passed seven Battle damage and four timer traces plus assertions and Unity reference compilation. Frontend Check.ps1 passed 1,332 checks including offline guest snapshots, armor overflow and timed casts. Duels.ps1 completed as a Sloan/Crick regression only. Local logs are Library/BenNative.log, BenFrontend.log and BenDuels.log.
* AramReview was the sole isolated Unity 2022.3.62f3 worker. Change Review passed 682 checks each in Edit and Play across five roster entries and three modes. See Review/Edit.txt and Play.txt. The saved Build Settings order warning remains. Use Build Windows frontend. Visual checklist review=0 in Edit and Play, see Review/EditVisual.txt and Checklist.txt. No script, shader or exception errors found in the final worker log. Worker shut down. No user scene or live Play intervention.
* Same Review.ps1 training sequence in local Previews/Before09 and Motion09–11 exposed duplicate portraits, frozen cast sampling and missing shader UVs. Rechecked after fixes. Encore01–02 checked E/C/R overlap and face restoration. Review/Showtime.mp4 shows the HUD before Bulk, 120 frames at 12 fps with submitted music and bell mixed back offline because the worker is muted. Review/Motion.mp4 is silent, 305 frames at 30 fps on the final model.
* Bulk.ps1 replayed the same walk in Previews/Bulk01 and Bulk02. Verified 0 to 65 fat on a real pickup. Corrected sideways buns, enlarged and verified upright. The editor-only bulk action then staged 390 armor and 5% HP separately. Inspected Review/Normal.png, Feast.png, Hungry.png, FullCoat.png and LeanCoat.png plus local profile and firing frames. No gross gun separation. Staged extremes do not establish live damage pacing.
* Still open are human controls, live simultaneous guest visuals, private Relay, sound mix, target GPU and overdraw, standalone build and long-session balance. No GPU conclusions from paused stepping. The live editor was left to its normal auto-refresh.

### 2026-12-20 · Ben handling and legibility

Ben-only change. BeforeHandling reproduction in training at yaw 0, pitch 10, after 32 settling ticks and 24 ticks moving right, put the reticle on Ben's shoulder. Follow smoothing compounded actor interpolation. Keep height damping but take horizontal camera position from the displayed actor. Use a 1.19 m lateral shoulder with high-angle fade, preserve the chosen wheel boom, and hold RMB to ease to 61% distance with a 3 m floor. Aim converges at 12 m for normal pitches without target selection. The bridge ads command tests presentation separately from mouse input. Other heroes retain the default orbit. Hero now faces the camera heading while strafing. Per-pose travel is spread across pending ticks.

Ran motion.py on Ben_11_Bulk.blend with -- --handling --quick, then inspect_export.py on Ben_12_Handling.blend. Inspected HandlingSideRun, HandlingSideStep and HandlingFire renders before publishing. Source and FBX round trip verified with both body shapes and 18 clips. Walk and sprint have adjusted knee flex and arm travel. SideStep and SideRun blend by direction and reverse from distance. Fire and Sixth recoil peak earlier, the hands stay up between shots, and the feet retain locomotion. Three dry reports and one heavy sample from tommy.cjs replace overlapping packet, snap, pop and turn sounds. Quieter rapid fire and a separate soft contact remain. Stronger muzzle and heavy tracer. No change to damage or fire intervals.

E has its own third-shot meter and ready state. C shows shield amount, buff seconds, +25% movement, +15% shot damage, R fire boost and the delayed area stun. Cyan facets clear with shield HP independently of the speed ring.

* Offline AramReview only. Handling.ps1 repeated BeforeHandling inputs in Handling03 then held ads for 30 ticks and released for 24. Verified 312 ticks. Discard Handling01 and Handling02 because requests overlapped during a compile retry. The initial editor-only test referenced private combo state, now replaced by ShotsToHeavy. Final visual reports review=0. Final log tail clean. Shut down worker, left user session to auto-refresh.
* Review/Handling contains reduced game-camera Before, Right, Aim and Slam captures. Inspected both strafe directions, brake, zoom, front grip, shield and impact. Film.ps1 -Handling and film.py -- --handling Library/BenStrafe01 captured 156 frames at 30 fps. Strafe.mp4 has no HUD or sound. Auditioned TommyPreview.wav from the authored samples at normal and boosted Chud cadence outside Unity. It excludes room mix and gameplay sounds.
* Frontend Check.ps1 1,335 PASS. Native seven damage and four timer traces passed with Unity reference compile. Standalone compile warns that Aiming and Shield are unassigned because BattleActor is outside that harness. Unity Change Review 685 PASS each Edit and Play including boom, pivot, convergence and heavy interval. Existing saved Build Settings warning unchanged. Visual checks include all four WAVs. See Review/Handling reports and Library/HandlingFinal.log, HandlingNative.log and Ben12.log.
* Manual mouse and wheel interaction, extreme obstruction, guest rendering, live audio mix, hardware performance, ARAM and Titan visual playthrough and a player build remain unverified. Scripted world headings bypass the live mouse path. Camera maths and host simulation checks do not certify those experiences.

#### Ben-only locomotion and food gesture authoring

Blender 5.3.1 on Ben_12_Handling with Authoring/Champions/burger/stride.py -- --preview --quick generated editable Ben_14_Stride. Compared the supplied running and cowboy walk GIF timing against previous poses. Rebuilt 16 directional cycles, takeoff and landing. Armature-space leg IK uses forward knee poles and a distance-driven contact segment. BenView supplies travel and height. Verified matching first/last rotations in all 16 loops. Iteration two widened the lead reach, added trailing heel delay and strengthened counter-swing and the over-shoulder sprint glance. Blender evidence in local Previews/StrideFirst and Previews/Stride*.png. Isolated pose renders do not apply runtime height correction.

Authoring/Champions/burger/eat.py adds BEN_Eat to the selected source and saves Ben_17_Eat. Reviewed local Previews/Eat7,14,16,20,26,42.png with temporary burger placement. First IK check worst hand residual 0.00000053 m. Audited animation deltas with Library/StrideAudit.py. Changed the palm solve to reduce release twist from 108 to 40 degrees peak per sampled frame on a scratch bake. Mouth and final food positioning, final mesh integration, Unity verification, player controls and performance owned by root integration. No worker access or Assets changes by gait author.

### 2026-12-20 · Movement, garment seams and the burger performance

Used the two supplied GIFs for the long heel-leading cowboy walk and exaggerated high-knee sprint with a backward glance. Parallel Blender and effects authors worked on distinct sources. Integration owned the single isolated AramReview worker. See Authoring/Champions/burger/README.md for the exact source chain. Ben_18_Supper.blend is the final editable model. The original PNG, weapon mount, hero ID and shared match rules remain.

* Replaced translation-driven side twists with 16 synchronized directional locomotion clips, jump, landing, and four brake poses. A distance clock drives stride. Stops pick a pose from velocity and add a 29-tick visual skid, shoe marks, dust, grit and a squeak. The authoritative stop and collider are unchanged. The camera now retains shared follow damping on all axes except when more than .28 m of lateral lag would obstruct aim. Ben retains shoulder framing, mid-range convergence and RMB zoom.
* Both skins now have real armholes joined to the sleeves and a joined trouser waist. Verified continuous cuff-to-ankle geometry on 7,799 everyday and 4,763 coat vertices. Hair, facial surfaces, shoes, props and details retain their own geometry. The independent FBX reimport verified all 33 takes, four shapes per skin, 64,419 everyday and 29,654 coat vertices, slots and bone hierarchy. Review/Supper/Ben18.json records stress cases. Extreme poses still stretch individual edges.
* Replaced Treat with a 5,704-vertex layered burger. Pickup plays a new 1.65-second hand lift, inhale, chomp, three chews and swallow. Inhale and Stuffed drive teeth, tongue, jaw and cheek shapes independently of body weight. A top-right close-up and crumbs accompany the new Devour cue. Firing overrides the arm pose and a simultaneous bell gets inset priority. Heavy, ordinary and piercing rounds have separate tracer treatment with frozen origins, casing ejection and flares. Local confirmed player hits add impact sparks.
* Blender review included StrideFirst versus Stride, Brake01 versus Brake, FeastProp, Eat and CheckHalf under local Previews. Repeated Supper.ps1 on the same 0.8/0.6 walk in BeforeMeal and Meal01–04. Meal01 exposed a missing world burger and open portrait. Meal02 corrected scale, inset composition and portrait reset. Meal03 included additional crouch, jump, full, empty, coat and glide checks. In SupperFilm01 the face obscured the chews, 02 exposed nose clipping and 03 exposed dark partial-mouth lighting. Changed the rest geometry and drew the face back on opening. Checked the fourth recording across the bite, three cheek cycles and recovery.
* Review/Supper contains the final movie, comparison stills and reports. SupperFilm04 was captured in actual isolated training at 30 fps with an editor orbit and without OnGUI. The worker is muted. The edit places the same Devour, Skid and Tommy samples at their cue times. HUD stills come from the separate gameplay-camera pass. The film contains no simulated hit UI.
* Native assertions, seven damage and four timer comparisons and Unity reference compile passed. The standalone view harness warns about Aiming and Shield since it omits BattleActor. Frontend Check.ps1 passed 1,335 checks. Change Review passed 685 checks in both Edit and Play, including all directional clip names and the Eat take in Unity. Visual checklist review=0. Saved build scene order warning retained. The changes are Ben-specific across all modes. The gameplay layer is tested across modes. Visual evidence is from offline training. Physical mouse, hardware audio mix, live guests and Relay, game-camera playthroughs in ARAM and Titan, GPU performance and Windows build remain unverified. Main editor left to normal refresh to protect the live session.

### 2026-12-20 · Shared camera and mouth reset

The previous Ben-only pivot clamp, fixed shoulder, forced camera-facing pose and added yaw were still different from the common orbit. Removed those overrides. Training and ARAM use the same spring and shoulder path as other champions. Titan uses its normal shared shoulder and obstruction sweep. All roster entries share a smooth reticle clearance limit in ChampionOrbit.FreeLook.FollowView. Ben keeps right mouse zoom and the stored wheel setting. Other heroes retain their existing special moves and cinematic views.

BenEncore.Portrait previously cleared the mouth before sampling the imported E/C pose. Sampling could put the jaw back to full weight. Clear the jaw and cheeks after sampling. Only actual food consumption drives those shapes. The original photographic and Chud expressions stay available.

* CameraMatch.ps1 and CompareCamera.ps1 in Authoring/Champions/burger ran in the isolated offline worker. The 236 ticks cover settling, right, left, reversal, braking, pan to 55 degrees and return. Local Previews/CamBefore and CrabBefore diverged by up to 0.487408 m despite matching actor travel. CamAfter and CrabAfter matched every sampled XYZ, yaw, pitch and FOV value. ratMatch, pickleMatch and kaiserMatch matched yaw, pitch and FOV, with different travel distances and hero-specific movement. The camera CSVs compare equal inputs, not normalized speed. Ben zoom changed measured boom from 7.619 to 4.689 m and returned to 7.618 m. See Review/Camera/Comparison.csv and actor logs.
* Inspected gameplay HUD after right and left, aim, E, C during E, and a fresh pickup. Both spell portraits now have a closed mouth. The pickup still has a fully expanded jaw. See Review/Camera. The bridge supplies world movement and yaw directly, so physical mouse, live facing transitions, obstruction extremes, ARAM and boss visuals need manual review.
* Frontend Check.ps1 passed 1,335 checks. Change Review passed 700 in Edit and 700 in Play with the existing saved scene order flag. Both visual checklists reported review=0. No shader or compiler errors. One unrelated MissingReferenceException occurred during Kacper portrait disposal on worker teardown at KacperRig.cs:79, outside Ben's camera and mouth changes. Worker shut down. Live editor left to auto-refresh.

### 2026-12-20 · Crosshair, sprint, Doorbell and Burger Boke

* I owned the isolated AramReview worker. Original BeforeAim and final FinalAim used Authoring/Champions/burger/Aim.ps1 with a target 1 m right and 8 m ahead. The old horizontal cone dealt 83 at each pitch, 332 total. At 36°, −18°, 82° then 4° the new cumulative results were 0, 0, 0, 83. Boke.ps1 added a side miss, right-click zoom, side-on downward tracer, full-bulk run to crouch, release and exhaustion. Inspected the HUD and orbit frames. See Review/Aim, full local Previews/FinalAim and Previews/BeforeAim. Final run lasted 1463 ticks.
* Shared orbit accepts 84° down with shoulder clearance. The player sends pitch and projected camera offsets. The host resolves the finite ray and returns a fixed world endpoint for Ben and crab. Ordinary bullets stop at the nearest hostile, Spaceglider pierces up to four with structures stopping fire. No hit ribbon to a guessed victim. Actor volumes are cylinders, not triangle or scenery collision. Titan tests now explicitly aim down onto the climbable arm and up at the moving plunge. Bell targeting remains a separate spell. Both peers need this build for 15-byte gunner input. The 87-byte snapshot retains active rolls and packs cooldown alongside nonrolling endpoints.
* Q Burger Boke consumes 13 bulk every 6 ticks then up to 2% max HP per pulse to a 50% floor. Damage scales with the last partial payment. 9 m, 42° cone, 27 base magic damage, .32 s slow, 3.5 s cooldown on release. No automatic restart. Sauce, tumbling food, HUD cost and procedural audio follow the channel. Released at 299/390 without further spending. Standalone HTML comparison still models the historical toss. The enlarged food mouth remains pickup-only.
* Ben_19_Lean.blend exported and verified via inspect_export.py after reviewing lean renders. Four loops, forward pitch 21–26°, 33 takes. Both outfit meshes retain four shape keys. Crouch clears the false skid and makes room at knees and waist. C plays 64 frames of e55 with Ben's rendered head over 180 ticks. Doorbell now has 12 mip levels. Original PNG face retained.
* Authoring/Frontend/Check.ps1 passed 1358 including guest rolls, vertical miss, endpoint, release and sustained channel across three modes. GameCoverage Edit and Play passed 718 each including gated cases. Hero checklist review=0 in both. Existing saved build order review remains. Native check passed seven damage and four timer traces plus assembly reference compile, with expected standalone unassigned Deck, Aiming and Shield warnings. Reports in Review/Aim. No live Relay, audio listening, gallery playback, alternate skin motion or human PvP test. Worker closed, user editor left to normal refresh. No scene or build order edits.

### 2026-12-21 · Banquet, Chud bolts and scoped fire

* Reviewed the supplied clip for the existing side silhouette around 21s. Ran Authoring/Champions/burger/ChudScope.ps1 in isolated burger practice at 12 m and 2° pitch before and after. Inspected BeforeScope, TryScope and Scope under Previews. Review/Scope contains comparison stills, the Blender audit and reports. I owned AramReview for this pass and shut it down. Main editor left to normal refresh.
* Each burger heals 65 if wounded. The meal that tops up HP gives no bulk. Subsequent burgers add 65 to a layer capped at current MaxHp, including health upgrades. Q can restart immediately after release and still stops spending health at 50%. New snapshot fields retain the six-bit meal counter, 15 bits of bulk, E timer, bolt and missile state. Burger uses bit 16 of the input buttons for scope. Keep peers on matching builds.
* Reworked both authored Feast keys in Ben_20_Banquet.blend via banquet.py. Re-exported the validated FBX with inspect_export.py. Peak torso width targets roughly twice the previous maximum, not uniform character scaling. First pass was pointed at the waist. Revised taper and moving both shoulders forward restored gun clearance. Maximum still has exaggerated sleeve and waist folds and some overlap in deep bends. Adjusted the body collision radius with fullness. Reviewed hoodie idle, crouch and shots in Unity and both skins in Blender. Coat motion in Unity was not individually checked.
* E lasts 18.75 s, 12 ticks between Tommy shots instead of 18. Every third fires a blue bolt for 220 base damage or 83 during R. R cadence becomes 20/s with E, 30/s with C and E. Hold RMB and fire to send a 32 m single-target missile, 560 base or 740 on E's third shot. Hip fire, R and C cannot skip 2.4 s recovery. Damage uses the host crosshair ray. The spiralling projectile is visual, with no homing or additional travel delay to damage. Captures show 560 then 83, 83, 220 and a second Q at 1468 bulk after release.
* Frontend Check.ps1 passed 1545 including host/guest scope, meals above the old cap and third bolt. Change Review passed 858 Edit and 858 Play including gated rules. Saved Build Settings order review remains as before. Hero visual reports both review=0. Native reference traces and assembly compile passed with expected standalone Aiming, Deck and Shield field warnings. No live Relay, human PvP balance or audio audition. No saved scene edits.

### 2026-12-21 · Concurrent fire and scoped projectile

* Held Q pays and damages independently of Tommy and scoped fire. Layered head and spine movement on the fire pose. The host advances a 96 m/s straight projectile along the launch sight line in 60 Hz steps after actor movement. Swept contacts stop on the first eligible body, structure, floor or 32 m limit. Damage including E third-shot and C bonus is committed at launch and applied on contact. Unscoped autos retain their existing instant checks. Gun recovery remains 2.4 s.
* The host shares flight state and nose position, including a compact alternate roll record, within 87 bytes. Use matching clients. The animated projectile has a pointed cyan shell, violet wake and a procedural whistle following the nose. Normal ShotPoint display and airborne rounds use separate presentation state.
* Used Authoring/Champions/burger/Flight.ps1 in an isolated paused burger session after the other worker owner finished. Reused the opening inputs of ChudScope.ps1. Compare Review/Scope/Scope-Missile.jpg (560 already applied at tick four) with Review/Flight/Missile.jpg (0 at tick four) and Contact.jpg (560 at tick seven). Inspected all eight captures and frames.jsonl. Combined fire added 274 from two Tommy shots and four Q pulses. After moving the second scoped target sideways during flight the total stayed 834. Worker shut down and live editor untouched.
* Frontend 1552 passes including held Q and Tommy guest checks across training, ARAM and Titan. Scoped guest flight, late interception and dodge covered in training. Duels 15, Edit and Play 862 passes each, hero scans clean. Saved Build Settings order advisory retained. Native traces and reference compile passed with standalone unassigned-field warnings for arena fields. Evidence in Review/Flight. No live Relay latency, simultaneous roll playback, audio audition or human PvP balance test. A concurrent partial worker refresh initially saw an incomplete field change, resolved in the synchronized worker.
