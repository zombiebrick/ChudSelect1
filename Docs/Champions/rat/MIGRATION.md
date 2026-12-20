# Daniel preview · 16 December 2026

Compared the working Daniel21 copy against the supplied original by SHA-256. Rendered the existing nape and groom baseline. The temple shows a dark rim and the skull meets the back at a sharp angle. Testing wider rooted cards and a raised shoulder transition. All changes are isolated from Unity.

## Independent Blender iteration

[Comparison and frame scrubber](../../../Authoring/Champions/rat/compare.html) · [Editable Flow.blend](../../../Authoring/Champions/rat/Flow.blend) · [Audit](../../../Authoring/Champions/rat/audit.json)

1. Base uses the working Daniel21 copy and the existing nape.py and groom.py passes. The working and original Daniel21 SHA-256 was C131DEE65B037672D04AB7EC8CABBCE381BA80A48D932EE511B4F671B3BD22E4. Reference gait.js informed diagonal contacts and critters.js informed ear offsets. comboTest.mjs describes legacy combat. The current free Q and slash autos remain untouched.
2. Study raises the upper trunk between the shoulders and sweeps the rear head cards into the nape. It widens the temple fibers and curls the upper ears. The first render showed coarse temple edges and low ear tips.
3. Flow retains 52% of the additional temple adjustment and 72% of the ear curl. The sculpt applies identical offsets across the basis and six keys, leaving the photographic face projection, UVs, colors and weights alone. The dark border remains partly visible by the whiskers. The final stills use frame 1 of the new action, so the pose differs from the base.
4. Study_Daniel_Flow runs in place for 24 frames at 60 fps with a duplicate key at 25. Each paw moves at constant speed in stance for 38% of a cycle. A cubic return matches the outgoing velocity. Shoulder and hip compression lead a smaller head motion and asymmetric ear follow-through. Tail bones remain available for runtime physics. The camera crops the tail to emphasize the head and feet.

## Rebuild from project root

Use Blender 5.3.1 and Node with node:zlib crc32. Save manual variations under a separate name first. These commands regenerate only the rat previews, including Flow.blend.

~~~powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$dir = 'Authoring/Champions/rat'
foreach ($pass in 'base','study','flow') {
    & $blender -b --factory-startup --disable-autoexec -t 6 Authoring/Source/Daniel21.blend --python-exit-code 1 -P "$dir/preview.py" -- $pass
    if ($LASTEXITCODE) { throw $pass }
}
& $blender -b --factory-startup --disable-autoexec "$dir/Flow.blend" --python-exit-code 1 -P "$dir/check.py"
if ($LASTEXITCODE) { throw 'Audit failed' }
node "$dir/package.cjs"
~~~

## Verification boundary

Inspected Cycles stills from all three passes and sampled frames 1, 5, 9, 13, 18 and 24. Reopened Flow.blend in background Blender. All 60 pose matrices matched at frames 1 and 25. Maximum vertical stance error at paw bone origins was 8.95e-8 units or less. Maximum weight sum error was 2.99e-8 or less. All 18 tail bones stayed locally at rest. Checked 121,017 vertices, 11 material slots, seven key blocks and nine retained RAT_ actions.

No publishing, FBX round trip, Unity refresh, Play mode or gameplay tests. The action illustrates motion for RatGait review. Applying it on top of the runtime leg solver could double the motion. World-speed foot sliding, toe penetration, ear clearance in other actions, live coat shading and tail response still need coordination review.

## Lantern Quay · Daniel training presentation

The follow-up requested a matching champion folder and in-game visual changes. New runtime work lives under Assets/ChudSelect/Champions/rat. Existing Daniel files, saved scenes, settings, source evidence and the live character FBX remain untouched. [Art direction, technical references and URP review](LOOK.md).

DanielHarbour registers for RatTraining scene load and attaches to TrainingPlayer. It hides old yard and target renderers at runtime while retaining gameplay colliders. The effigy follows the moving target. The 44 m deck preserves the 21 m movement boundary and the y=0 floor. Five arch sections and eight distant reef sections have independent bounds for Unity frustum culling. The custom Brine, Squall and Sedge shaders handle patina, water, ember light, moving clouds and camera-facing reed silhouettes.

The main swing arc spans 12.18 m at full extension with 2.12 m of height change. Four diagonals reuse the existing nonrepeating direction selector. This isolated presentation pass adjusts the sampled arm and cosmetic rotation and replaces the three trail paths in LateUpdate. The attachment relies on the existing Swing • arc and CheeseProp • carry names. The cosmetic uses the original geometry with weathered steel, copper and leather finishes. Damage, timings, free Q, C, physics-only tail and hit detection are unchanged. The cosmetic reed cut uses the same 6.4 m and 0.22 cosine thresholds. It drops to stubble, starts returning at five seconds and fully regrows at eight seconds. No networked destruction or structure damage.

HarbourLook layers wind over RatGait movement while retaining the existing property block and ember signal. The Blender close-up holds the stride pose still and applies the tip deformation independently. The 40 frames moved 33,675 tips with a maximum displacement of 0.05775 m and 87,342 pinned vertices. The Blender stills approximate the camera, reeds and reach using the separate Flow study. They do not include the live URP grade, HUD, actual swing animation or game shaders.

### Standalone checks

Blender 5.3.1 reimported the staged and Unity-side FBX. The final 16 meshes contain 58,008 triangles, down from 79,520 before the final optimization. All passed boundary and winding checks. The 216 reed clumps add 5,832 triangles in one mesh. The angle and height checks cover all four arc paths. The standalone Unity Roslyn compiler accepted the Daniel folder together with Runtime. The Windows SDK FXC compiler accepted all three vertex and fragment programs against the installed URP headers and the Brine cascaded shadow variant. The sandbox denied Blender thumbnail and extension cache writes outside the project. Local saves and renders completed.

Unity refresh, Play mode, shader import, post-process appearance, culling statistics, input timing and GPU performance remain with integration. Check the active RatTraining scene, resource names, volume layer and palette after refresh. Review camera-dependent effects on every tier. Confirm the orientation of the effigy and arm and check the grass reset, tail, skin, lighting, inventory and portrait. No shared files were moved or edited.

### Reproduction

Run from the project root. The Blender build regenerates the editable scene and staged previews. Save manual variations separately. Inspect play.png, detail.png and audit.json before updating the two champion resources. Keep existing .meta files. look.py and wind.py depend on the earlier Flow.blend.

~~~powershell
$dir='Authoring/Champions/rat/Harbour'
$assets='Assets/ChudSelect/Champions/rat/Resources/DanielHarbour'
$blender='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$dir/build.py"
& $blender -b --factory-startup --disable-autoexec "$dir/LanternQuay.blend" --python-exit-code 1 -P "$dir/look.py"
& $blender -b --factory-startup --disable-autoexec "Authoring/Champions/rat/Flow.blend" --python-exit-code 1 -P "$dir/wind.py"
node Authoring/Champions/rat/package.cjs --wind
# After visual review, copy only the approved mesh and mask.
Copy-Item "$dir/LanternQuay.fbx","$dir/Patina.png" -Destination $assets
& $blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$dir/inspect.py"
node "$dir/shaders.cjs"
~~~

### Reef import correction and final checks

A read-only check of the open editor log found discarded self-intersecting reef polygons on the earlier import. Reduced the vertical jitter of the final rock layers and triangulated in Blender during export. Run inspect.py with -- --stage before copying to check staged geometry. Reimported the corrected Unity-side bytes in Blender and confirmed all 58,008 triangles have positive area with no boundary or inconsistent edges. Normalized shader line endings. Standalone compilation passed again for the final three C# files with Runtime and all six shader stages. A new Unity import and Play capture of this final revision are pending with the coordination chat.

## Fallow Court · 17 December 2026

[Research, render comparisons, settings and reproduction](FALLOW.md) · [3840 × 2160 Blender plate](../../../Authoring/Champions/rat/Harbour/Fallow/Court4K.png) · [Gust animation](../../../Authoring/Champions/rat/Harbour/Wind.png)

The art pass replaces the visible quay, regular arcade and repetitive cliffs at runtime with meadow paths, fieldstone, leaf litter, lantern shrines, climbing ivy, maples, firs, a traceried abbey window and two distant church silhouettes. Added a cloud and sun sky, directional height haze, shadowed grass, contact shading and eight pools of lantern illumination. Lowered and tilted the ordinary chase framing to reveal more distance. Camera-local shafts, ambient particle systems and hit, sprint and ember accents are integrated. No changes to common files, controller input, combat, collision, saved scenes or project quality settings.

The stowed prop moves up to 0.172 m farther along the dorsal normal, fading the correction at the palm. Gust now moves the free ends from shader time independently of gait. Added an editor-only read-only count of Unity's imported tip alpha and a runtime shader-name log. The latest stationary-body Blender wind reproduction measured a maximum tip displacement of 0.09797 m across 40 frames. All 87,342 non-tip vertices stayed fixed.

The published Fallow mesh and four textures match the staged files byte for byte. Blender reimport checks passed. Standalone C# checks passed both with and without the editor defines against Unity references. Standalone FXC passed 36 stage and shadow-variant compilations across eight shaders. Earlier editor logs confirm the previous harbour import only. The final revision has not been refreshed or tested in Play mode by this chat. Coordination still owns import, console, Play mode capture and profiling. Verify shader and tip diagnostics, stow clearance, camera readability, the no-HDR fallback, alpha-tested shadows, smoke and particles, and the existing Daniel regression sequence. Local Blender saves succeeded despite sandbox restrictions on external thumbnail and extension caches.

## Daniel presentation • 17 December 2026

[HUD layout proof](../../../Authoring/Champions/rat/Harbour/Dial.png) · [Dry audio reel](../../../Authoring/Champions/rat/Harbour/Daniel.wav) · [Stationary Blender coat](../../../Authoring/Champions/rat/Harbour/Wind.png)

Authorized Daniel presentation integration only. No edits to the combat simulation, pack artwork, flight path, portrait camera, Rush cinematic, saved scene, shared settings or PortReference. The original synthetic speech files remain on disk for preservation. RatAudio now loads only the listed effects and the new DanielFoley directory. Expect voice=False in TrainingCheck. No replacement spoken performance was available.

The updated groom moves in shorter local waves with a 0.021 m ceiling. The 40-frame Blender proof found 0.020824 m maximum displacement across 33,675 movable tips with 87,342 pinned vertices fixed. Hone shades the wide diagonal sweep with a narrow core, broken trailing filament and traveling glint. Loam adds inward soil fans at plunge and outward ground spray with staggered columns on impact. Ordinary underground travel stays in place. The quiet 0.15 s exit bypasses both explosion triggers.

The dial uses RatNicotine timing constants, gold at 1.32 ± 0.19 s with mint inside 39.5% of that tolerance. Round count seal, tapered bars, new signed masks for four glyphs and diamond bezels. The standalone proof uses the actual slot and timing methods with substitute text rasterization and example values. Rebuild from project root with node Authoring/Champions/rat/Harbour/insignia.cjs and run dial-proof.ps1 in that folder from the project root.

### Audio sources and checks

CC0 selections from OpenGameArt, preserved in Authoring/Champions/rat/Harbour/Foley. StarNinjas [20 Sword Sound Effects](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes) supplies the ten attack takes. Almitory [Digging Underground](https://opengameart.org/content/digging-underground) and themightyglider [Shovel Sound](https://opengameart.org/content/shovel-sound) supply the bed and debris. mikeask [Breathing Tired](https://opengameart.org/content/breathing-tired) supplies inhalation and two rasps. The mixes also use existing project effects. Rebuild with Blender in background using --factory-startup --disable-autoexec --python-exit-code 1 -P Authoring/Champions/rat/Harbour/mix.py. This writes 16 WAVs and a dry reel. The tunnel folds a one-second overlap into the loop and matched endpoints in the PCM check. check-foley.ps1 passed 10,000 draws using the actual runtime selector with no adjacent repeats or repeats within a ten-take bag.

Standalone Unity-reference compilation passed with editor defines enabled and removed. FXC passed 40 shader stage and variant compilations including Hone and Loam. The coordination chat retains Unity control. Import, actual audio balance and overlap during Rush, runtime HUD scale and legibility, slash visibility, particle load, reset, quiet versus explosive exits and tail and handoff regression checks remain unverified in Play mode.

## Daniel feedback pass • 17 December 2026

[Reticle proof](../../../Authoring/Champions/rat/Harbour/Reticle.png) · [Feedback reel](../../../Authoring/Champions/rat/Harbour/Feedback.wav)

The late chase camera moves to the right about 1.2 m at default distance and converges on the previous aim ray near attack range. The offset eases away for the R channel. Combat origin, aim, Q timing, invulnerability and movement stay unchanged. The reticle shows Q availability in range, cheese, windup contraction, recoil, contact and the normal two-second burrow countdown. Confirmed Chomp results persist for 0.66 s through the following slash. An empty bite folds away, while a landed one compresses, flashes and throws two fans of chips. The single training target supplies the demonstrated damage number. With multiple victims LastDamage is the last hit and ChompStacks the highest stack count. Future network events should carry per-target values.

Eight new mixes augment the 16 previous clips using the existing project effects and the credited recordings above. Rebuild with the same mix.py command. Feedback.wav is a dry sequence of swing, contact, stacked bite, pack, wheel, inhale, channel, launch, abbreviated pulse and crash. C hand motion and sparks use strike times of 0.79 and 1.00 s. Successful confirmation gates the flame. The wheeze now fires on entering withdrawal, with no random repeat. The underground bed attenuates before the two-second deadline and stops quickly on early exit. No change to the pack model or Rush cinematic.

RatAudio defaults to local ownership for TrainingPlayer. A future replicated remote actor should use new RatAudio(actor, false) and supply ordered authoritative states to Show. Remote playback uses positional attenuation to 26 m for external cues including swings, contact, bites, footsteps, coughs, lighter strikes, ignition, burrow, channel and Rush. Owner-only cues include confirmation, timing, heartbeat, packet, draw, withdrawal and quiet surface feedback. This is presentation routing only. There is no network transport or remote actor binding in the training scene.

Standalone editor and player define compiles passed. Harbour/check-feedback.ps1 ran the actual mixer against substitute audio sources in both ownership modes including misses, repeated frames, interruption, withdrawal, quiet exit and loop cleanup. check-foley.ps1 passed 10,000 draws. dial-proof.ps1 rendered the four reticle states using the runtime methods with substitute graphics and sample values. The existing Library result predates this change. No Unity control, scene changes or player build here. Coordination still needs to check import, actual camera clearance across zoom and pitch, Q at 0–3 marks, lighter and portrait alignment, volume, Rush audibility, particle visibility, training regressions and eventual multi-client playback.

## Daniel impact, pivot and shoulder camera • 17 December 2026

[Chomp sound](../../../Authoring/Champions/rat/Harbour/Chomp.wav) · [Normal speed](../../../Authoring/Champions/rat/Harbour/Bite60.png) · [Quarter speed](../../../Authoring/Champions/rat/Harbour/Bite15.png) · [Contrast and impact proof](../../../Authoring/Champions/rat/Harbour/Reticle.png)

The Q mix drops both the confirmation tone and glass texture. The main contact and a second lower tear 46 ms later use AntumDeluge's [Apple Bite](https://opengameart.org/content/apple-bite), CC0, with the project impact underneath. The recording is in Harbour/Foley/apple_bite.ogg. mix.py builds the two runtime clips and a short dry preview.

DanielBeat samples a 50 ms visual hold on a successful Q after the existing 150 ms dodge window. The clip, head movement, squash and projected teeth share the contact clock. The follow-through catches up inside the original 295 ms attack. A miss skips the hold and the localized rays. Gameplay, input, movement, cooldowns, camera orbit, tail and global time continue. The original Daniel21 Jaw action curves exist but there is no corresponding vertex group in the source mesh. Daniel uses Head, Muzzle, Snarl and the chest with the existing separate incisors on the victim. The standalone Blender previews show these added offsets on the Flow groom in isolation, without the Unity attack mixer or victim. Render bite-preview.py against Flow.blend then run node Authoring/Champions/rat/package.cjs --bite. No FBX, pack or scene replacements.

The camera design takes cues from Unity's [Cinemachine shoulder rig](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/CinemachineThirdPersonFollow.md) and [Opsive's primary and secondary camera responses](https://opsive.com/support/documentation/ultimate-character-controller/camera/view-types/included-view-types/third-person/). Also reviewed the [Invector listing](https://assetstore.unity.com/packages/tools/game-toolkits/invector-third-person-controller-basic-locomotion-template-59332). No vendor packages installed or code imported. The existing raw aim ray drives convergence, while travel, turning, spring impulses, sprint distance and zoom affect the lens. A sphere sweep against eligible scene colliders retracts the arm with damped recovery. Decorative meshes without colliders cannot occlude that sweep. The R channel keeps its own camera. The stationary pivot transfers weight and alternates rear contacts using the existing leg solver, bounding foot yaw error at 34 degrees while simulation yaw stays immediate.

Standalone editor and player define compiles passed. check-beat.ps1 verified the contact and miss clocks. check-feedback.ps1 confirmed Q plays bite and crack without the confirm sound in owner and remote modes. check-pivot.ps1 exercised both directions across yaw wrap and settled at 30, 60, 120 and 144 fps. Peak isolated camera impulses were 0.221–0.225 m for the maximum test input. check-foley.ps1 passed 10,000 draws. The reticle proof uses substituted drawing and a centered sample impact. The game projects the burst at the victim.

Coordination retains Unity control. Verify actual scene occlusion and zoom, transition back from channel, rapid reversal, standing foot contacts, tail, Q closure with the full clip blend and live audio balance in Play mode. No editor refresh or game build by this chat.

## Free orbit, shared reach and paired hitstop • 17 December 2026

[Impact mix](../../../Authoring/Champions/rat/Harbour/Chomp.wav) · [Reticle proof](../../../Authoring/Champions/rat/Harbour/Reticle.png) · [Sound credits](../../../Assets/ChudSelect/Champions/rat/Resources/DanielFoley/ChompCredits.txt)

The camera now orbits independently of the stationary model. Camera-relative input determines travel, and the model turns toward travel at up to 960 degrees per second. Attacking commits the body to the strike direction. The shoulder uses camera yaw and the horizontal focus converges at melee reach during normal play. Follow damping acts on the lens, with immediate input aim. The indicator follows the cast direction and locks during windup.

AutoRange and BiteRange now share 6.4 m. Both include target radius. Q retains its narrower .42 cone cosine, 9-tick dodge window, damage and 0–3 stacks. A common predicate handles preview, slash and resolved bite, including round-off at the exact edge. With explicit permission, updated the two Daniel test scripts for entry, exit and max reach.

A landed Q pauses the local training duel for 85–115 ms depending on consumed stacks. The controller stops stepping both participants and their poses, including target patrol. The camera, audio and emitted particles continue. Input is read while held. There is no global time scale change or replay of paused simulation time. The existing local compression remains for the first three ticks of recovery. Do not carry this training clock into network authority. A multiplayer implementation needs a replicated hit event with presentation holds on both actors. A miss continues normally.

Replaced the apple mix with two Freesound recordings. [Crunch by qubodup](https://freesound.org/people/qubodup/sounds/816237/) is CC0. [blip 2.aif by tim.kahn](https://freesound.org/people/tim.kahn/sounds/15405/) is [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Trimmed, pitched, layered with percussion, synthesized low end and a venom hiss. Include ChompCredits.txt in release credits. The new green rays, droplets and mist are cosmetic.

Standalone Roslyn builds passed with editor defines, player defines and Daniel's training checks. Harbour/check-orbit.ps1 runs RatCombatChecks plus orbit, travel, locked aim, hold duration and reset checks against the Unity managed assembly in Mono at 30, 60, 120 and 144 fps. Audio, beat, pivot and 10,000-take tests passed. Auditioned the new mix and inspected the HUD proof. Unity import, live dodge, actual character and dummy freeze, camera feel, framing, input and shader appearance still need coordination's Play mode check. No editor control, scene save, FBX replacement or network changes.

## Stances, running dive and slam • 17 December 2026

[Standing](../../../Authoring/Champions/rat/Harbour/Squat01.png) · [Transition](../../../Authoring/Champions/rat/Harbour/Squat07.png) · [Crouched](../../../Authoring/Champions/rat/Harbour/Squat13.png) · [Crawl cycle](../../../Authoring/Champions/rat/Harbour/Crouch60.png)

Hold X or either Ctrl to crouch. Standing and walking enter the biped squat. Entering from an active sprint with movement held selects a four-paw crawl until release. Both stances use the source 54% pace and suppress sprint. The training capsule shrinks to 65% height with its base anchored. Camera height blends down by 0.45 m. The rig uses planted paw IK, shorter steps and reduced lift. Ordinary jumps clear the crouch and holding resumes it on landing. The local HUD shows stance and contextual controls.

Moving E uses normalized movement for its launch and advances the leap immediately on the first eligible cast tick. The moving pose skips preparation. Direction stays locked for the four-metre leap. Stationary E still follows aim. Existing cooldowns, busy channel rules, direct bury and the two-second underground travel remain.

New combo requested by the player. E into a tunnel, Space for a jump exit, then press X or Ctrl before landing. Early input queues during the first 0.14 seconds of lift. The descent commits to a point over 0.18 seconds. On landing a 3.2 m radius plus target radius cancels airborne or buried states and stuns living targets for 0.8 seconds. These are initial tuning choices. No extra damage was added to the eruption. The training target cannot patrol while stunned. Added a ground telegraph, ring, dust, sparks, overhead stun animation, camera response and sound layers. Normal jumps, quiet exits and unrequested hyper contacts do not arm the slam.

Blender studies are in Harbour/UprightCrouch.blend and Harbour/CrouchStudy.blend. Use squat.py and crouch.py with Flow.blend, then node Authoring/Champions/rat/package.cjs --creep. These isolated previews demonstrate the poses. Runtime uses procedural motion on the existing animator and physics tail.

Standalone builds passed with editor defines, player defines and training test sources. check-orbit.ps1 passed the full RatCombatChecks and new crouch, sprint transition, first-tick lateral launch, locked direction, slam radius, stun expiry, interruption, ordinary jump, quiet exit and no-follow-up checks. Audio, impact and pivot harnesses passed. The coordination chat still owns Unity. No scene save or Play run here. Check live stance blending, capsule clearance near solid geometry, tail contacts, camera and slam presentation in training. The stun currently gates the Daniel training target. Shared multiplayer actor integration remains outside this pass.

## Mid-jump E continuity • 17 December 2026

E used to clear Jump and Height and substitute a ground launch. The air path now keeps the original 0.72 second jump clock through the apex and descent, including E on the last airborne tick. Daniel carries his horizontal velocity, can accelerate from a stationary jump and steers toward the committed movement direction. The ordinary leap animation pitches forward only on descent. Airborne E does not grant extra invulnerability beyond the normal 0.45 second approach. The existing Land resolution runs once at ground contact for tunnelling or direct bury. Air entry sound and particles use a contact counter to avoid premature ground effects or duplicate landing audio. Grounded E still uses its separate four-metre launch.

The standalone Unity managed harness in Harbour/OrbitCheck.cs exercised every one of the 44 possible jump ticks against an ordinary jump, checking height, velocity after release, delayed contact and a subsequent Space exit. Standing jump E, direct bury, the sprint launch, crouch and slam regressions, RatCombatChecks, audio routing and Roslyn runtime and editor-source compiles passed. Unity Play mode, actual camera motion and visual blending still need integration verification. No editor or scene changes.

## 17 December — HUD handoff for the Rat chat

The player wants Daniel's red HUD to feel more distinctive. Keep the familiar positions and timing cues across champions, with Daniel's own treatment around the health bar and ability diamonds. Consider scarlet enamel, worn cigarette foil and small bite marks on the bar ends. Preserve the 3D pack and smoking handoff, cheese readability and portrait isolation. Compare with Sloan's new leaf trim in ../pickle/Previews/HollowAim.png. This is a design request, still pending implementation.

### Shared guard review · 19 December 2026

Checked both Chomp into the sword and the raised-paw ward. The original projected incisors remain visible in anticipation. Recheck tail clearance during a running entry. See [arena footage](../../Previews/Blocking/Arena/Guard.mp4), [defenders](../../Previews/Blocking/Arena/Defenders.png), [Play](../../Previews/Blocking/Arena/Play.txt) and [Edit](../../Previews/Blocking/Arena/Edit.txt). Solo bridge captures, normal forms only. See the [integration log](../../../MIGRATION.md) for coverage and outstanding multiplayer checks.

### Shared combat art pass

Texture-backed trails, status symbols, smoke, sparks and exported burrow debris. See [source, Blender studies and checks](../kaiser/CrickVFX.md#textured-combat-art-revision). Standalone compilation passed. Muted Unity review remains with the integration owner.

### 19 December · Shared guard pass

See MIGRATION.md at project root and Docs/Previews/Blocking/EnemyGlint for rules, paired Unity evidence and open issues. The 150 ms Chomp delay is unchanged. First-tick enemy alert, early F interruption and late committed contact verified in loopback. The replay shows the teeth-on-metal block.

### 19 December · Blockable Chomp anticipation

Root owns the muted isolated Unity worker per Docs/Tools/README.md. Short bite feedback supersedes the old 150 ms target. Online and training now allow 24 simulation ticks (400 ms) between acceptance and jaw contact. The original fixed origin, aim, damage, mark ownership, stack table and skill cooldown remain. The standalone clip stretches only anticipation, retaining four ticks of snap and 145 ms for the original follow-through. RatParticles and DanielPivot share the DanielBeat clock. A blocked hit still suppresses the hit effect.

The standard drill starts Chomp on tick 66 for contact at 90. The guard reel uses 60 frames per segment and cue starts at 6, 2 and 5. Contact starts at frame 18. Updated Blocking, Gauntlet and online assertions for 75 ticks of clash. Repaired the orbit check’s missing InputLegacyModule reference.

Ran Authoring/Frontend/Check.ps1 with isolated output, passing 406 assertions including early interruption, committed bite, enemy-only warning, release, unguarded hit, lateral escape and repeated gauntlet rounds. Authoring/Champions/rat/Harbour/check-orbit.ps1 passed RatCombatChecks and orbit at 30, 60, 120 and 144 fps. A separate Mono clock probe confirmed zero hits through tick 23, first hit on 24 and compression through 27. Evidence under Docs/Previews/Blocking/Chomp24. This pass did not open Unity. Visual, sound and contact review are with the integration owner. Live Relay timing remains unverified.
### 20 December · Guard contact

Confirmed SocketMouth against all three defenders and the ward on the raised paws against all three attacks. See the root migration log and Docs/Previews/Blocking/WeaponContact for Unity evidence and remaining visual spacing limitations.

### 20 December 2026 · Daniel in the playable arena

The screenshot shows OnlineArena. The diagnostic driver had full C/R and dive, but the shared host used immediate buffs and dash. The replica faked exhale and three seconds of Rush and passed zero drag and channel to RatSmoke. RatEffects also drew a ready-state sector. No history here establishes when the paths diverged.

SharedBattle now runs RatCombat for traversal, dive and nicotine. Host damage, marks, guard commitment and item routing stay in the arena. The 87-byte record carries the actual timelines. RatActions and RatSmoke receive the host phase, and only committed Q draws the cone. Kept the arena's 3.6 m reach after the longer diagnostic reach broke the lateral dodge fixture. The current 24-tick Chomp trace follows the later guard work. C accepts click or C at 1.32 s within 0.19 s, and R inhales for two seconds before ten seconds of Rush. Gallery text and in-match prompts were updated.

Root owned muted AramReview for DanielArena01 and DanielArena02. Docs/Previews/DanielArena/Initial records the first camera issues. Repeated the same action ticks, moving the dummy aside earlier for the second close-up. Inspected all twelve samples in both runs. The first packet shot had target occlusion. The second showed packet, lighter and ignition. Both passed the mixer and host assertions and showed no travelling sector. Direct comparison used the supplied screenshot and the shared-path source for the original failure. No identical pre-fix bridge sequence was available. R's oversized prop crossed the close camera and cropped in normal gameplay, prompting a shared inhale camera follow-up.

DanielArena03 repeated those inputs after sharing ChampionOrbit.DanielView. The game camera now includes the whole prop at tick 295 and returns for beat 356. Full 12-frame review, step records, mixer and sector assertions, both visual reports and Mono checks are under Docs/Previews/DanielArena. Play and Edit coverage each passed 84 with one saved build order advisory. Visual checklist review=0 for each. Smoke and roster passed. The muted worker omitted OnGUI. Hardware sound, live Relay, player build, GPU budget, other map camera angles, a live guest view and the user's editor were not tested. Native GUIStateObj warnings were seen on the earlier worker. No shader errors, script errors or exceptions in the last run. The script uses the gameplay view for R because the oversized prop obscures an artificial close orbit. Tail sprint dynamics and inventory handoff were not revalidated. No Blender or FBX changes. Isolated worker closed and returned to the Titan owner.

### 20 December 2026 · Restored the local cigarette HUD

The earlier world-camera check missed the absent arena overlay. Change Review did not remove the sequence. BattleActor created RatSmoke but omitted RatPackHud and RatPortrait. Local Daniel now samples the actual rig after the smoke solve. Layer 29 shows the pack and layer 30 isolates the close-up. OnlineArena draws the pack count, Rush pips, flint timing arc, portrait and Rush cue in its existing scaled HUD. Remote actors and other champions do not create those cameras. The original RatTraining driver and saved scene were unchanged.

Root operated and shut down the sole muted Unity worker per Docs/Tools/README.md. Added frame hud to capture OnGUI on a render-only step. Compared idle tick 6 and C tick 85 in BeforeIdle/BeforeLight and Home/Light. Inspected Handoff01 at ticks 6, 12, 22, 37, 61, 85, 93, 113, 136 and 156. Packet travels from the lower left, is opened in the upper right, then returns after ignition and exhale. Timed tap spent one and added 20% Rush. HandoffMiss returned with 20. See Docs/Previews/DanielArena/Handoff/Sequence.jpg and individual captures. The flying pack briefly crosses the centre, as in the original. Pack01 passed twelve arena checkpoints and smoke. Play and Edit visual review=0, coverage 105 passes each. Main editor refreshed and coverage passed 105. Frontend loopback passed 744 lines. Build order advisory unchanged. No live Relay, actual guest HUD, alternate aspect ratio, hardware audio or Windows build test. Worker log showed no script or shader errors or exceptions. No changes to authored models or core timings.

### Daniel aiming and roll integration

Daniel uses his own reticle at the shared hitmarker position in training, ARAM and Titan. Removed the local overhead plate that covered the aiming point. The shot camera now converges on the forward axis at the applicable bite reach. Chomp tracks live heading through contact and respects each mode's existing reach and timing. The presentation copy uses a host-confirmed contact tier packed into the existing skill byte for the snap, sound and feedback. Standalone training F uses the shared roll profile and pose and keeps primary attacks on the mouse.

RatCombatChecks passed under Unity Mono including a final-tick turn and cancellation by early roll without refund. An isolated copy of Authoring/Frontend/Check.ps1 passed all three Chomp coverage entries. Its full run failed on five Titan hatchling riposte expectations during the concurrent roll migration. Inspected Library/AfterRollAim.png before the second shoulder adjustment. Root owns the worker and final coverage. No independent Unity Play, guest feedback, sound or final camera verification in this subtask. The arena bite particles are placed along the aiming axis, not at a replicated enemy contact point.

Integration follow-up. The five obsolete bite-counter expectations were corrected. Final Unity coverage passed 283 each Play and Edit and the hero checklist returned review=0. See Docs/Review/RollAim for the reticle, hit, miss and tuck captures. Host and guest Chomp steering and tier confirmation passed in loopback. Actual guest rendering, audio mix and internet latency remain untested.

### Instant Q and shoulder camera

The current player Q overrides the former windup. Snapshot confirmation, damage and direction now use the accepted press. Removed the local plate suppression and moved the crosshair to screen centre in match and standalone HUD. Retained the separate F8/F9 practice telegraph. See Docs/Review/Shoulder and the root migration entry for first-tick contact, both speeds through roll recovery, 298 Play and Edit checks each and remaining worker warnings.
