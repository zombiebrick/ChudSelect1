# Broccosloan · pickle · 2026-12-16

## Native training prototype

All runtime classes live under Assets/ChudSelect/Champions/pickle in ChudSelect.Champions.Broccosloan. No scene, input polling, editor hooks, shared code changes or new package dependencies. PortReference/Reference/app was read only. The shared coordinator owns Unity import and play testing.

PickleCombat runs the host-side flat arena at 60 Hz using System.Numerics.Vector2 for world XZ. Ported from src/combat.js (KITS, BROC_SKILLS, hit, anger, resolveCut, broccoli, attack, cast, stepHero and stepShot). Baseline duel against unmodified enemies. Base HP 1550, radius .67, speed 10.6. Sprint ×1.37, duck ×.54, jump .72 s with 2.2 apex. Normal attacks and busy state reduce base movement ×.82. The host should validate finite commands and send button edges once per fixed tick.

| Action | Native implementation |
| --- | --- |
| Growing Edge | .48/.54/.76 s chain with 1.65 s reset, windup at 40/40/50 percent, accelerated at 50/75 rage. Raw melee 153/165/210 with 61/70/103 sweet bonuses. Blade and fault follow aim through impact. Each wave travels 30 at 54/s. The third wave shares its pierce list with melee contacts and retains 76 percent damage per penetration. |
| Q Stone Splitter | 19 × 3.3 fault, 245 at .385 s, .48 launch, 5 s cooldown |
| E Uproot | 8 radius, 155 at .20 s, pull to 2.15 and launch .28, 8 s cooldown |
| C Briar Spiral | Move 7 in .48 s, 180 at .216 s in radius 4.8, 8 s cooldown |
| R Incredible Brocclk | Spend 100 rage. 1.55 s growth, 180 in radius 7 with .42 launch, 16 s active. 650 temporary HP and 15 percent damage reduction. Shed one of six florets per 350 post-reduction damage including shield. Shrink .85 s, 25 s R cooldown on exit. |
| Claws | .62 s period, .32 windup, 215/215/320 cone, .38 third launch |
| Q Ripper Rush | Steer at 17/s for .72 s, three 135 cones, 4 s cooldown |
| E Stampede | Steer at 8/s for 2.4 s, four 100 pulses, first three pull 38 percent, final launches .42, 7 s cooldown |
| C Meteor Floret | Spend one floret immediately, 340 direct or 190 splash, 40 percent slow 1.5 s. Final projectile survives shrink. 1.8 s cooldown |
| R Earthshatter | .65 s leap, radius 9, 260 + 65 per remaining floret, .5 launch and exit |

Rage uses pre-rounding effective damage, 6 percent against champions, 2 percent against other nonstructures and 8 percent on incoming damage outside transformation. Window cap 22 per second including kill bonuses. Decay 4/s after 8 s or 10 s at full. Incoming Receive takes damage after mode multipliers. Outgoing champion damage already includes .74 and JS-style positive rounding. Never apply these twice.

## Integration contract

1. Add PickleController at runtime to a dedicated empty GameObject at the spawn with unit scale and upright facing. Destroy that object on teardown. The model, URP shaders, sound and effect pool initialize on Awake. For simulation alone create PickleCombat directly.
2. Keep a stable list of Enemy proxies with unique integer IDs, position relative to spawn, HP, radius, body height and appropriate flags. Default is a 1670 HP champion. Supply enemies only. Mark nonchampions with Champion=false. The prototype advances proxy Air and Slow timers internally. Avoid ticking the same proxy from multiple simulations.
3. Each host tick call controller.Step(command, enemies). Command.Move and Aim use world XZ, Slope is vertical rise per horizontal metre, Attack/Sprint/Duck are held, Jump and Cast are edges. Button.None is zero. State.Receive(amount) applies incoming hits. Read State.Events before the next tick clears them. Raw > 0 denotes a damage event. Use State.Shield, Rage, Florets, Giant, Shrink, Combo, Cd and AttackCd for HUD. State.Position and World(position,height) handle the spawn origin. Reflect proxy displacement and launches on the corresponding dummy.
4. Optional BindTarget(enemy, dummyTransform) reuses ChampionStatuses for one enemy's slow and airborne markers. Call DrawMarkers(camera, scale) from the host OnGUI with its scaled GUI matrix. The rig shows rage via the crest and remaining charges via pods. No HUD or camera takeover.
5. Coordinator should check editor import, shader variants, spawn, facing, camera clearance at triple size, portrait UVs, blade aim, foot contact, transformation mesh swap at .84 s, pod loss, audio level, marker placement, VFX readability and cleanup in Play mode. Record Unity results separately.

## Art and isolated checks

Authoring/Champions/pickle/build.py stages a synchronized editable Blender file and a native binary payload from broc.glb, colossus.json and calls.json. It checks 41 unique links, 547 samples at 60 Hz, mesh indices and normalized skin weights. The native reader handles rigid links, morphs, the embedded JPEG, 13 weighted joints, vertex colours and 24 kHz PCM. Source frame selection follows src/broc.js. The preview skin is evaluated in memory from weighted rest offsets following src/colossus.js. View [cut](../../../Authoring/Champions/pickle/Source/Review.png) and [giant](../../../Authoring/Champions/pickle/Source/Giant.png). The generated blend contains the rigid rig and synchronized actions. Save manual variations separately. Publishing rebuilds from supplied data and does not ingest manual blend edits.

From project root in PowerShell, stage and inspect both renders before publishing.

```powershell
$blender='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 -P Authoring/Champions/pickle/build.py
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 -P Authoring/Champions/pickle/build.py -- --publish
./Authoring/Champions/pickle/Verify.ps1
```

Blender 5.3.1 staged successfully. Inspected first-cut frame 317 and full-growth frame 93. The synchronized cut fixed an initial bind-pose preview. Skin triangle count 33,604. Lowest weighted giant vertex 0.023 m above ground. Blender reported an external thumbnail cache write failure, both project renders and editable file saved. Asset SHA-256 matched the published payload.

The supplied test inventory has no dedicated pickle suite. oracle.mjs creates isolated Battle instances from the original JS and exercises status, stepHero and stepShot. Verify.ps1 passed against the native fixed-step tests in Checks.cs. Nine matching 115-tick scenarios, tick 1 is the command. For example, held attack hit on ticks 13/43/86 for 113/122/232, fault hit on tick 25 for 181, growth on tick 95 for 133, full slam on tick 40 for 481. Moving Rush and Stampede leave a stationary target behind. Separate tests cover all four rooted stomps, three claws, third-wave attenuation and hit budget, interruption, redirected fault, rage cap and decay, shield spill, throw splash, launch and cooldown exit. Isolated Mono C# compile passed against Unity 2022.3.62f3 managed assemblies and existing shared marker dependencies.

## Remaining work

Unity editor compilation, shader compilation, Play mode, in-game audio, movement and actual rendered output remain unverified. The Blender images are source reviews. Locomotion is a procedural hip and knee pass without heel locks or terrain IK. Combat sounds use synthesized swipes and impacts plus the supplied call on growth. VFX use pooled strokes and need in-game tuning, richer debris, root tendrils and weapon trails. Profile first-spawn mesh decoding and material allocation before scaling to multiple actors. No arena collision, regeneration, death animation, respawn, forced fear movement, global status arbitration, team filtering, tower proximity rules, items, perks, sandbox overrides or network reconciliation. A shared battle adapter must own those systems and avoid double-stepping target timers. Current tests isolate kit behaviour from whole-match systems.

## Skinned forms and Rootstock · 17 December 2026

This supersedes the rigid-link presentation and old art publishing instructions. Authoring/Source/pickle holds an untouched reference checkpoint (01), remesh iterations (02–05), and the editable action libraries [Broccosloan](../../../Authoring/Source/pickle/06-Broccosloan.blend) and [Brocclk](../../../Authoring/Source/pickle/06-Brocclk.blend). Retain the earlier Briar.blend and Briar.bytes. The active Resources file is BriarForms.bytes. The old build.py still targets the legacy payload.

Each form has a single skinned character object with a continuous remeshed anatomical core. Portrait shell, leaves, removable florets, claws or sword are separate islands within that mesh. The Blender studio floor is a prop excluded from export. Named bones follow the original local channels. Shoulder and calf volume, closed leg cuffs, longitudinal fibre colour, mottling, preserved portrait UVs, joint smoothing and four-weight limits are baked. An early pass exposed hollow legs and a collision between the Portrait UV and bone names. Solid inner rings and FaceUV fixed these. The new greatsword has a bevelled slab, brass cradle, double-sided broccoli heart, raised veins, wood strands, branch guard and curled gripping digits. The URP RootstockLeaf pass reads emission from UV.y and adds pulsed light and green backlighting. The Blender material is an approximation.

| Form | Vertices | Triangles | Vertices with multiple influences | Largest exported pose error |
| --- | ---: | ---: | ---: | ---: |
| Broccosloan | 88,694 | 148,586 | 25,840 | 0.00000163 m |
| Brocclk | 100,919 | 163,802 | 47,327 | 0.00000067 m |

The rig samples four-second breathing, torso glance, wrist follow-through and pod motion at 60 Hz. The one-cycle gait is driven by travelled distance. Sole calibration translates each hip to place the support foot about 3 mm above level ground in the authored full-weight stride. No terrain solver. Additional keyed body and weapon offsets layer onto the supplied contact poses. The 547-frame timeline still drives growth, shrinking in reverse, alternating rush claws, stomps, meteor, slam, cuts and spells. Blender saves 9 base actions and 8 giant actions with fake users. Transformation playback in the game also scales Growth and exchanges visible forms at 0.84 s. The separate Blender actions use normalized form scale. The comparison and beauty views show the full crown. Live base crest size still follows rage.

For the shared effects adapter, PickleController is on the upright actor Transform. Unity +Y up, +Z forward, one metre per unit, actor pivot at the foot midpoint including jump height. World(State.Position) gives ground at the spawn plane. State.Position is XZ relative to Origin. Growth scales internally. Foot-1 and Foot1 sit under Hip-1/Knee-1 and Hip1/Knee1. FloretCaster under Fist-1 is the weapon pivot. No shared adapters or editor controls changed here.

### Rebuild and verify

Save manual changes to separate copies first. The deterministic scripts regenerate numbered files from original data and authored Python layers. Manual blend changes do not flow back into the generator. Use Blender 5.3.1 with two threads.

```powershell
$blender='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$a='Authoring/Champions/pickle'
$env:OPENBLAS_NUM_THREADS='1'
& $blender -b --factory-startup -t 2 --disable-autoexec --python-exit-code 1 -P "$a/rebuild.py"
& $blender -b --factory-startup -t 2 --disable-autoexec --python-exit-code 1 -P "$a/review_forms.py" -- --library --render
& $blender -b --factory-startup -t 2 --disable-autoexec --python-exit-code 1 -P "$a/check_actions.py"
& $blender -b --factory-startup -t 2 --disable-autoexec --python-exit-code 1 -P "$a/beauty.py"
# Inspect Authoring/Source/pickle/audit.json, action results and Previews before publishing.
Copy-Item Authoring/Source/pickle/BriarReady.bytes Assets/ChudSelect/Champions/pickle/Resources/BriarForms.bytes
./Authoring/Champions/pickle/Verify.ps1
```

Reviewed [base comparison](Previews/Broccosloan-comparison.png), [giant comparison](Previews/Brocclk-comparison.png), [heart](Previews/Heart.png), [cut](Previews/Cut.png), [stride](Previews/Stride.png), [rush](Previews/Ripper.png) and [slam](Previews/Earthshatter.png). Left is the supplied geometry, right is rebuilt. Claw and sword shots use sampled export frames without the arena or gameplay displacement.

Reopened both 06 files. All 17 actions moved, idle and stride endpoint vertex deltas rounded to 0.000000 m. Export reader checked weights, ranges, triangles, bind transforms, gait and idle loop boundaries, and compared all vertices against Blender at idle tick 20. Initial sword clipping was fixed by changing the carry pose. Minimum idle blade height over 241 samples was 0.537 m. Both full-weight foot cycles passed the sampled sole target within 0.002 m. Unity API compilation in isolation, nine JS traces, core tests and staged versus published SHA-256 passed. Blender could not write its external thumbnail cache, but the project files and renders saved.

Unity import, shader compilation, GPU weights, perceived foot slide under blending, camera clearance and performance remain for the integration chat. Check the sword in narrow passages, root orientation in gallery and training, crown at low rage, transform handoff, all six pods, footsteps, leap contact and repeated spawning. The 16.4 MB binary loads both skins per rig. Profile allocations and draw cost before multiplayer sign-off. No Unity editor, live Play mode or Windows build verification by this chat.

## Connected anatomy revision, December 17

Run Blender 5.3.1 with -b --factory-startup -t 4 --disable-autoexec --python-exit-code 1 -P Authoring/Champions/pickle/root_body.py from the project root. The builder reuses the original export format, 41-node bind and weapon. It needs the existing Portrait.jpg next to the outputs. Rebuild the new animation layer after this step. Preserve manual edits before regenerating 07 files.

The body now includes the crown, ear tips and reprojected photographic face in one welded closed surface. RootTopology.json records 89,308 reachable anatomical vertices out of 89,308, with zero boundary or non-manifold edges. The articulated weapon remains a distinct rigid section of the same skinned object. The three passes raised the brow, corrected the abdomen colour, and removed a white material seam along the edges of the face. RootAudit.json compares the staged RootBody.bytes against 07-Broccosloan.blend in the earlier idle pose. Maximum reconstruction error was 0.00000163 m. RootIteration.png is an anatomy check in that earlier pose. This stage does not include subsequent movement changes or Unity integration.

The subsequent RootSlab.png reference render replaces RootIteration.png. The blade now has a single clipped corner, a raised reinforced spine, dark jade faces and a thicker 1.005 m wide section. Ground contact at the far corner is (-0.439, 0, 2.83) in Unity socket space. The final staged mesh has 103,384 vertices including 14,076 for the weapon, with 203,099 triangles. Maximum readback error at the original idle pose is 0.00000175 m. RootBody.bytes needs the dedicated movement layer to obtain the drag pose.

### Burden motion revision, 17 December

Use Blender 5.3.1 background with -t 2 --python-exit-code 1 -P Authoring/Champions/pickle/weight.py -- --blend from project root after refreshing 07-Broccosloan.blend. The script reads the original rig rest channels from Authoring/Source/pickle/BriarForms.bytes and adds Rest, Walk, Haul, Leap, Chop1–3 and Heave as 60 Hz editable actions in 08-Burden.blend. Run inspect_weight.py with the same Blender executable for the studio renders. Publish Authoring/Source/pickle/RootMotion.bytes into the pickle Resources folder after reviewing changes. The curve script drives both exports. Manual changes to the .blend do not propagate back to the curves automatically.

The original sword carry looked folded against the torso. The final running pose leans the trunk 42 degrees, pulls the right elbow back and opens the off-hand swing. The long ground corner is at (-.439,0,2.83) in the Unity FloretCaster frame. The corner remains at .04 m within .000001 m through the full baked idle, walk and run cycles. Runtime corrects mixed-pose ground pitch. Heave impacts at frames 42, 79 and 126 of 147. Blender renders include BurdenHaul9, BurdenLeap15 and BurdenHeave34/42/79/126. Check ground and wall contact after changing the blade. No wall collision solver is baked into the animation.

### Two-hand revision

Burden clips now use 10 floats per local key (position, quaternion, scale), including a compensated chest squash and delayed crown recoil. Publish RootMotion.bytes with its matching BriarRig.cs. The off-hand targets a grip socket from Q frame 10 to 138 and 15% to 80% of every basic attack. Hip transfer, staggered steps and the wind-up turn are keyed separately from the shoulder arc. Run inspect_grip.py in Blender after baking. In the first pass the lowest foot lifted by 68 mm during pivot. Re-staggering support windows kept at least one sole reference 1 mm above ground across all 200 sampled held frames. Max palm/socket discrepancy 6.97e-7 m, measured from bind-space reference centroids. Q blade corner heights at the three impacts were .040, .972 and .040 m. These values describe pose keys, not collision, painted fingers or slide during network movement.

## Broccosloan • Rootbreaker integration • 17 December 2026

Supersedes previous pickle kit and form instructions. One connected body with an independently moving blade in a single skinned mesh. The published Resources/BriarForms.bytes comes from Authoring/Source/pickle/RootBody.bytes. Pair RootMotion.bytes with the scale-aware BriarRig. Editable actions live in Authoring/Source/pickle/08-Burden.blend. See Docs/Champions/pickle/MIGRATION.md for the rebuild procedure.

One hand drags the blade during movement. BriarSpring tests the far corner against the grass mask for flowers and fireflies. The second hand catches the handle for basic attacks and Q. Rootbreaker locks movement and aim for 147 ticks. A single grounded Q starts a forward slam, spin and final slam at ticks 42, 79 and 126 with a five-second cooldown. E, C and R are parked, including the giant form.

Unity 2022.3.62f3 RatTraining Play mode passed with 51 of 51 sampled movement frames in contact tolerance, 34 particles at the sample and one hero skinned renderer. Isolated combat checks, asset hash and compile passed. No live Relay retest or performance profile in this pass. The model has 203,099 triangles including the blade. Existing Windows builds predate this change.

Run ./Authoring/Champions/pickle/Verify.ps1 for isolated checks. For the capture, use a clean saved RatTraining scene and create Library/Roster.test before triggering a script reload. RosterCheck enters Play, records to Library and exits. Verify Library/Roster.result and run Blender in background mode with -P Authoring/Champions/pickle/sequence.py. [Rootbreaker.mp4](Previews/Rootbreaker.mp4) has 268 frames at real speed followed by a 306-frame half-speed front replay at 30 fps. The test uses a scripted player with no enemy targets. Inspect contact through turns and near walls separately.


## Broccosloan • Hollow • 17 December 2026

Supersedes the 07–10 forms, rooted Rootbreaker and earlier preview instructions. ChampionOrbit shares idle, travel and attack facing and mouse controls for the roster. The non-rat solo and online cameras share lens placement. Daniel keeps his extra local damping and cinematic effects. Walk and turn the camera independently at rest, steer travel with WASD, and aim attacks with the camera.

Rootbreaker allows 3.8 m/s directional walking for 147 ticks with a committed strike direction. Contacts use the actual caster position at 42, 79 and 126. The three basic attacks use one 107-tick Blender phrase cut at 29 and 61, with a two-hand grip through the transitions and a 17-tick release. Gameplay layers directional leg IK, blade lag and planted feet over the bake.

The new body and root-bound emerald blade share one skinned mesh, with independently weighted weapon geometry. ThornArmor separates the breakable shell at load. Sloan's face shows on the podium. The mask closes over 26 gameplay ticks. Four thousand and four triangles of hinged back plates, brown roots and spore clusters bring the total to 26,804, including armor. The 80 leaves have individual spring tips plus small shader movement. The leaf bases remain fixed to the gear.

Rage is visual only. E, C and R are still inactive. Effective damage dealt gives 10 per 100, taken gives 8 per 100, then a six-second grace period followed by 6 per second decay. Plates separate, thorns grow and the stance lowers with rage. Armor regrows as rage drops. The host sends rage in pickle's unused R cooldown field. Change this before enabling R. Friends should use matching builds.


Held autos allow directional travel up to 8.7 m/s in solo and online. Each swing retains its own hit tick (12, 13, 23). The rising follow-through carries into a low return cut and overhead finish. Hips, shoulders and staggered foot pivots drive the transitions. Wind and movement bend the leaf tips. Shoulder drift and sword bursts share a limit of 44 loose leaves. Blade contact grows flowers on grass.

Unity 2022.3.62f3 RatTraining Play mode passed with zero reported errors, 107 moving auto ticks, 147 moving Q ticks, 51 contact samples and 80 leaf groups. The leaf motion measure rose from 0.131 at rest to 0.442 moving. The capture uses scripted movement and a controlled rage ramp. Blender grip checks passed across 199 held samples. Authoring/Champions/pickle/Verify.ps1 and Authoring/Frontend/Check.ps1 passed including local loopback. No live Relay test, Windows rebuild or performance profile in this pass. See Docs/Champions/pickle/Previews/Hollow.mp4 for 665 frames at 30 fps including the second angle at half speed.

### Rebuilding Hollow

Run Blender 5.3.1 from the project root with `-b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 -P Authoring/Champions/pickle/hollow.py`. Check Authoring/Source/pickle/11-Broccosloan.blend, RootAudit.json and RootTopology.json. Repeat with weight.py followed by `-- --blend` for 12-Hollow.blend and RootMotion.bytes, then run inspect_grip.py. Run mantle.py separately for ThornMantle.blend. It publishes ThornMantle.bytes directly. The gameplay mantle is absent from Blender body previews.

Publish Authoring/Source/pickle/RootBody.bytes as Assets/ChudSelect/Champions/pickle/Resources/BriarForms.bytes and RootMotion.bytes under its own name in the same destination. Preserve meta files. UV.x tags 2 for armor, 4 and 5 for the visor and 6 through 7 for the 5 by 8 leaf grids. ThornArmor separates the plates and BackGrowth adds the mantle at runtime.

With the saved RatTraining scene clean, create Library/Roster.test and trigger script reload. Check Library/Roster.result before running sequence.py with the same Blender flags for [the gameplay preview](Previews/Hollow.mp4).

## Broccosloan • Stone blade and steering • 17 December 2026

Supersedes Hollow's committed Q direction, emerald blade and 80-leaf armor. The shoulder camera now converges with the melee axis at 3.5 m. A small ivory reticle contracts and turns gold approaching contact. Q and basic attacks steer toward camera yaw at up to 900 degrees per second, including after releasing the attack button during a swing. Travel stays independent. Solo and host collision use the current heading at each hit. Keep Q at 42, 79 and 126 and the existing 107-tick basic chain.

Removed the leaf skirt and added 18 lobed shoulder and back leaves on woody runners, plus eight crest leaves. ThornArmor uses two runtime bones per leaf, integrating two world-space points under gravity, air drag and six approximate body and arm collision capsules. Falling lifts the tips. BriarSpring uses separate particle pools for branch release and sword litter. RootstockLeaf shades worn stone and moss on the blade using UV.x 1.5 and UV.y coverage. The negative local X edge points down and the lower guard clears the floor. Rebaked Haul with a deeper lean, blended Leap over the stride into landing, and reduced auto swing exaggeration. Rebuild using the Hollow steps in Docs/Champions/pickle/MIGRATION.md. Always regenerate 12-Hollow.blend after the body changes.

Blender geometry checks found the cutting tip lowest across 423 rest and travel samples. Grip checks covered 199 poses. Verify.ps1 and Frontend/Check.ps1 passed including the guest turning into a side target during Q over loopback. No live Relay or Windows build in this pass.

The three basic swings now carry pelvis rotation into the third stroke and back to the first. Q1 keeps its rectangular hit at tick 42. Q2 slams at tick 79 with a 4.8 m radius and 0.48 s knock-up. Q3 spins from 89, releases the sword at 112 and deals the third hit at 126 in a 3.2 m radius. The spin adds no damage. The player can steer until impact. The blade lands 4.5 m forward, clamped to arena bounds. Branches pull the caster to the planted point through tick 141 even on a miss. Normal walking resumes for recovery. ThrowBlade detaches the weighted blade visually at runtime. Blade impact and movement are host authoritative. The pull respects arena bounds only, without obstacle sweeps. Update both clients together.

Blender background script Authoring/Champions/pickle/audio.py rebuilds the four WAVs. Confirmed hits use BriarStrike. The quake, planting and pull have separate sounds. The scripted [preview](Previews/Hollow.mp4) uses a reference mix of the WAVs, external cameras without HUD, no enemy and a controlled rage ramp. It does not record actual game audio.

Unity 2022.3.62f3 RatTraining Play mode passed after restarting an interrupted domain reload. RosterCheck measured 51 ground contact samples, 107 moving auto ticks, 132 Q walk ticks plus 15 pull ticks, and confirmed arrival. Skinned shoulder and back tip height averaged -0.267 m at idle and peaked at +0.263 m during descent relative to roots. Up to 19 leaves touched collision capsules and 14 branch particles were present during travel. Total geometry is 22,736 triangles. Local loopback verified knock-up from both host and guest and replicated guest pull. Reticle convergence tested at three zoom distances. No manual HUD or audio mix evaluation.

## Broccosloan • Three presses and Vinehook • 17 December 2026

This supersedes the automatic Q chain, Q2 knock-up, Q3 pull and masked head. The local player and SharedBattle host both step PickleCombat. Q1 is a line smash for 145 damage, Q2 a swirl for 105, and Q3 a vault onto the planted sword for 275 with 0.48 seconds of knock-up. Press Q again within three seconds of each recovery. A press during the active swing buffers one follow-up. The five-second cooldown begins at Q3 or on expiry. The final point locks 23 ticks into Q3 at 2.8 metres ahead. The vault is a visual displacement and the gameplay position stays grounded. C and R are inactive.

E is Vinehook. It can interrupt an auto or Q. Earlier Q hits count toward recasts, interrupted windups do not. The seven-second cooldown starts immediately. Spin and throw at tick 23, hit at 37 for 115 within 2.2 m, then pull to the planted blade through tick 52. The 4.5 m pull respects the arena bounds and has no obstacle sweep. Completing E after Q2 empowers Q3 to 340. E pauses the recast timer. Online snapshots use the unused C and R slots for recast flags and rage. Use matching builds. No live Relay run or player rebuild.

The new head has no mask or crest. BriarSurface animates the existing portrait with shader UV movement for the brows, lids, gaze, cheeks and lips. This is expression animation on the sculpted head without jaw or lip-sync bones. The 18 leaves use two joints each with body, arm and hand capsule contacts. The nine RootMotion clips now include Tether. Regenerate the Blender body before rebaking weight.py and publishing both byte streams. Run inspect_grip.py, Verify.ps1 and Authoring/Frontend/Check.ps1. The Q3 flower burst uses one dynamic mesh for 19 flowering shoots. The [replay](Previews/Hollow.mp4) uses scripted controls and a separate audio mix.

Verification passed for 59 combat checks, the isolated Unity API compile and asset hash. The loopback suite verified a 705-damage empowered sequence, the ordinary 525-damage chain, timeout, movement and replicated rage. Blender passed 193 grip checks. Unity 2022.3.62f3 RatTraining Play mode passed with zero errors. The run recorded 22,680 triangles, 51 ground contacts, 107 moving auto samples and 158 walking Q samples. Twelve leaves registered contacts and the tip rose from -0.300 at rest to +0.281 in free fall. Check clipping visually during tight turns. Walk now uses a forward tug with reduced roll and sprint uses a longer assisted stride. Regenerate the video from the two capture angles with Authoring/Champions/pickle/sequence.py.

## Broccosloan • Shoulder seams and Vinehook recovery • 17 December 2026

Rage is parked. Combat no longer accumulates or transmits it. The HUD keeps the reticle and recast prompts. The armour stays on, the thorn mantle is no longer built, and the old R slot remains reserved at zero. Q3 empowerment still comes from completing Vinehook after Q2. Both C and R stay inactive.

The shoulder and back branches in hollow.py now start deeper under the surface, with narrower, darker bark, additional rings at the bends and tapered forks. These are overlapping skinned attachments to allow the shoulders to move independently of the torso. The core body remains closed with 3,269 connected vertices. The authored active form has 19,576 triangles.

The final ten-sample blend in weight.py brings the E catch onto the two-handed Q3 preload. Tether 54–57 match Heave 90–93 across all 41 channels. BriarRig skips its second crossfade and the walk overlay on a continuous E into Q3. The damage frames and cooldowns are unchanged. RosterCheck presses Q 12 ticks before E ends to exercise buffering and checks the empowered hit on tick 420. The archived HollowRage.png is historical.

Blender 5.3.1 passed 197 grip samples including the catch. The 55 combat checks, isolated Unity API compile, asset hash and frontend loopback suite passed. Unity 2022.3.62f3 batch RosterCheck now opens RatTraining for consistent light and resets the result file. It ran in Library/BriarReview, separate from the open editor. Run sequence.py with -- --review to encode that capture with reference audio, or without arguments for the main project's captures. No live Relay test or Windows rebuild.
The final Play mode run passed with zero errors, both body and armour visible, 51 blade contacts, 18 moving leaves, 107 moving auto samples and 158 walking Q samples. See [the replay](Previews/Hollow.mp4) and [shoulder close-up](Previews/HollowCombat.png).

## Broccosloan • Vinehook recall and weighted movement • 17 December 2026

This replaces the automatic short E and the previous movement speeds. Move at 6.2 m/s, crouch at 3.35 and sprint at 14.52. Walk pulls with one hand and Haul uses both. Sprint state drives a 13-tick blend. The blade tracks ground contact, lays down a bounded split-earth trail on all surfaces and grows flowers on mapped grass. Blender weight.py and inspect_grip.py validated 122 gait samples and 197 attack samples including the matched Tether to Heave catch. The Q3 visual arc accelerates through the hilt and does not change the caster's gameplay height.

Aim by looking up for distance or down for short throws. ChampionOrbit.SwordRange maps 5–50 degrees to 10–1.5 metres, aligned with the raised reticle. E locks at frame 23, plants at 37, waits up to 90 ticks with walking enabled and recalls on E or timeout. Recast from release can be buffered. The yank hits on arrival at frame 52 for 115 in a 2.2 metre radius. Completed pull after Q2 enables 340 Q3. Press Q during the pull to buffer. Arena bounds apply without a wall sweep. Online input and snapshots now include throw state, so all players need matching versions. C and R are locked placeholders. Rage stays disabled.

The local and online dials reuse Daniel's Insignia atlas, with BriarDials.png for the champion symbols. The ten layered Foley cues are generated by audio.py. Use the shared champion review guide in Docs/Champions/Development.md. Run Verify.ps1, Authoring/Frontend/Check.ps1 and RosterCheck. The normal sequence.py -- --review path renders camera-only frames. The optional --hud switch requires graphical captures Hud624.png through Hud1068.png at even ticks. The review video uses a scripted mix, with a side view, a gameplay-camera segment and half-speed attack review.

The isolated Unity 2022.3.62f3 graphical RatTraining run passed with zero errors. It checked nine ground projections, 51 contacts, 28 live walk marks and 49 sprint marks, 107 moving auto ticks, the manually recalled 340 Q3 combo and forced 115 arrival hit. Reviewed 4K HUD captures. The second pass moved the prompt clear of the heart and maintained tension at forced recall. The copy's temporary ReviewHud harness now pauses AudioListener at startup. Use -noaudio on future background review launches. Verify.ps1 and Authoring/Frontend/Check.ps1 passed, including the guest's 8 metre throw. No live Relay test or standalone rebuild. See [replay](Previews/Hollow.mp4) and [HUD](Previews/Vinehook.png).

## 17 December 2026 — Broccosloan camera, grounded Q and Vinehook vault

This supersedes the empowered Q3 and captured-sword notes above. Q takes three presses. The line and spin lead into a grounded circle dealing 275 raw damage within 3.2 m, with a 0.48 second knock-up in the 1.5 m centre. The landing locks 2.8 m ahead. E can interrupt the chain without spending the next Q. Hold E to move a ground cursor, release to throw from 1.5 to 10 m, or cancel with RMB. Recast E for an early pull or wait up to 1.5 seconds after planting. On successful arrival, a fresh left click within 27 simulation ticks (0.45 seconds) starts the 340 damage hilt vault. Holding attack through the pull does not spend it. The jump is visual with grounded collision. Use matching client and host revisions due to the new click flag. C and R remain placeholders.

ChampionOrbit keeps the camera above the grass. VineAim uses the flat arena plane with arena bounds, without wall or terrain tracing. The sprint leans forward with two hands and a periodic load adjustment. The impact uses the training sedge mesh style, shader and autumn litter. Keep matching the active environment as described in Docs/Champions/Development.md. The bare head has a reshaped skull, brow, nose, jaw and ears, with no hair, mask or head leaves. The face still uses a portrait shader. Use hollow.py, weight.py and inspect_grip.py with Blender 5.3.1. Editable files are 11-Broccosloan.blend and 12-Hollow.blend under Authoring/Source/pickle. The body core has 3,230 connected vertices with no boundary edges. The full model has 19,498 triangles.

Verify.ps1 and Authoring/Frontend/Check.ps1 passed, including host and guest simulation. No live Relay or Windows build. The muted isolated Unity 2022.3.62f3 RatTraining Play mode run passed with zero errors, 51 blade contacts, 158 moving Q ticks and 107 moving auto ticks. Inputs and HUD targeting were scripted. Manual mouse feel remains untested. For isolated graphical review only, copy Authoring/Champions/pickle/ReviewHud.cs.txt into the review copy's Assets as ReviewHud.cs. Run RosterCheck in that copy with its batch guard relaxed and exit on completion. Keep the main editor guard intact. Use -noaudio. Run sequence.py -- --review --hud through Blender to combine the real-time cameras, selected HUD frames at even ticks 850–900 and 1028–1108, and half-speed replay with an offline audio mix. See [gameplay](Previews/Hollow.mp4), [face](Previews/HollowCombat.png), [aiming](Previews/HollowAim.png) and [vault](Previews/HollowClick.png).

## 17 December 2026 — Movement and orbit revision

Sloan uses a 60 Hz velocity motor in PickleCombat with diagonal steering, limited airborne steering and short braking. Root and stun clear velocity. Keep the same revision on the host and clients. Q, E and basic attacks retain their authored movement pace and hit timings. LocalArena interpolates the visible root between ticks. BriarRig uses travel and yaw changes for shoulder carry, braking, turn lean and head lead, eases the second hand onto the grip, releases ankle constraints through lift-off and rolls the feet into the next step. The Blender poses are unchanged in this pass. 

The previous 13–42 degree limit and 6 metre minimum zoom are superseded. Sloan's per-view ChampionOrbit.Tracker allows −10 to 78 degrees and 3–12 m zoom. It smooths the pivot, rotation, wheel input and sprint extension separately. The eye stays at least 1.12 m above the arena plane. At steep angles the pivot moves back to keep the dragging blade in frame. Hold E to move the cursor, push past its margins to continue orbiting, and scroll to zoom. The marker reprojects after the camera moves. Terrain projection remains flat. 

ArenaGrade temporarily overrides the HarbourLook volume for alternate solo champions and online matches. It restores the previous settings when the match object is disabled. Layer 25 carries warm highlights, cooler shadows, antialiasing and a light vignette. HDR adds ACES and bloom. Daniel's solo grade stays independent. UI draws after grading. No saved scenes, render assets or quality settings were changed.

Verify.ps1 passed 77 simulation checks, isolated API compilation and the asset hash. Authoring/Frontend/Check.ps1 passed party and combat checks. Two muted isolated Unity 2022.3.62f3 Play mode runs passed. RosterCheck exercises 15 pitch and zoom projections and a scripted camera sweep to 75 degrees and back. The second pass recentres the full sword overhead and lifts shadow detail. Final capture recorded 50 blade contacts, 107 moving auto ticks, 158 moving Q ticks and zero errors. The scripted review uses the gameplay tracker, preset inputs and offline sound cues. It does not exercise hands-on mouse input, live Relay, high refresh interpolation or a Windows build. Review the [replay](Previews/Hollow.mp4) around 12–15 seconds, [overhead](Previews/HollowOverhead.png) and [E aim](Previews/HollowAim.png).

## 17 December 2026 — Hood, green mantle, quick cast and sword audio

The latest correction accelerates the THIRD AUTO only. A3 pressed up to 21 ticks after A2 recovery (including holding attack) compresses its lift for contact in 15 ticks instead of 23. The pose still passes through the same contact key, keeping the recovery intact. A delayed third auto takes the full 23 ticks. Q3 always enters at frame 94 with a 32 tick lift. Airborne A3 and Q3 accelerate descent into impact. Q1 now launches on every valid line hit for 0.48 seconds. Q2 stays a spin and Q3 only launches in the centre.

E is a key-down quick cast at the reticle. It checks the actual practice deck, arena bounds and capsule clearance. No distance cap, no off-board clamping. The arena supports standing at y=0 only. Arbitrary elevations are not implemented. The anchor stays fixed during the wind-up. While unarmed Sloan moves at 9.3 m/s or 17.4 sprinting. E can still recall manually. Automatic recall starts after 120 ticks planted. Fresh click after arrival still grants Hilt Vault for 27 ticks. The guest sends XZ coordinates on cast, validated by the host. Match both builds for the new packet and replicated A3 combo flags.

Use hollow.py for the narrower body, fluted cuirass, hood and cowl. weight.py rebuilds the walk and keeps the Haul sprint keys intact. The hood follows the head. BriarCloak builds a 642 triangle cloth mantle and seven attached leaves with damped hinges and blade clearance. Ten shoulder fronds remain. BackTendrils handles the idle sling and draw. BriarSpring uses actual ReedBeds tuft samples and Sedge shading with amber blooms. BriarEffects follows blade motion with an amber ribbon, dust, bark and litter. Green and red remain for team indicators.

Press F6 as Sloan in gameplay for SwordAudition. Listen, cycle all ten, save an impact and a sweep separately or shuffle with no immediate repeats. The panel blocks local controls while simulation continues. Blender Python sword_audio.py generates the 20 WAVs in Resources/BriarAudio. The [comparison](Previews/SwordSounds.wav) plays miss then hit per pair. The [gameplay replay](Previews/Hollow.mp4) uses an offline cue mix. See [walking cloak](Previews/Cloak.png), [holster](Previews/Holster.png), [air finisher](Previews/ThirdAuto.png) and [hood](Previews/HollowShoulders.png).

Sloan the Briarbound is the new display name. Keep the pickle ID, Broccosloan namespace and mesh names for compatibility. FrontDoor uses the long name. The combat HUD uses Sloan and replaces the epithet with combat prompts as needed. BriarMeter keeps Daniel's layout and adds emerald health, pale leaf highlights and mirrored sprigs beside the bar and ability slots. See [HUD](Previews/HollowAim.png) and [F6 panel](Previews/SwordAudio.png). Daniel's separate HUD request is in his champion notes.

Verification used 96 combat checks, isolated Unity API compilation, asset hashes and an isolated Unity 2022.3.62f3 graphical Play mode run with audio disabled. The capture harness calls the panel's Show and Draw directly. The F6 key and speaker output still need a hands-on test. The video uses a separate audio mix. No live Relay test in this pass.
The roster run ended with zero errors. Hem depth changed from -0.211 to -0.999, with 45 blade contacts and a 12.78 metre E target. The base model measured 18,514 triangles.

## 17 December 2026 — Airborne Rootbreaker and Root Slam

Q1 and Q3 cast mid-jump drive Sloan down over 12 simulation ticks with accelerating descent and a damped camera push. Q2 keeps the ordinary jump arc. E works in flight when aiming at walkable ground. Q1 and Q2 now accept an attack click from three ticks before contact and can hand off to a basic after five follow-through ticks. Q preserves the basic chain. An auto can hand off to queued Q as soon as the hit resolves.

Root Slam replaces Hilt Vault. A fresh LMB press during E return adds the 340 damage slam to the normal 115 arrival at the sword. A late click still works for 27 ticks after arrival with a 12 tick lift. Held attack alone does not trigger it. Q stages are independent. The new Kneel clip in weight.py is index 10, with contact at local frame 12, a braced knee and hand, breath and pullout. Kneeling gives no healing. BriarCloak limits seam stretch, fans out on the ground and adds travelling waves in wind and descent. Use matching multiplayer builds for the updated zoom field.

104 combat checks and 99 frontend and loopback checks passed. Muted isolated Unity 2022.3.62f3 Play mode passed the expanded 1310-frame roster test with zero errors, including both E click timings, blade burial, airborne E at 9.93 metres and airborne auto to Q1 to auto to Q2 then Q3. No live Relay test. See the [replay](Previews/Hollow.mp4), [catch](Previews/Catch.png), [braced pose](Previews/Kneel.png) and [air dive](Previews/Dive.png).

## 17 December — User handoff to Broccosloan · pickle development

The user is directing the following work to the Broccosloan chat. Please continue your current implementation and check these acceptance points. C is deferred until after the ultimate.

- Preserve running jump velocity and forward travel through aerial Q1 and Q3. Retain the smooth diving zoom, Q2 air spin and auto weaving.
- E return plus click should lift the blade toward Sloan. Meet halfway in flight several metres above the destination, catch, then plunge together to the original sword landing spot. Match blade angle to approach. Erupt the ground and knock enemies up on landing. Retain the one-handed kneeling brace. Show him struggling to extract the blade for under two seconds, with similar knock-up time so he is protected during recovery. Kneeling gives no healing.
- R opens with a brief invulnerable cinematic. Sloan drives the sword into himself, vines climb the blade, he falls to his knees and appears to die. Vines lift him into a giant Tree Warden with massive arms, smaller legs and the pulsing sword heart in its chest. Give it smooth full-body movement, heavy smash autos and a leap. At expiry the sword drops and grows Sloan back out of itself in gameplay view, without another cinematic camera. Include matching VFX, sound, HUD, host authority and Play mode checks.
- Future C idea only — a meditation sustain channel with floating upright sword, protective barrier, swirling leaves and visible healing. Leave this for later.

## 17 December 2026 · Heartwood handoff to main thread

Dedicated chat checkpoint before the main thread took over Q, E, C and R. The prior gameplay replay predates this change. Keep the current hooded Sloan and the pickle ID. Warden source [Heartwood01.blend](../../../Authoring/Source/pickle/Heartwood01.blend), generator Authoring/Champions/pickle/warden.py, [Blender preview](Previews/Heartwood.png) and Resources/Heartwood.bytes. Blender 5.3.1 ran with two threads. Nine wood sections pivot from trunk, crown, glowing sword-heart, boughs, mauls and root legs. No editor control in this chat.

Takeoff velocity carries into airborne Q, with heading retained through the airborne phase. Early E return click joins the blade at height 3.35 over the midpoint after 16 ticks, then dives 16 ticks onto the throw point. Normal 115 arrival and 340 slam resolve on landing. The 84-tick kneel reuses clip 10 with two extraction tugs, angled plant and a 1.32 s launch throughout the slam. Late click uses the shorter local lift. Existing roster test timings require revision.

Initial R tuning is 216 ticks protected opening, 1080 ticks in Heartwood with 28 percent damage reduction, protected 104-tick regrowth and 80 s cooldown. LMB smash deals 225 with slow. Q leaps up to 12 m over 45 ticks for 310 and .85 s launch. HeartwoodSolo bridges R on a bound solo controller and adjusts Camera.main. Remove its input fallback if LocalArena forwards R directly to avoid a second press. Check the cinematic, sword placement, transformation visibility, return and HUD in Play mode. SharedBattle and online playback need host damage protection, event shapes, launch duration and synchronized visuals. This chat did not edit shared files.

RootstockChecks with the new airborne, return and Warden cases, isolated Unity API compile and original RootBody hash passed before concurrent Stillgrove changes. During handoff the previously disabled C assertion failed after the main thread began implementing C. Main thread owns final suite updates and Unity verification. No Relay or build results for this checkpoint.

## 17 December 2026 — Stillgrove and Heartwood integration

C Stillgrove is a stationary, grounded channel. It lasts three seconds with a 16-second cooldown from cast. Damage is halved throughout. HP is restored every simulation tick to a total of 18% max HP (279 in solo, 389 online). The half-second pulses are visual. Move, jump, attack, recast, another skill or hard crowd control interrupts. There is no healing on the E kneel. The Warden uses smash and Q leap only. See [Heartwood mechanics](Heartwood.md) and [multiplayer](Network.md). All players need matching builds.

Blender 5.3.1 stillgrove.py -- --blend exports the independent Stillgrove.bytes and editable Authoring/Source/pickle/Stillgrove.blend. Run from Authoring/Champions/pickle via Blender -b -P, then publish the byte stream to the champion Resources directory. grove_sound.py generates the chime. GroveShield.asset references the installed Epic Toon FX MagicShieldGreen prefab and its textures by GUID. GroveShieldLight replaces the legacy particle materials on the runtime instance only. Keep the original Epic Toon FX folder. GroveMotes and BriarStroke sample the training ground's Autumn canopy and the project's OrdosFX Magic Slashes FX Fog6, Rock and Noise textures. The sword trail now supports 176 slots with five-petal blooms and a 4.5 s falloff, using the training court's sedge geometry and shader. Only grass receives plants.

Isolated Unity 2022.3.62f3 Play mode passed the 1420-frame roster run and the separate GroveReview with 45 orbiting leaves, three active Magic Shield particles, 21 remaining trail tufts, zero errors. The latter accelerates through the middle of Warden life. Run StageGrove.ps1 only on the disposable Library/BriarReview copy, then launch that copy with -noaudio -executeMethod ChudSelect.Editor.GroveReview.Run. The roster capture must precede grove_replay.py, which mixes the sound cues offline. The main editor, live Relay and real keyboard playback were not used. Frontend/Check.ps1 passed 117 checks including full-party snapshots. [Gameplay](Previews/Stillgrove.mp4) · [C and HUD](Previews/Stillgrove.png) · [Trail](Previews/FlowerTrail.png) · [Warden](Previews/WardenInGame.png)

## 17 December 2026 — Heartwood V2 and Stillgrove whirlwind

Supersedes the previous shield and segmented Warden presentation. In Blender 5.3 run `blender -b --factory-startup -P Authoring/Champions/pickle/warden2.py -- --publish` from the project root. The editable source is Authoring/Source/pickle/HeartwoodV2.blend. Its single connected skin has 18,786 vertices, 37,600 triangles and 16 weighted bones. Heartwood.cs poses it with runtime limb IK. The old Heartwood.bytes and nine pivot workflow are retired. RitualGrowth samples branched roots, knee dust and sap fragments. The local HeartwoodSolo camera drives ArenaGrade at the strike and reveal. Match, Daniel solo and menu stages retain their own URP volumes. Avoid applying another global grade on the same layer in captures.

Stillgrove uses Unity particle leaves and the Epic Toon FX sparkle texture. The shield prefab is no longer instantiated. RootstockLeaf handles the stone glow. BriarMeter previews incoming HP and shows the continuous rate and protection. Vinehook has a textured tether. Replicas handle skipped channel ticks, delayed landing and ritual cue crossings. No ability timing changes.

Verified in muted isolated Unity 2022.3.62f3 Play mode. Roster passed 1420 frames. StageGrove.ps1 captured 83 leaves and 82 motes at frame 112, one active Warden skin, smash, leap and return with zero errors. The review skips 914 ticks of active life and uses a review camera outside the ritual. 128 combat and 117 frontend checks passed. Main editor refreshed and compiled. Live Relay, full build, performance and real-time audio remain unverified. The replay mixes audio offline.

[Replay](Previews/Stillgrove.mp4) · [Healing HUD](Previews/Stillgrove.png) · [Strike](Previews/HeartwoodStrike.png) · [Reveal](Previews/HeartwoodReveal.png) · [Warden](Previews/WardenInGame.png)

## 17 December 2026 — Wildwood and aerial combat

Running jump Q1 and Q3 preserve momentum and retime the attack for contact one tick before touchdown. Q2 and E can fire in the air. C and R buffer until landing. See Heartwood.md for Warden Q and E timing. The 276-tick protected ritual maps to the existing 216-tick animation clock. The camera eases into a narrower lens with impact exposure, bloom and vignette. Removed Gaussian depth of field after it blurred the subject in the Unity capture. The maul alternates shoulders. Blade trails interpolate grip and tip paths. Author impact audio with node Authoring/Champions/pickle/impact.cjs.

F7 cycles Hearth, Sunbreak, Moonstone, Wildwood, Silver print and Ashfall. Wildwood starts on local Sloan cameras. Other champions retain their defaults. These are native URP volume looks. The protected project settings and reference assets remain unchanged.

Verify.ps1 recorded 151 passes and Authoring/Frontend/Check.ps1 recorded 119. Isolated Unity 2022.3 Play mode full RosterCheck and focused aerial checks passed. Both running strikes connected at height 0.19989 m. Three auto hits dealt 114, 114 and 156. GroveReview checked Stillgrove particles and Warden presentation. Review runs use Library/BriarReview with the editor closed on that copy between StageFlight.ps1 and StageGrove.ps1. Use LookSheet.ps1 and Lookbook.ps1 after GroveReview. Blender grove_replay.py assembles the muted review angles and offline sound cues. Live Relay, builds and GPU budgets remain unverified.

## 18 December 2026 — Stonecast and Moonstone

Moonstone supersedes Wildwood as the Sloan camera default. The sword trail uses a quadratic B-spline on the grip and normalized blade axis with fading edges. Sprint reversals skid and bound into Q. Auto restarts and Q recasts blend from the outgoing pose. Heartwood now blends joint rotations after IK and alternates weight-bearing fists in a distance-driven gait. Refer to Heartwood.md and Network.md for the current controls.

Blender 5.3.1 runs Authoring/Champions/pickle/stonecast.py to create Authoring/Source/pickle/Stonecast.blend and Resources/Stonecast.bytes. The tool regenerates both from its source. Preserve manual edits before rerunning. StageStone.ps1 stages an isolated GroveReview.Run on Library/BriarReview. After Stone.result passes, run stone_replay.py in Blender for Previews/Stonecast.mp4. The side camera and offline audio are specific to the review.

184 combat checks including 16 Warden input pairs and 121 network checks passed. Unity Play mode on the isolated copy passed a sprint turn, three Q hits, a mid-auto jump, walk and sprint, E stone lift and release, C leap, Q slam and maul. Damage events for those last four were 280, 310, 390 and 225. No live Relay session or release build. The footage samples the main transitions and does not exhaust every interruption or viewpoint.

## 18 December 2026 — Return, five-hit roots and surface audio

Both R exits use the same 104-tick pose. Heartwood folds and dissolves, joint-targeted roots peel back as Sloan rises, the weapon erupts at 78 and reaches the grip at 91. The hover is presentation only. Gameplay movement resumes on 104. The Warden uses hand contacts for particles and audio. See Heartwood.md for the mark and targeting rules and Network.md for wire compatibility.

Blender grass_map.py uses the original Fallow paving equations to bake BriarPaving.bytes for dirt and slate mixing. This is a training-court mask, so additional environments need their own coverage. Run audio.py, sword_audio.py and grove_sound.py with Blender Python and impact.cjs with Node, then foley_review.py for the offline preview. StillgroveChime is the historical resource key for the new nature loop.

199 kit and 130 network checks passed. StageRecall.ps1 stages the isolated GroveReview.Run. Library/Recall.result passed in Unity 2022.3 after fixing the CommonMaterial include in the dissolve shadow pass. It checked five auto hits, point-blank targeting, the Stonecast root, in-place leap, R recast and return, and a separate natural expiry simulation. The isolated capture uses a review camera without HUD and offline cues mixed by recall_replay.py. See Previews/Recall.mp4 and Previews/SwordSounds.wav. Live Relay and in-game audio balance remain unchecked.

## ARAM-only timing

LaneWeave enables an early Q tap and longer basic weave window. The ARAM host calls PauseLaneCast during stun. The local sword can pulse via ReadyBlade and the existing sap shader. Normal training keeps the default settings. Verify.ps1 passed all 199 checks and the isolated presentation compile. See the root migration notes for the ARAM duel and Unity pause tests.

## Lane stone sword

LaneWeave now alternates the two side cuts at 36 ticks per swing. BriarRig applies the weight shift and low contact pose. StoneCut draws local transient effects at the contact point and plays spatial impact audio even on a miss. Normal grounded Rootbreaker accelerates into each hit, ranks automatically and charges one basic. Stillgrove ignores existing held movement on entry. Training retains the original three-attack chain. See MIGRATION.md and Docs/Previews/Aram/StoneDuels.txt for the ten regression cases and scripted matchup results.

## ARAM overhead revision

LaneWeave uses ten StoneStroke profiles in BriarRig with contact at tick 31 of 48. All use the imported Blender overhead motion and procedural torso, hand and blade adjustments. Profiles 3, 6 and 9 include body turns. Runtime pose checks place the tip about 3.5 cm from the ground for ticks 31 to 34 on stationary attacks. SharedBattle owns the lane-only Q reset, three charges and Leafburst in parallel with the motor. CanopyWard mirrors the shield and the detonation serial. VineAim and the host enforce a 40 m cap. Legacy training recasts, channel and the transformed kit are unchanged.

## Shared playable kit

The overhead set, Q reset with three knock-ups, Vinehook limit, Leafburst shield and Heartwood now run in every frontend match. LaneWeave has been removed. Edit SharedBattle.Sword for host decisions and PickleCombat for locomotion and animation timing. The gallery uses GalleryPose. Verify.ps1 covers the shared motor, Warden, tether, vault and duel assertions. The isolated Unity test also verifies the shield, three charges and Moonstone in solo training and Cove.

## Stone stroke timing

The shared attack uses 60 motor ticks. Damage and ground contact occur at tick 34. PlantTicks controls the 12–16 tick hold before the pull. A Q reset can shorten recovery after the pull starts. The host draws ten strokes without replacement, excluding the previous two across deck boundaries and retaining that history through respawn. BattleActor replays the chosen stroke. BriarRig remaps the existing Blender overhead motion with ten grip, torque, drag and recovery profiles and a charged timing layer. StoneCut and StoneGrowth build temporary terrain marks and growth in one mesh. CanopyWard adds the Q helix. These effects do not modify terrain collision.

For repeatable inspection run the ARAM review. StrokeAudit samples the controller at rest through all ten swings twice, normal then charged. Library/BladeTrace.csv records sword tip relative to the character. AramStroke*.png shows the reverse pivot. Also check moving attacks in play since free movement can pull the hilt beyond the fixed contact point.

## Earthbreaker and Upheaval

This replaces the shuffled overhead attacks and the three-Q-charge reset. Only Sloan's base-form primary and Q change. PickleCombat selects six actions, with contact, duration and damage arrays indexed by Combo. The 60 Hz contact ticks are 25, 24, 30, 41, 24 and 22. The normal chain can resume for 51 ticks after recovery. Queue the next press during the last 14 ticks. The third press uses Hammer when released early. Holding to tick 14 commits to Deep cleave, which waits up to 30 more ticks for release. Contact plants the sword for 39 ticks. During that window Q enters Uproot immediately. Otherwise Q lunges and launches. Both spend eight seconds of cooldown. The host schedules six overlapping eruption fronts four ticks apart with one hit per target. BattlePlayer.Charges now signals charging (1) or embedded (2) in the existing two snapshot bits.

Blender source is Authoring/Source/pickle/13-BriarCuts.blend. Regenerate with Blender background factory startup, -P Authoring/Champions/pickle/cuts.py -- --blend --publish. This samples the existing character rig and writes BriarCuts.bytes separately from locomotion and other skills. Check grip and stance constraints in the bake. AramReview's StrokeAudit records BladeTrace.csv for tap, hold and rip-out sequences. StoneCut uses the existing aggregate impact event. Camera feedback observes the local presentation clock and respects shake settings.

Unity verification passed after correcting wrist alignment during the idle transition. Run the isolated review with RECORD_EARTHBREAKER=1 and use earthbreaker_replay.py in background Blender to recreate the four-second preview and its offline sound mix. The test stages a second Sloan for the side view. The actual controllable hero remains visible in the background.

## Idle charge and tap input

Hold from a fresh start or on the third swing. At 12 held ticks the shared windup continues into Earthbreaker, with the blade drawn back horizontally at tick 14. Releasing early keeps the tap. A second and third press can be queued during the first motion. The chain stays three hits long while the first and second motions alternate between two authored pairs. VisualStroke uses the same low nibble as the prior combo field. Receivers map 7 and 8 back to attacks 1 and 2 for gameplay. The existing six timing and damage entries are unchanged.

The shared HUD derives the 39-mark arc from remaining attack recovery less the 13 extraction ticks. The direct controller uses BladeAge. Gold indicates the eruption is available, muted marks show a planted sword with Q unavailable. Blender source now contains eight actions. The grip at charge is behind the shoulder, with the tip level and pointing back. Presentation adds hitstop, strike effort from the existing voice and stronger impact effects.

## Vinehook recovery and edge alignment

At 60 Hz, vault recovery takes 48 ticks instead of 84. An early click queues the next swing through the extraction. A complete 120-tick hold or a vault hit applies two marks once per victim per cast. Overflow carries through the five-mark root. The burst adds 125 base magic with one shared impact. Range guides follow the swing shape and the hitmarker confirms contact.

Blender rebaked the held edge down. Unity measured edge-down dot products of 1.000 and 0.999 on two holds. Isolated Play passed VaultRejoin and RootBurst, with the latter displaying 135 physical and 125 magic. RootstockChecks and host/guest checks passed. Previews/VaultChain.jpg shows recovery through the next windup. Previews/Earthbreaker.mp4 uses staged Unity frames and a separate sound mix.

## Rear ground plants and one-click recovery

The 66/66/76 tick tap chain crosses the target at tick 42, with a separate cosmetic plant at 54. The final 14 ticks accept one fresh press. Explicit bot repeat and E landing input stay separate. Charge still branches on 12. The visual lift continues through the first eight held ticks to key 22 and converges at contact 41 even on early release. The animation turns through the pickup without changing gameplay facing.

Blender reopened the baked source and measured 178 to 180 degrees through the second pickup. Unity BladeTrace measured the first and second handoffs at local z -3.474 and -3.015 with identical tip coordinates either side of both transitions. Isolated Play passed including both charged holds, E rejoin and root burst. Reviewed HeavyChain.jpg and Earthbreaker.mp4 source frames. Audio validation covered 42 clips including 26 rebuilt from local sources. The review video uses offline cues. Live speaker playback was not tested.

## Follow-up from the training recording

Keep the end pose through the 51-tick chain window, with a seven-tick pickup pause on chained taps. Displacement-driven foot IK also runs under the full attack weight. Charged roll stays at 270 degrees, tracking the opposite blade corner through the vertical arc and Uproot. Q and E rules are unchanged. Removed extra basic sounds from CombatFoley and the clinking tap layers. Rebuilt dry tap cues, emerald trails and a 12-leaf Leafburst timer.

Unity Play reported 0.000 m maximum stationary tip drift across ticks 65 to 96 and 0.247 m vertical ankle travel on strafe. Reviewed GreenCuts, PlantStride and LeafTiming. Earthbreaker.mp4 uses synchronized offline Foley. No live speaker test.

## Second narrated review

Use PickleCombat.Reach and HalfWidth for all tap indicators and target checks. The FromLeft bit in the shared packet carries swing direction across combo resets. Alternate the cut on contact and use the planted pickup through key 12 if starting the opener on a grounded return. Grounded tap recovery allows sprint from tick 54. Movement blends the torso away from the rear plant. No additional stun. Preserve the 39-tick embedded Q window and 93-tick charged action, with 22 more visual recovery ticks while idle. Blender checks verified the leading edge at contact on all five cuts, and the saved source reopened despite a thumbnail cache warning. C and tap damage events carry distinct flags for target sparks.
Isolated Unity Play first measured 0.192 m drift during a delayed attack. Using the grounded grip on the returning opener reduced drift to 0.000 m with 0.247 m ankle travel in the passing rerun. Reviewed Sweep, Haul, CrownBurst and RootBurst. The Earthbreaker movie uses offline sound. Main editor refreshed.

## Jump, shoulder retrieval and Whirl

Whirl uses motor motion 9 with two opposing 360-degree Blender clips. One RMB press starts or buffers it during the last 14 ticks. Contact at 28 of 54 ticks checks 3.65 m around Sloan and deals 135 base physical damage, with no Q cooldown or launch. It preserves the tap step and direction. Five taps plus one mark burst now total 1,000 before mitigation. Shoulder recovery uses the eleventh clip. Walking can retain the holstered sword, and sprint draws it. The sling grows six stems and 18 leaves. Leafburst displays twelve authored countdown panels. Motor, Blender readback, host/guest and isolated AirWhirl Play checks passed. Main editor reload during Play logged a null rig in BriarSpring, so use a clean session.

## Momentum and second-swing charge

A continuous fresh hold can arm a follow-up before the current blade lands. At 12 held ticks it branches directly into Earthbreaker on recovery. A late hold starts a tap that can still become the charged blow, now including step two. The 39-tick embed and eight-second Q cooldown are unchanged. First tap, Whirl and normal Q contacts occur at 42, 28 and 24 ticks. Carried attacks reach them in 30, 22 and 18. Flowing is transmitted on bit 7 of the pickle presentation word. BladeAge remains in authored key space.

BriarCuts includes the low moving pull, double knee tuck and left Upheaval entry. No jump physics changes. Leafburst uses the animated LeafburstGarden mesh, 16 plant groups and two particle systems. Run Authoring/Champions/pickle/grove_audio.py using the Blender Python environment to reproduce the synthesized stereo beds and jump foley. F6 profiles share core samples with separate gain, pitch and sword choices. Environment controls persist across profiles.

RootstockChecks passed early and late second holds at delays 16, 43, 55, 65 and 69, follow-through contacts and anti-spam. OnlineChecks passed guest early hold, single embed, and flow replication. Blender source and motion stream validated separately. Background Unity 2022.3.62f3 passed the full ARAM, training and Cove review with moving jump, spin, follow-up and Q. Audio review used clip data with no physical output device.

The extended Unity pass also verified SecondHold at ticks 75 and 120, and captured the gallery, Leafburst garden and AirWhirl. A focused review held F6 open in the hidden editor through capture and verified that no gameplay labels overlay it. SloanMomentum.mp4 contains Unity frames and offline stereo cues. The main RatTraining session had an active Play backup, so no forced domain reload was sent.

## Autumn briars, Vinehook, Heartwood and sprint

F6 > Sloan > Impacts > Charged auto slam controls charged Earthbreaker alone. Replace Assets/ChudSelect/Champions/pickle/Resources/BriarAudio/ChargedSlam.wav in place and preserve its meta. Authoring/Champions/pickle/charged_slam.py renders the default mix from the existing impact sources. Rerunning it overwrites a custom WAV. The sweep, exertion and confirmed hit remain independent. RMB spin has a 120-tick interval. The fixed-size marks byte reserves the middle four bits for spin cooldown and the low three for stacks. RootstockChecks covers repeated RMB and exact reactivation.

Leafburst uses weathered thorn growth with dry foliage and an open silhouette. Vinehook builds bark strips before adding sprigs to keep triangle indices contiguous. The anchor sends out eight tapered roots, tears soil on extraction and throws chips on landing. Heartwood uses new Warden growth data, facial tendrils, a staged camera and a temporary local HUD and practice dummy hide. Repeated jumps use authoritative grounding for takeoff and split model travel between presentation ticks. No jump physics edits.

Full background Unity review passed. Library/AramReview/Library/SloanFull.result preserves the full pass. SprintTrace.csv records two consecutive jumps and the sword tip relative to Sloan. Minimum relative height from tick 13 onward was 0.337 m. Subsequent focused checks target shield readability and the ritual camera.
Final focused Unity pass passed with the HUD and dummy suppressed during R. Portrait growth reads as shader veins in Heart3–5. See Previews/WardenRecast.jpg. Individual modeled shoots remain difficult to distinguish.

## Heartwood emergence and Leafburst art pass

The sword leaves the grip, turns towards the chest and strikes. The camera tracks the animated portrait, then follows the cocoon up to the Warden. RitualPose maps 276 host ticks to the 216-frame authoring clock. The bark shader clips by growth time on the visible, depth and shadow paths. Root strands advance from the jaw into the brow and the interwoven ground growth collapses towards the chest scar. The Warden palms brace while the torso rises. The camera, targeting circles and dummy return to the ordinary gameplay path after the cinematic.

- Blender 5.3.1 sources under Authoring/Source/pickle include RitualGrafts.blend and HeartwoodV2.blend. Authoring/Champions/pickle/ritual_grafts.py projects 16 runners onto the face and builds 96 cocoon branches. Use --publish after checking the staged bytes. The Warden authoring pass in warden2.py measured submillimetre wrist drift in the braced segment. Check ground contact in Play as well.
- Leafburst uses grain-textured wrapping roots, a clock around the actual 4.5 m blast radius, a warning pulse, two outward wakes, fractures and Unity particle debris. Heartwood uses impact-timed dust, chips and foliage. Shared match and practice effects use the same code. No attack inputs or damage changed.
- Review changes include earlier opening of the front boughs, smaller chips, asymmetric chin growth, clearing the targeting rings and reducing the white flash that obscured the victim. The first capture overran the cinematic while writing high-resolution screenshots. Editor frame capture now uses the recorded delta for match presentation and simulation when captureFramerate is set.
- Rootstock and Frontend checks passed. The isolated focused Unity Play run completed through Grown. Use FILM_SLOAN=1 with ChudSelect.Editor.AramReview.Automatic on the isolated project, followed by Blender -b --factory-startup -P Authoring/Champions/pickle/ritual_replay.py in the main project. Preview audio is an offline arrangement of the in-game cues. The editor ran without an audio device.

### Full isolated verification

Unity 2022.3.62f3 AramReview completed with PASS across ARAM, training and Cove. All five roster pixel checks passed. No shader compiler errors appeared in Review.log. Frontend checks logged 230 passes. The 11 live reports in Library/AramReview/Library/HeroVisual-*.txt sampled High Fidelity, D3D11, linear HDR, 4× MSAA, SMAA, four shadow cascades and SSAO via depth normals. Initial alerts identified the unused training pilot and the empty transparent Ben signals and Grimoire meshes. The follow-up audit filter compiled against the same editor assemblies and awaits a fresh in-editor scan. This test did not measure GPU cost or exercise the lower performance profile. Review [the frames](Previews/SloanAwakening.jpg) and [the 30 fps preview](Previews/SloanAwakening.mp4). Captures use the training profile name Daniel on the local Sloan avatar.

## Warden ritual and return

- The protected entrance now lasts 396 ticks (6.6 s), up from 276. The transformed combat window remains 1080 ticks and exit remains 104 ticks for both voluntary and automatic returns. Use matching builds for host and guest. The impact uses torso bone 27 with the blade crossing the midline 16 cm below its pivot. The cinematic moves from the branch hoist to the strike and the animated portrait. Grafts advance from mouth to cheeks and brows. The cocoon rides the carrier into the torso and the same blade geometry follows the Warden chest in combat.
- Blender sources HeartwoodV2.blend and RitualGrafts.blend are under Authoring/Source/pickle. The warden_model module adds finger hooks, knuckle cuffs, shoulder plates, supporting roots and the rib socket. Warden2 supplies 30 distinct motion layers plus the staged rise. The published creature has 18782 vertices and 37600 triangles. The wrist brace holds through poses 175–194. The facial graft pass measured full frontal coverage at pose 106. Jaw and eye light use the portrait shader.
- On release the Warden braces, opens its hands and descends below grade. Skin ownership changes inside the cocoon at pose 163 and return tick 24. The branches extract and throw the sword, then retract from their tips. Free flight uses gravity on the centre of mass from ticks 44–76. The blade lodges against the match ground plane until the two-handed pull at 91–96. No dynamic rigidbody, arbitrary terrain collision or scale-down transition. Check different floor heights when porting.
- Run Authoring/Champions/pickle/warden_audio.py to prepare the offline mix and clips. FILM_SLOAN=1 records AramAwake000..393 through the editor test. Run warden_replay.py via Blender after capture. [Player-camera review](Previews/WardenRitual.mp4) uses an offline sound mix and camera renders without GUI. [Contact sheet](Previews/WardenRitual.jpg).
- Unity 2022.3.62f3 isolated focused ARAM and training run passed. Reviewed the hoist, midline thrust, facial coverage, bracing, combat and return. The first shot obscured the mouth with the sword. The second pass uses an animated breastplate target and adjusted camera. No shader errors or checklist alerts in the final Sloan training report. Rootstock and all 231 frontend assertions passed after correcting the guest tests to follow the longer ritual. Live sound levels and every individual motion variation remain unverified.

## Held slam, Leafburst and Warden gait
- Hold primary to keep the raised pose until release. The authoritative simulation caps charge, suppresses sprint and allows slow movement. Release starts the downswing. The embedded Q window stays at 39 ticks. Rootstock checks a ten-second hold and the frontend checks host and guest state.
- F6 switches all Sloan cues together. Basalt preserves the first bank. The other nine banks use offline variations of project sounds. Cue choices and trims belong to their preset. Environment cues stay separate. [Preset UI](Previews/SloanF6.png) and [charged alternatives 02 through 10](Previews/Charged-compare.wav).
- The Blender march and charge use alternating contacts. Heartwood drives the gait from travel and emits ground effects without step camera impulses. Walk and run are 5 and 7.4 m/s. The return lasts 120 simulation ticks with ground impact at 68, a failed pull and a second heave.
- SapCurrent and BriarStroke add moving sword edge ribbons. Leafburst uses orbit strokes, leaf fans and particle release. Review reduced the bands crossing the body and moved energy toward the rim. WardenSurge uses a 2D noise source after the first review found a texture dimension mismatch.
- [Unity frame review](Previews/SloanHighlights.jpg) and [30 fps sequence](Previews/SloanShowcase.mp4). Isolated Unity FILM_SHOWCASE passed 905 frames. Side views 148 and 175 verified the raised hold. Reviewed shield at 259–351, Warden gait and attacks at 585–810 and extraction at 867–889. The review camera gets close to foliage on return. The preview has an offline mix, not a recording of live spatial audio. Rootstock, shared duel checks and 232 frontend assertions passed. Main editor left in Play.
- [Full isolated Unity review](Previews/SloanRegression.txt) passed, including SecondHold, blade edge 1.000, planted drift 0.000, Warden, Cove and training roster. Added BriarStroke and WardenSurge to checklist paths after launching this test.

## Variable slam, living breastplate and warning

- Reach is 4.9 m at the raised pose, then adds 3.3 m per second up to 11.5 m. Hold duration does not multiply damage or widen the hit. Aim, impact, HUD and host collision use the same function. The packet carries charge in the inactive tether wait field. Update host and clients together. Bot holds stay at 30 ticks.
- Blender source Authoring/Source/pickle/RitualGrafts.blend now stores a Sternum shape key on the existing 18,080 vertex cocoon. The GRF2 export keeps both shapes together. The carrier hands off to the chest bone across poses 163–189. Exit reverses the join across poses 9–24 before roots withdraw. No body scaling. Blender contact audit measured 3,449 vertices within 45 mm of the chest.
- Heartwood still lasts 18 seconds. Its segmented timer turns amber with three seconds left, with three heartbeat cues. The first 48 exit poses play over 96 ticks. Pose 68 plants the sword and 103 pulls it free. Control resumes at 168 ticks (2.8 seconds) after return begins. Protection covers the longer return. All ten Recall cues retimed in warden_audio.py and sloan_banks.py.
- Leafburst retains the ground radius. Its light, star trails, lancets and burst use a stabilized chest anchor. The explosion stays where it fired as Sloan moves on. Gameplay damage radius and Vinehook unchanged.
- Rootstock passed charge limits, eight hit boundaries and seven timed return checkpoints. Shared duels, isolated presentation compile and 235 frontend checks passed including a replicated ten metre hit, empowered follow-up and early return. Old Unity review expected a miss on the practice dummy. Now requires exactly one hit at a fixed seven metres.
- [Unity checklist](Previews/HeartwoodChecklist.txt). First review caught core bloom and high placement. Second review confirmed airborne cast and release, and a visible sternum through the rise and punches. Checked frames 533–540 for a progressive head reveal. A low wall near the landing obscured part of the sword and a short cluster of near sparks crossed the hood. Adjusted the return camera and spark distribution.
- [Focused Play test](Previews/HeartwoodReview.txt) passed all 1,205 frames, including two jumps, the manual hold and natural expiry. [Charge readout](Previews/AramWardenHUD175.png), [Leafburst](Previews/LeafFinal.jpg), [weave](Previews/HeartwoodWeave.jpg), [timer](Previews/AramWardenHUD1090.png) and [return](Previews/HeartwoodReturn.jpg). The new sword-side angle cleared the nearby stonework. Vegetation can still overlap the blade tip and the brightest few frames of the shield burst can overlap the target. Review was on High Fidelity. Performance-tier GPU timing and crowded fights remain unmeasured.
- [Gameplay clip](Previews/SloanHeartwood.mp4) uses the training camera and a front review angle for the active Warden. Six idle seconds omitted. Blender verified 1,025 video and audio frames at 30 fps. The offline cue mix does not verify live spatial audio. Main editor left untouched during Play.
- [Full isolated Unity regression](Previews/HeartwoodRegression.txt) passed ARAM, training roster and Cove on the final changes.

## Wildfall, slam and Forest audio

- Slam reaches 4.9 m at the raised pose and 11.5 m after 90 simulation ticks. The targeting arc, range readout, melee tests and fracture source all use the same clamped reach. Mouse sensitivity is 80% during the charging pose. Walking speed is unchanged. A world-space cracked seam, lifted sides, dust and chips follow the accepted shot. No physics geometry changes. The first camera check lost the fracture behind the target. Added a directional travelling accent and [verified it from above](Previews/SlamFracture.jpg).
- The return now lasts 240 ticks, including the protected recovery. Cast and active life are unchanged. Rebuilt the backward fall on the Warden skeleton in Authoring/Source/pickle/HeartwoodFall.blend (warden_fall.py, 113 samples). The Blender check measured a 21 degree peak elbow step. Ground probes, wrist IK and damped rebounds adjust the authored collapse. This is a presentation adjustment, not network physics. Collision-free surfaces use the nominal floor.
- After the woven plates open, distinct support branches release the body and blade at ticks 56 and 72. Sloan pitches down at 96, the blade strikes at 111, hands brace and pull at 142–209. HeartwoodFall uses 16 joint anchors to coil the roots over the spent body. Shader decay and full-size burial replace the creature. The silhouette plants use their own 160 slots, independent of the footstep trail. The ARAM mask is baked from ParishStone texture coverage by parish_grass.py. The ford was dry of plants in the mask sample. Dense plant coverage and unusual slopes still need map-wide gameplay testing.
- Authoring/Champions/pickle/forest_foley.py with --publish is the replacement sound generator. Do not run earlier publication scripts over these banks. Kenney Impact Sounds and RPG Audio CC0 originals and licenses live in Authoring/Source/pickle/Field. Reference reading included the ESA interview with Hideki Hosoi and A Sound Effect on transmodality. No soundtrack or game samples. Each F6 bank has 58 cues plus Hit and Miss. The previous 508 WAVs were archived in Library/SloanPrior before replacement. Compatibility aliases remain on disk and can also be heard by systems sharing those resources. [Listen to the demo](Previews/Forest.wav) and [the ten charged contacts](Previews/TenSlams.wav).
- All 600 content hashes unique. Highest measured simulated mono peak was 0.908 after trimming layered contacts across 60 combinations. Rootstock, shared duels, isolated C# and 235 frontend checks passed. [Hero visual checklist](Previews/WildfallChecklist.txt). Live spatial playback and GPU timing were not measured.
- [Final focused Unity test](Previews/WildfallTest.txt) passed after 1,248 frames of controlled input. [Fall](Previews/Wildfall.jpg), [tether break and landing](Previews/SloanDrop.jpg), [reclamation](Previews/reclaim.jpg). The first pass had nearly vertical supports in front of the body. The second bowed them away, changed the camera and added the coiling tethers on the fallen skeleton. The wide blade briefly overlaps the upper body from this angle. A camera against different geometry can still be occluded.
- [Full isolated Unity regression](Previews/WildfallRegression.txt) passed for the roster in ARAM, training and Cove. [Gameplay capture](Previews/SloanWildfall.mp4) uses an offline bank 05 cue mix, six idle seconds cut, 1068 verified frames at 30 fps. Main editor session left untouched.

### Sword wake baseline
Worker captures pickle-00281-224624694 and pickle-00284-224625028 in Library/AramReview/Library/ChudTools show a thin, pale edge from behind. Check foreshortened wake visibility, disappearing contact during hitstop and readability of charged versus regular strikes.

### Leafburst ward • jade pinions
Matched Unity training baseline in Library/AramReview/Library/ChudTools at pickle-00100-224621581.png and pickle-00185-224623016.png. Main risks were icy blue shield against blue fog, pale particle overlap hiding the torso and red leaf debris obscuring the radius. CanopyWard now folds eight green-gold blades behind the sternum, with staggered growth and directional release from the host burst serial. LeafburstWard kind 11 provides shifting enamel faces and antialiased gilt veins through the existing shared draw. Reduced outer brush overlap and broad debris. Inspect C at 12, 100, 175, 185 and 195 ticks. Live guest, enemy team tint, overlapping casts and GPU cost remain for review.
Isolated Unity review Library/VfxReview/Second/c2.png through c5.png verified the jade fan, gold warning and burst. First captured stale assemblies due to a missed recompile. Second showed conspicuous paired tips, a busy centre and similar-shaped release leaves. Follow-up reduced paired height, biased intensity to outer edges and curved release trajectories.

### Upheaval fracture crowns · 2026-12-18
- StoneCut passes the index of each existing ground fracture into UpheavalCrown. The existing dynamic mesh carries swept emerald pinions with split edges and amber splinters. Each front samples its own lifetime. The additional geometry is capped at 298 vertices per active front, up to six fronts, with no extra draw pass. Grounded effects inherit the contact and height conditions. Combat timing and input are unchanged.
- Integration owner's bridge captures Library/VfxReview/Before/q3.png and Second/q3.png showed the new split silhouette but excessive white fill against the ground marker. The follow-up reduced core luminance and stroke width, increased height and opened the centre. Unity Mono compile of the geometry helper against the engine types and a stub passed. Final in-game assessment is with the integration owner. GPU timing, ARAM overlap, guest and side-on views are outstanding.

### Sword wake iteration · 2026-12-18
Inspected Library/VfxReview/Before and Second at a1–a3 and b1–b3. First used stale assemblies. Second showed the original ribbon disappearing when viewed along the swing plane and a distinct but still thin gold arc on impact. Increased the rolled wake and lifted its outer strands, extended history from 13 to 17 samples and narrowed the hottest shader edge for a saturated green and amber base. The same mesh carries up to 891 sweep vertices. The isolated Unity Mono compilation passed after revision. Verify motion through sharp reversals in crowded fights. Guest view and GPU cost remain unmeasured.

### Sloan VFX integration · 2026-12-18

Shared StoneCut now emits world-space SapFire splinters from the accepted ground contact, advancing charged furrow and each Upheaval front. One lazily created Unity ParticleSystem per wielder, capped at 144 particles with its own URP shader. No combat rule or hit timing changes. Reviewed exposed silhouettes, washed-out highlights and camera occlusion as failure cases. See Authoring/ChudTools/SloanVfx.ps1 for reproducible inputs.

Isolated Unity 2022.3.62f3 training comparison in Library/VfxReview/Before, Second, Third and Side. First was stale after sync and discarded from decisions. Fresh launch for each subsequent revision. Third confirmed revised brighter sword arc, gold against jade, reduced flare overlap on C and separated Q fronds. Verified C jump, slam sparks, forward fracture and dissipating debris from 55 degrees. VFX Studio listed SapFire on a ParticleSystemRenderer. Final 1053 combat ticks reached five hits and 1210 damage. All five roster contact tests passed. No checklist flags or worker log shader errors. Main-thread p95 16.99 ms in this editor capture, not a GPU budget. The dummy hides part of the near Q front from behind. ARAM crowd, guest and low-tier GPU reviews outstanding.
Third/c5 showed the release fan curling back on itself, and Side/c3 showed oversized chaff overlapping the hood. Corrected leaf normals from the curve derivative, continued the animation clock through detonation and reduced chaff diameter. Replaced pixelated range dashes with 24 thread-and-seed bays on the existing countdown mesh, extinguishing one seed per 125 ms.

### Charged release wave
The StoneCut impact mesh now carries one forward crescent with two delayed lower echoes. Its centre moves linearly from two metres to the charged reach over PickleCombat.SlamWaveTicks. Crack sections heave on their arrival tick. The SapFire emitter uses the same distance schedule every third tick and at the endpoint. Q geometry is unchanged. New geometry compiled against a Mono stub. Integration owner controls the shared timing constant and Unity checks. Third/q3 and Third/q4 under Library/VfxReview now show the revised jade Q body and narrower rims.

### Side-view sword and Upheaval pass
Library/VfxReview/Third and Side showed a strong front-view silhouette but a flat orange ribbon with a broken edge in Side/b1.png. Reduced cross section folding, cut channels through the fill and moved jade and gold pulses along the edge using the blade animation clock. UpheavalCrown now folds into depth and uses separate shader branches for normal and empowered front veins. No additional draw pass. Independent D3DCompiler 47 fragment syntax check with URP helper stubs passed. The temporary C# check passed using a local stand-in for concurrent work on PickleCombat.SlamWaveTicks. Full Unity testing, guest and crowded views and GPU cost remain with integration.

### Charged front timing
BriarEffects uses PickleCombat.SlamWaveTicks for the leading gold arc and the splinter schedule. The first crest begins at two metres and ends at the charge-adjusted limit on tick 15. Two dimmer green arcs lag by two and four ticks. Clamped the early angle before Asin because the initial radius is smaller than the nominal 2.7 m half-width. The last patch receives all 13 recovery ticks, then the presentation slot clears. Live timing review remains with integration.
Gauntlet1/c5 confirmed the revised release geometry and thinner chaff. Added 24 staggered, side-weighted glints along the outer wave using the existing star shader after the initial blast. The delayed envelope begins at 0.32 s, ends before the existing 1.05 s lifetime and leaves the contact phase unchanged. Inspect ticks 213–232 in the next integration pass.
Library/VfxReview/Ripple1.jpg and Gauntlet1.jpg showed a bright white forecast obscuring the actual impact. The follow-up removes the filled strip, rear edge and threshold marks at contact. Sage rails shorten behind the wave and the fine gold cap fades through tick 17. Hostile telegraphs retain orange. Unity Mono compilation passed without stubs. Integration owns final Play comparison.

### Traveling charged slam and second VFX review

SharedBattle and PickleCombat now resolve the charged auto against the advancing front. Blade contact covers the first 3 m, then the crest progresses from 2 m to the charge-adjusted limit over 15 ticks. The two echoes are cosmetic. Targets can take one hit per slam, with 22 ticks of lift versus 27 and 42 for Q. Normal swings retain their damage and timing. Shared training, lane and host use the same hit geometry. An immediate embedded Q keeps the original slam path. Protected opponents take no hit and structures and the boss do not launch.

Sampled all six videos of the supplied Genshin Impact VFX reference playlist for shape, spacing and decay. Applied a broken wake, trailing glints, separated strokes, less uniform fill and offset bursts in Sloan's own palette. No external art or audio imported. Revisited Gauntlet1 and Ripple1 after the first Play pass. Removed the opaque rectangular impact outline and revised the crest to break at unequal heights. Gauntlet2 confirmed the receding rails, post-burst glints at C220 and flowing auto and Q strokes. Ripple2 confirmed the ten-metre target remains untouched until the crest arrives. Local sheets under Library/VfxReview. Final visual scan Heroes-b1e269058aa74c75bb43388aeff3e815.txt had no review flags for that session. 1052 editor samples, main thread p95 15.53 ms. Crowded live ARAM, GPU costs and remote visual smoothness remain unverified.

Ran Authoring/Champions/pickle/Verify.ps1, Authoring/Frontend/Check.ps1 (236 PASS) and Unity Combat Sandbox VerifySlam. These cover near/far contacts, extended reach, embedded Q, marks, single hits, guarded targets, structures and host/guest replication. Run Authoring/ChudTools/SloanVfx.ps1 on a fresh paused pickle worker to compare.

## Stone sword listening pass and charged marks

The charged crest applies two marks once per eligible victim in PickleCombat and SharedBattle. The five-mark burst still spends five and carries surplus. RootstockChecks starts with four and verifies one remaining mark, one second of root and 125 bonus damage alongside the 330 slam. CombatLab checks two marks at both ends of the wave, with none on the tower, protected or out-of-range targets.

[Before](Previews/BladeBefore.wav) and [after](Previews/BladeAfter.wav) are eight-second scripted dry Basalt mixes. One miss, two contacts, a hold, release and empowered Upheaval. Both use the revised cue schedule to isolate source changes. The initial reference was [Ruins Greatsword at 55 seconds](https://www.youtube.com/watch?v=hOM7TZsKmaI&t=55s). Short air compression leads into distinct, staggered stone impacts with debris trailing off. Other linked excerpts included music and commentary. No game audio was extracted. See [Ghost of Tsushima sound design](https://www.asoundeffect.com/ghost-of-tsushima-sound/) for the approach of separating weapon motion and target contact.

Blender forest_foley.py calls forge.py with CC0 source recordings listed in Authoring/Source/pickle/Foundry/SOURCES.txt, including auditions. Use -- --publish --sword-only to update 23 cues per preset and their existing aliases. Some cues are shared with other abilities. Set SLOAN_LISTEN to an output WAV path for SloanBankChecks, with SLOAN_STAGE=1 only when testing the staged render. Published dry checks passed 600 slots and 60 mono combinations, peak 0.780. The installed bank renders a byte-identical BladeAfter. Live spatial balance, output hardware and busy team fights remain unverified.
Unity 2022.3.62f3 muted review Motion-20261218-232724-141.json passed hold, release, empowered Q and VerifySlam after importing audio. A concurrent brace edit introduced a name collision. Renamed the block-local rotation in BriarRig and reran isolated compile, Rootstock, duels and 236 frontend checks successfully. The worker snapshot predates the brace fix.

### Shared guard review · 19 December 2026

Inspected the sword raise and release at 55 degrees, all three binds and the return to orbit. The off-centre guard preserved X and Z through the next round. See [arena footage](../../Previews/Blocking/Arena/Guard.mp4), [defenders](../../Previews/Blocking/Arena/Defenders.png), [Play](../../Previews/Blocking/Arena/Play.txt) and [Edit](../../Previews/Blocking/Arena/Edit.txt). Solo bridge captures, normal forms only. See the [integration log](../../../MIGRATION.md) for coverage and outstanding multiplayer checks.

### Shared combat art pass

Connected Heartwood shoots, blade brushwork, canopy countdown, dry leaves and heartbeat overlay. See [source, Blender studies and checks](../kaiser/CrickVFX.md#textured-combat-art-revision). Standalone compilation passed. Muted Unity review remains with the integration owner.

### 19 December · Shared guard pass

See MIGRATION.md at project root and Docs/Previews/Blocking/EnemyGlint for rules, paired Unity evidence and open issues. Guard clears early blade and throw anticipation in the host kit and rendered pose. Loopback checks covered Upheaval and basic cancellation. No new sword attack became blockable.

### 20 December · Guard contact

The catch travels slightly along the mid-blade under pressure. Inspected Chomp, swing and slam on Sloan in Sword16. Practice checks also passed release, a missed slam and exhaustion. See the root migration log and Docs/Previews/Blocking/WeaponContact for Unity evidence and remaining visual spacing limitations.
