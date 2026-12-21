# Titan Hunt review

Start a solo hunt or join a private party with matching builds. Stay in formation on the castle walk. The camera follows each player into the courtyard and looks up as the ridge turns. Move into masonry and jump to pull up onto a ledge. The gallery also has a ground route under its arches. Fight the scouts before the tower falls, then jump a sweep or roll through a plunge with F. Split a shell plate and strike the exposed wound. At half health Chuddle grows pulsing red armour and crushes the eastern belfry. Move as the camera returns and roll late under the overhead hammer. A diving strike now sends a second crest outward. Climb, jump or evade it.

[Watch the red hammer](HuntAudit/BelfryImpact.mp4) · [Watch Chuddle awaken](Clarity/Reveal.mp4) · [Compare 20 game frames](Clarity/index.html) · [Crater, camera and shell tests](HuntAudit/README.md)

The older evidence below predates the current orbit and pacing.

## Evidence

* The review worker uses Unity 2022.3.62f3, URP High Fidelity and a 60 Hz simulation. The film captures every second simulation tick. It uses an offline mix because the worker is muted. Still captures with the HUD use the same commands as their clean counterparts.
* Run `./Authoring/Frontend/Check.ps1` for combat contracts and local host and guest replication. `./Authoring/Frontend/HuntRoutes.ps1 -Climb` tests stairs, ledges, the undercroft and interrupted climbs. Omit the switch for the combat matrix. The test harness exercises all five kit IDs including roster locks. The route controllers use real movement and combat commands from spawn, with no teleport or ride. They start at the combat fixture. The castle has separate loopback checks.
* In the isolated worker, start a fresh paused Titan Hunt for each script. Use `./Authoring/ChudTools/TitanFilm.ps1 -Take FreshName` or `./Authoring/ChudTools/TitanRamparts.ps1 -Take OtherName`. Use new names for repeated runs. See the [tools guide](../../Tools/README.md).
* The full entrance takes four seconds. Steer in the first stretch. Retry starts in the court. Repeated attacks use host-side prediction and per-player memory. The first western bell tower strike remains staged.
* Manual review still matters for enjoyment, touch of the controls, real-party timing, GPU headroom and sound levels. The loopback checks do not render a guest camera. The artwork is a real-time interpretation of the supplied reference.

## Latest destruction pass

[Watch the slam](Impact.mp4) · [Craters, stair collapse, lighting and paired route tests](Impact/README.md)

## Earlier catch build

[Opening and first catch, 21.6 seconds](Procession.mp4) · [Early joint attack](EarlyStrike.png) · [Play coverage](Play.txt) · [Selected offline checks](Contracts.txt) · [Route matrix](Routes.txt)

| Castle | Turn | Tower hit |
| --- | --- | --- |
| ![Castle](Frame20.png) | ![Face](Frame589.png) | ![Bell](Frame914.png) |

| Gallery | Approach from above | After the collapse |
| --- | --- | --- |
| ![Arch](Approach.png) | ![Stair](HighCourt.png) | ![Wreckage](Wreckage.png) |

The east stair check reaches 6 m on the gallery and 7.61 m on the ascent. At the first aimed strike the player falls to ground level and all four eastern stair sections fall with them. Four western sections remain. The climb requires movement and a jump. The first approach taken without a jump stays underneath.

The [Editor profile](EditorProfile.csv) covers 359 worker samples around tower destruction and the first primary attack. Main-thread time was 16.0 ms at median and about 22.8 ms at p95. Median recorded draw calls were 3,992. The editor includes its own rendering and profiling overhead. Measure a standalone build on the intended GPU before drawing conclusions about frame rate.

[Second kit, Sloan](SloanHunt-884.png) · [Sloan catch](SloanHunt-1120.png) · [Edit coverage](Edit.txt)

The saved scene order does not start RatTraining. Use the dedicated Build Windows frontend menu command. The worker's one cold frame at tick 1 showed a brief bright material transition. The film begins at tick 2 and samples alternate ticks. Recheck loading and shadows on a standalone player.

## Independent review

Gameplay revision `383ca7e`. The earlier gate rejected Test08 for the suspended skyline, hollow pier cutaway and player occlusion. The count restarted. The corrected revision uses separate Unity runs for the opening, early joint and eastern gallery. The five reviewers independently examined the captures, reference, contracts and code in sequence. Each accepted all twelve criteria for this iteration.

| Review | Result | Evidence emphasized |
| --- | --- | --- |
| 1 | Pass | Passage, upward pan, connected claw, collapse and post-impact terrain |
| 2 | Pass | World-side fracture binding, movement routes and shared party state |
| 3 | Pass | Pre-tower joint combo, ordinary jumps and hatchling pressure |
| 4 | Pass | Height change, counter timing, adaptation and editor profile |
| 5 | Pass | Both champions, gallery fall, synchronized approach and five-kit coverage |

The criteria were castle entry, cloud reveal and identity, claw shape and scale, environment continuity, visible destruction, traversal, ordinary jumping and preserved catches, early attacks without siege gear, adaptive pressure and hatchlings, co-op state, HUD and evidence quality. The reviewers flagged brighter lighting and more angular vegetation and terrain than the reference. These were reviews of code and captured evidence. No human playtest or live network session was conducted.
