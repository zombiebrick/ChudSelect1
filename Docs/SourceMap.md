# Chud Select source and parity map

Inspected the supplied handoff on 2026-12-16. Paths below refer to `PortReference/Reference/app/src` unless specified. This is a baseline for implementation and testing. See `MIGRATION.md` for Unity progress.

## Simulation and presentation

* `main.js` owns the application, camera-relative input, HUD, match flow, client events and fixed 1/60 s accumulator. Move with WASD, sprint with Shift, crouch with X or Ctrl, jump with Space, attack with LMB or F, cast with Q/E/C/R, shop with B and evade in the Cove with V. Preserve pressed edges when multiple simulation steps run per frame.
* `combat.js` exposes the renderer-independent Battle. Mirror unit, projectile and zone IDs in a C# simulation with explicit inputs and events. Start with constructor, clearHero, attack, hit, cast and stepHero. Port status, stepShot, stepZone, bots, collision and the ordering in step before balancing. Use `aim.js` for body height and targeting. Record random choices or seed the RNG for reproducible comparisons.
* `view.js` clones models, maps state to pose, handles impact cues and builds Three.js materials. Keep simulation timings authoritative when crossfading animation. Separate events from continuous presentation so a repeated snapshot cannot trigger a second impact. `fx.js`, `clips.js`, `dream.js` and `tideAudio.js` cover visual and audio playback. Compare first use and repeated casts in the profiler, including material compilation and audio decoding. Review `lod.js`, `cull.js` and `perf.js` before assigning visibility and detail budgets.
* `art.js`, `menu.js`, `front.js`, `hub.js`, `icons.js` and `tour.js` supply selection, presentation, controls and onboarding references. Persist preferences and completion separately as in gbPrefs and gbCleared. The latter accepts only stage 1. The browser bundler writes HTML and is unnecessary for native Unity.

## Character acceptance checks

Take cooldowns, hit regions and state transitions from executable logic in `combat.js` and the tests below. Preserve original hero IDs across saves and networking. Slot order in this table is Q, E, C, R.

| ID | Required behaviour | Presentation sources |
| --- | --- | --- |
| rat | Daniel's three tail sweeps and per-owner cheese detonation, first-contact burrow and exits, timed light with movement and interruption, Rush channel and empowered dive. Preserve poison, pack count, every fifth light, stamina, cough, withdrawal and recovery. | critters, digits, gait, tail, muzzle, nicotine, rush |
| burger | Ben's sixth shot, three-way toss, advancing stomps, gem marks and shatters, gliding piercing fire and interaction with the speed buff. | grill, clips |
| pickle | Broccosloan's timed cuts and waves, fault, root pull, spin and rage transformation. Verify temporary HP, floret spending and loss, alternate rush, quake, throw and finishing slam. | broc, colossus |
| crab | Kacper's third page, Bober return and orbit, book pull, orbiting pages and eagle dives. Test cat depletion, separate human health, on-foot book attacks, heal and remount at 100 power. | critters, bober, dream |
| kaiser | Crickykaiser's three swings, primed leap, shield with stored damage, draining vortex and shade transformation. Track soul spend, buffs and timing. | kaiser, mog, spring |

Daniel's baseline is 1,670 HP, 10.7 units/s and radius 0.77. Test 76 base bite damage every 0.295 s, range ≤ 3.6 + target radius and horizontal forward projection ≥ 0.42 × distance − target radius. Check all eligible targets per swing. Lit or Rush baseline is 92. Cheese tiers add 45/125/300 or 60/155/385 empowered. Verify only one full-stack refund per swing. The source cycles combo 1/2/3 and indexes BiteL/BiteR/Lunge by combo modulo three. Check the resulting BiteR, Lunge, BiteL sequence and the higher priority Inhale, Light, Emerge and Hit states in `critters.js`.

## Modes and network checkpoints

1. Recreate Sandbox reset, swaps and form toggles, then First Blood duel, bot inputs, and last-survivor Free for all. All appear in `art.js`. Keep Free for all distinct from the excluded Royale mentioned in PORT.md.
2. In ARAM Mayhem (`siege`), test alternating teams, minion waves, neutral rewards, tower targeting, reinforced waves, core victory and respawns. `mayhem.js` defines 18 shop items and 39 draft entries. Verify six unique inventory slots, purchase restrictions after leaving base, catch-up income, XP threshold 90 + 17 × current level, +72 HP per level, level cap 18 and three-choice drafts every third level. Carrier is Rat-specific. Compare conditional damage modifiers before changing balance.
3. Exercise the party hub and Crab Hunt at Stormbreak Cove. `tide.js` initializes The Chuddle Leviathan, team scaling, phases, hazards, heals, eggs and pads. Verify `combat.js` revives, `coveHeight.js` ground sampling and `tideCam.js` transitions. Only one encounter is selected by the supplied constructor.
4. Design host authority from the first simulation tests. `room.js` owns five-character codes, readiness, revision changes, roster order and match epochs. `directory.js` lists public games. `net.js` uses PeerJS star topology, small JSON packets and bounded deflated snapshots. No standalone backend is supplied. Choose a native transport and discovery service separately. Preserve the behaviours of `main.js` lines 152–166 and 609–618. Guests send inputs and purchase/draft requests. Host simulates at 60 Hz and sends state, countdown and queued events nominally every 33 ms (50 ms in FFA above eight units). Test stale epochs, invalid inputs, latched casts/jumps, disconnects, host loss, party stage changes and delayed packets with multiple clients.

## Asset evidence

Scanned all 21 GLB headers in `PortReference/Reference`. Only daniel and lord contain skins. Embedded animation counts are Daniel 9, broc 30 and bober 12. The remaining models require inspection of runtime node motion. Keep hierarchy and pivots through Blender conversion. Compare against the appropriate default and Photo variants under `app/assets`. The Cove, flood relics, titan, lord and drag files live outside that directory.

Daniel's GLB has one mesh, one skin, 11 materials, vertex colours, UV0, normals, joints and weights. Its unposed position bounds are X ±0.831, Y 0.003–1.652 and Z −4.014–1.602. Use +Z forward and check the long tail at camera edges. Compare the UnityReady face PNG and FBX against this model. In `view.js` the face receives muzzle treatment, skinned culling is disabled, and untextured surfaces use fur detail with metallic 0 and roughness 0.9, 0.61 for paws/tail and 0.24 for eyes. Inspect vertex colour multiplication and face projection under neutral lighting.

The handoff stores media in JSON banks, with no standalone audio files under Reference. Inspect `app/assets/{calls,sounds,spray,fxtextures,benBaked,spell,win,detail,lod,colossus}.json` and `src/{ratvoice,ironvoice,lock,rats,tideAudio}.json` using their consumers. Extract into staging outside Assets, preserve frame delays, map clip keys and record provenance before publishing. Review `Reference/Notices.txt` and `spring/LICENSE`. Package notices alone do not establish distribution rights to every recording or image.

## Reference checks

All six source scripts exited 0 under Node 26.15.0 on 2026-12-16. Reproduce from project root in PowerShell. No package installation or game build is needed.

```powershell
Push-Location PortReference/Reference/app/src
try {
    foreach ($test in 'comboTest','exits','nicTest','packTest','withdrawalTest','mayhemTest') {
        node --permission --allow-fs-read=. "$test.mjs"
        if ($LASTEXITCODE -ne 0) { throw "$test failed" }
    }
} finally { Pop-Location }
```

Translate assertions to Unity Edit Mode tests in that order. Cover cheese ownership/expiry, landing/jump/quiet/timeout exits, timed light and Rush, 40 lights across two packs, withdrawal health floor and resets, then economy, teams, respawns, all items and drafts. Bot match scores vary. Add independent Play Mode checks for visual alignment, camera, audio, multiplayer and frame time. The JavaScript tests do not validate Unity.
