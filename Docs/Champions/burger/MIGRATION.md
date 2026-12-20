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
