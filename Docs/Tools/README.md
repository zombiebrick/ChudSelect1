# Chud Select development tools

Read this before game work. Use the existing Unity 2022.3.62f3 project. The interactive windows are under **Chud Select → Tools**. All game-facing hooks are editor-only. Use the shared simulation for rules, the game camera for appearance, and Blender for source animation and meshes. Read AGENTS.md and the relevant art, champion and frontend guides.

## Before each change

1. Pick the scenario and define the expected outcome. Include champion ID, input ticks, distance, camera angle and the failure you expect to see.
2. Coordinate with the integration owner. One agent issues commands. Others can implement, inspect saved results and run independent non-Unity tests. Never run AramReview and this worker together. Leave the user's editor and unsaved work alone.
3. Capture the original, make the change, then repeat the scenario. Inspect contact, recovery, occlusion and cost. Keep the evidence paths, warnings and manual checks in the appropriate migration log. Copy lasting evidence outside Library. Never commit a worker or cache.
4. Pass this guide and current worker ownership to subagents. Use existing mode and champion tests as well as these tools.

## Live Unity Bridge and automated review

For a 3840 × 2160 game-camera still use `./Authoring/ChudTools/Chud.ps1 frame -Property uhd` in the isolated paused worker. This renders a single offscreen frame without OnGUI. Film capture remains 1280 × 720.

PowerShell from the project root on Windows. Check ownership first. Run this example only when the review copy is free.

```powershell
$c = './Authoring/ChudTools/Chud.ps1'
& $c start -Hero pickle
try {
    $report = ./Authoring/ChudTools/Review.ps1
    Get-Content $report -Raw
} finally {
    & $c shutdown
}
```

Start syncs the project into Library/AramReview and launches one hidden, muted Unity editor with graphics. The first import needs disk space for a project copy. Pass -Timeout 900 for a cold launch. Start waits for paused solo training. The local mailbox is restricted to this opt-in worker. No network service or arbitrary script commands. Do not use it on a real party.

For an offline ARAM bearing check use `./Authoring/ChudTools/Chud.ps1 start -Hero aram-rat` then `./Authoring/ChudTools/Chud.ps1 run forward -Yaw 0 -Pitch 14 -Ticks 48`. The isolated solo host has one bot and chooses the first augment automatically. Compare x, z and cameraYaw. Repeat with 45 and 180 degrees for 32 ticks each. The forward action uses the live camera-to-world input conversion. The look action still accepts world X and Z. Use frame hud, stop and shutdown as usual. In an active standard solo Titan hunt, run masonry with -Yaw 0 through 5 to stage the six collision positions. See [camera and stair evidence](../Review/Titan/Masonry/index.html).

Review.ps1 expects fresh Sloan at tick zero. It runs Daniel's rules and five roster contact checks, exercises the studios, scans the visual checklist, positions a dummy, holds the blade, releases and casts empowered Q. It checks the charge, embedded state, consecutive hits, damage, cooldown, capture contrast and exported files. The JSON links to game PNGs, a studio replay pose, visual findings and motion and performance CSVs. Review counts are prompts for human inspection. A nonblank frame can still have the wrong pose or shading. A flagged foot can be an intentional pivot. Sound checks use generated impulses. Audition the mix separately.

## Interactive commands

Keep the worker open between commands. Use the same $c variable. A command returns a PowerShell object with phase, tick, champion state and result. Read .result for paths, lists and summaries.

```powershell
& $c status
& $c verify
& $c visual
& $c smoke
& $c target -X 0 -Z 2
& $c run idle -Ticks 4
& $c anim record
& $c replay record
& $c profile record
& $c run hold -Ticks 105
& $c frame orbit -Yaw 125 -Pitch 12 -Distance 5
& $c run idle -Ticks 32
& $c frame
& $c run q -Ticks 30
& $c anim stop
& $c replay stop
& $c profile stop
& $c anim export
& $c replay orbit -Yaw 85 -Distance 8
& $c replay export -Frame 2
& $c profile export
& $c inspect -Property Hand
& $c run c -Ticks 12
& $c vfx list -Property LeafburstWard
& $c stop
& $c sync
& $c play -Hero rat
& $c shutdown
```

- Champion IDs are rat, burger, pickle, crab and kaiser. Stop exits Play. Sync requests an import after copying current files. Wait for compilation before play. Sync and start copy additions and updates, leaving removed files in place. Check the copy for stale files after renames or deletions. Shutdown exits the worker.
- Run advances 1–600 combat ticks at 60 Hz. Actions are idle, tap, hold, q, e, c, r, jump, spin, roll, look, drill and gauntlet. Hold keeps the button down through that command. Continue with another hold or release with idle. X and Z are movement axes from -1 to 1, Yaw is degrees, Sprint is a switch, Range sets throw distance. Target offsets the dummy from the player along world axes. Frame captures the world camera without the immediate-mode HUD. Inspect filters descendants by name.
- Recorders sample independently of simulation ticks. Seek with `anim seek -Frame 3` or `replay seek -Frame 3`. Export before a reload. Profile reports Editor CPU time, draw calls and GC allocation. Compare equivalent warmed runs. Editor and capture overhead affect results. Missing counters read -1. The window caps capture at 3600 samples.
- For renderer IDs returned by vfx list, use `vfx inspect -Id $rid`, `vfx edit -Id $rid -Property _Flow -Value 0.3`, `vfx replay -Id $rid -Value 12` for a particle emitter and `vfx restore`. Temporary edits belong to that instance.
- On timeout inspect Library/AramReview/Bridge.log for compile errors, then check status before retrying. A timed-out accepted command may have executed. Do not share raw logs containing credentials. Never clear a live editor lock.

## Which window to use

| Task | Tool and evidence |
| --- | --- |
| Timing, grip, planted feet | [Animation Workshop](AnimationWorkshop.md) records the rig, samples clips, ghosts poses and exports contact flags. |
| Shader and particle tuning | [VFX Studio](VfxStudio.md) previews instance edits, compares presets and restores originals. |
| Inspect from another angle | [Replay Inspector](ReplayInspector.md) scrubs captured geometry. Studio clay isolates silhouette. Check actual lighting with frame. |
| Audio | [Sound Design Studio](SoundStudio.md) layers clips, checks peaks, auditions and exports WAV in Edit mode. |
| Champion setup and visual quality | [Champion Creator](ChampionCreator.md) scaffolds new IDs and scans existing heroes. Complete **Chud Select → Hero visual checklist** and register roster and network behavior manually. |
| Lighting and fog | [Environment Studio](EnvironmentStudio.md) compares local Play looks and restores them. |
| Combat Sandbox | Set hero, action, hold and dummy distance. Simulate for damage and first hit, or verify the whole roster. This runs the real offline simulator independently of rendered Play. |
| Performance Profiler | In Play start capture, perform the scenario, stop and export CSV. Use Unity Profiler for call stacks and player builds for final budgets. |

Use approved measurements and presets to update the actual authored assets explicitly. The preview windows do not publish game changes automatically.

## Sloan VFX comparison

Run ./Authoring/ChudTools/SloanVfx.ps1 from the project root with a fresh paused pickle worker. This captures Leafburst, tap, charged slam, empowered and normal Upheaval at fixed combat ticks plus Editor counters under Library/VfxReview. Choose unique take names for comparisons. Use the game camera for legibility and frame orbit for silhouettes. After changing scripts or shaders, use shutdown then start for acceptance testing. During the December VFX review a warm sync copied the files while the worker continued to render an old assembly. Check Bridge.log for successful compilation, import and shader errors.

Run ./Authoring/ChudTools/Shockwave.ps1 from the project root on a fresh paused pickle worker for the side-on slam and embedded Q. It steps the 60 Hz simulation one tick per screenshot and checks both hits against a fresh target at 9 m. Supply -Ffmpeg with an installed FFmpeg executable for silent 24 fps playback at 40% speed. Without that option it saves numbered PNGs under Library/VfxReview. The bridge now claims a request by rename before executing it, so a temporary file lock cannot replay an already rejected input.

## Roll and aim review

Use a fresh offline worker with rat. Run idle for 40 ticks, look at yaw 0 and pitch 18, then idle with -Z 1 for 32 ticks. Capture frame hud before and after running q for one tick. Check damage, both health plates, the centred reticle and the jaws. Turning after the bite must never redirect or repeat the hit. The look action updates both orbit and facing.

Run roll with -X 1 for 5, 6, 6, 8, 7 and 1 ticks consecutively and capture each pose. Check roll, evading, rollCooldown and x. Check x keeps moving through ticks 26–33 while holding direction, with and without -Sprint. Release with idle before a new roll. Repeat for pickle and kaiser. F8 cycles drills and F9 runs the mixed gauntlet. The old blocking reels and stamina tools describe archived builds only. The bridge still accepts block as a roll input alias.


## Crick motion and ground review

Start a fresh paused kaiser worker. ./Authoring/ChudTools/Crick.ps1 -Take RoyalReview01 checks delayed damage, four alternating swings, guard facing against lateral travel and movement. Inspect the captures at lift, hang, frame 65, frame 66 contact, frame 126 pin, fracture, cooling, healing and restoration. The camera command accepts frame gallery -Hero kaiser, frame portrait -Hero kaiser and frame hall while paused. These draw isolated previews without replacing the saved scene.

On a separate fresh start run `./Authoring/ChudTools/CrickTank.ps1 -Take Tank09`. Run Blender with `-b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/tank_review.py -- Library/Tank09`. Use a fresh take name in both commands. The worker pauses its listener. The video uses the logged Crick cues and source files, excluding other game audio and distance attenuation. Two simulation ticks per image give 480 frames at 30 fps. Check Q at 39, four alternating strikes from 112, E at 271 and movement after 366. CrickReel and review_match are historical tools for the previous three-hit kit.


### Crick movement comparison

Run CrickTank.ps1 as above. Remain paused with the same champion, then run ./Authoring/ChudTools/CrickCloth.ps1 -Take CrickCloth01. The script moves back to open ground before recording front and rear idle loops, walking, sprint, stop, turn and return. Check the yoke from behind and the hem during the turn. Use Blender -b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/review_cloth.py -- Library/CrickCloth01 for the 30 fps review. For two historical CrickReel captures, run Blender with -P Authoring/Source/kaiser/compare_motion.py -- Library/CrickReel06 Library/CrickReel08. The first 417 frames of both play together at 60 fps, followed by each frame held for two ticks. Compare hit frames 69, 150, 191 and 232. The second angle uses a steeper pitch in the revised reel.

The rendered review has separate offline foley. The Unity worker pauses its listener. Never adjust the device volume to run these checks.


## Crick • current Divine Mog review

DivineMog.ps1 supersedes CrickTank.ps1 and the earlier three-hit review. Start a fresh muted isolated kaiser worker, then run `./Authoring/ChudTools/DivineMog.ps1 -Take Mog01`. Use a new take name each time. Two lead-in hits supply 16 Mog before the camera starts. Capture 480 frames, two 60 Hz ticks per image. Observe the walking attack and return at 16/52, Q held at 119, contact at 133, E drink from 188 with shield wave at 212, full normal state at 285, C at 290 and both empowered swings at 357/393. Divine Q lands at 447. Review gameplay HUD separately since the orbit camera records its overlay lens but omits OnGUI.

Run Blender with `-b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/mog_review.py -- Library/Mog01`. Audio is reconstructed using observed Crick events. Check all six motion banks against the shipping Warden with check_match_motion.py. Keep the sole worker under the integration owner and inspect expiry before shutdown.

### Crick grip review

Use the muted isolated worker with a fresh paused kaiser at frame zero. Leave the Windows mixer alone because Unity sessions may share the application mute. The worker starts with -noaudio and pauses AudioListener.

Run `./Authoring/ChudTools/CrickGrip.ps1 -Take Grip01` with a new take name. It records four alternating strikes, Q at 7.2 m and a moving drink in 354 frames. Review frames 16/52/88/124, 183, 253, 312 and 328. For a silent background export with a cue-based soundtrack in the file, run `blender -b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/grip_review.py -- Library/Grip01`. The mix uses the recorded cue timings and source clips and does not check the user's output device.

### Crick attack and drop checks

Use a fresh muted kaiser worker at frame zero for each take. Compare the worker script assembly timestamp to the latest copied scripts. An edit checklist alone can still reflect a stale assembly. If the change did not load, stop and restart the isolated worker.

- `./Authoring/ChudTools/CrickMarch.ps1 -Take March01` captures an alternating chain, moving into C and Q, E with melee, guard, walk and sprint. Review 88/124, 185, 202 and 282/312, then 394, 425 and 469. The movement export starts at E.
- `./Authoring/ChudTools/CrickDrop.ps1 -Take Drop03` begins with four landed hits. Check C at 30, Q during the swing at 38, contact near 50, the first cut at 96, eighth at 183, full can by 213 and hits at 234/270/306. The 346 tick offset includes the warmup. Check for one drop and three kick cues. Reruns require a new take name.
- Use `blender -b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/drop_review.py -- Library/Drop03` or pass the March folder. The offline mix follows logged tick, gain and pitch. Never change the shared Windows Unity application mute for review.

Run `./Authoring/ChudTools/CrickFollow.ps1 -Take Follow01` immediately after Drop03 at frame 1029 to capture the revised E, guard, walk and run in the same session. Use drop_review.py with Library/Follow01. This 232-frame continuation replaces the older March01 movement reel. It starts at simulation tick 1042.
### Crick timing and front door captures

Use the single muted isolated worker. With a fresh paused kaiser at frame zero, run Authoring/ChudTools/CrickClick.ps1 -Take Click13 using an unused take name. It checks repeated taps, late re-entry and a standalone Q against a fixed target. Use CrickAction.ps1 after CrickDrop.ps1 for interrupted E, crouch, sprint and two jumps. Run Blender in background with -noaudio -P Authoring/Source/kaiser/drop_review.py -- Library/<take> to assemble each review with offline audio cues. The 300-frame follow take ends the edit at 254 frames before the orbit reaches a tree.

From idle Edit in the isolated worker, Chud.ps1 front starts the loopback front door test. Wait for Library/AramReview/Library/Front.result and inspect the worker's Docs/Previews/Front captures before shutdown. Keep party codes out of logs and shared captures.

## Change Review

Read [Change Review](ChangeReview.md) for every change. Use Chud Select > Tools > Change Review or Chud.ps1 coverage. Asset imports and script reloads queue the registered solo matrix in idle Edit mode. Player builds rerun it. Frontend/Check.ps1 exercises the same matrix and loopback. From fresh rat use Daniel.ps1 with a new -Take for arena presentation.

### Daniel HUD handoff

Use Chud.ps1 frame hud in paused offline Play for the full Game view including OnGUI. It steps one render frame with no queued simulation input. World and orbit captures still omit OnGUI. From a fresh rat at tick zero run ./Authoring/ChudTools/DanielHandoff.ps1 -Take Handoff02. Repeat with a new take after stop and play -Hero rat, adding -Miss for timeout. Inspect Home, Lift, Grab, Draw, Lighter, Light, Ignite, Exhale, Return and Settled. Confirm the top-right close-up, the pointer and the packet travelling in both directions. A successful click spends one cigarette. Timeout spends none. See Docs/Previews/DanielArena/Handoff.

## Live appearance review

From the isolated fresh titan-rat at tick zero run Authoring/ChudTools/Appearance.ps1 -Take Appearance01. Use a new take each time. It ends in paused ARAM. Compare the six profile captures at the court entrance, strike and both other modes. The original and return captures use the F4 comparison methods. Verify the open and closed HUD independently. See [in-game controls](../Review/Appearance/README.md). The old offline SurfaceStudy overlay predates the live panel and is unnecessary for these checks.

### Titan Hunt molt and relay capture

From a fresh isolated paused titan-rat at frame zero run `./Authoring/ChudTools/HuntRelay.ps1 -Take Relay01` with a new take name. It saves HUD frames in Library/<take>, stages both green breaks and each red cell with finishclaw (including a health refill), and uses combat input followed by movement to collect the amulet. Compare the numbered frames, molt samples, red0/1 and cell0/1, then the end sequence across takes. This verifies transitions and pickup, not full encounter balance.

For contact damage run `./Authoring/ChudTools/HuntContact.ps1 -Take Contact01` from a fresh paused isolated titan-rat worker. Compare the opening, tap frames and 48-tick hold in perf.csv. The flank action positions Daniel near the selected station without changing damage. The next tap tests contact. Review hitSection and hitCell alongside the captures because moving the player for this fixture can clip the camera. The final two green breaks use finishclaw and test cinematic continuity only.
