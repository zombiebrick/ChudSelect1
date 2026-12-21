# Titan Hunt • The stolen amulet

[Opening sequence](TheRidge.mp4) · [Claws in the cloud bank](TheRidge.jpg) · [Play review](PlayReview.md) · [Fractures](Fractures.jpg) · [Crater escapes](Crater.txt) · [Combat routes](ArmRoutes.txt)

The party walks in for five seconds. The lock opens and a hatchling takes the pendant. A tremor interrupts the theft. The ridge rises behind the cathedral. Chuddle opens its eyes before the left and right pincers curl up from below the frame. Storm clouds cover the torso and arm origins. Only the active claw and reachable forearm enter combat. The amulet becomes collectible at the church stairs later in the fight.

[Ten entrance runs](RidgeTen.txt) · [Change Review](RidgeCoverage.txt) · [Hatchling poses](../../../../Authoring/Source/Titan/Brood/ten.jpg)

The 20-second Unity recording samples every second tick of a paused offline hunt. The bridge is muted, so its soundtrack uses an offline mix of the game's cue assets. The gameplay shot and the theft both use the same Blender pendant. The cradle uses three animated hinge poses. Two 2048-square pigment maps were baked from the Blender UVs.

A locked plunge travels from sky to ground in a single accelerating motion. All five hunters can strike both sides of the wrist and forearm and can connect while the hand is descending, sweeping or withdrawing. The host checks range and height. The arm follows a sampled curve, so this is a contact approximation. Damage persists across returns of that arm and resets on the second claw. The HUD groups damage into eight armour bars. A 16 by 64 map records local breaks across the two blades, wrist and arm. The renderer reuses the curved mesh, the underlying muscle and a limited pool of flying debris. There is no per-fragment physics body.

## Phase two • The red hammer

[Watch the phase change and first attack](BelfryImpact.mp4) · [Key frames](BelfryImpact.jpg) · [Combat routes](HammerRoutes.txt) · [Change Review](SolidCoverage.txt)

At half health the camera rises to Chuddle. His eyes flare, then the camera moves across to the other pincer. From 4.2 to 7.7 seconds dark armour spreads across it. Two shell ruptures precede the lift. The falling tip accelerates from 8.67 seconds and hits the eastern belfry at 9.6 seconds. The strike throws masonry and cuts an eight-metre-radius crater, even if the tower was destroyed earlier. The camera gives control back at 12 seconds. The hunter can move for 78 ticks before the new claw starts tracking. The first attack winds up for 110 ticks, including 44 ticks over a locked footprint. Dodge late. Low rakes return on subsequent attacks.

The 30 fps clip uses two ticks per frame, starting from a staged Daniel Q against the final point of the first claw. This is the offline Unity game camera without OnGUI. The muted worker's audio is reconstructed from the game cues. The player silhouette uses the filtered two-channel depth mask capped at 2560 pixels wide. Only the local hunter gets a pale visible edge. A stronger mint silhouette marks occluded areas.

## Archived eight-second opening • Free look

[Watch the new sequence](FreeLook.mp4) · [Wall and orbit stills](Orbit.jpg) · [Camera measurements](Orbit.txt) · [Fight timeline](FreeLook.txt) · [Timing trials](Retimed.csv)

The silent Unity capture runs at 30 fps with two ticks per frame. The opening takes eight seconds. Around 15.6 seconds Daniel takes the first slam and the test bridge stages the last point of claw damage for Q. The recording omits those two setup ticks. The camera follows the shoulder toward the bell, which breaks 2.73 seconds into the transformation. Input resumes after 4.7 seconds and the camera finishes blending over the next half second. The transformation ends at six seconds. Watch for the sweep, dive, two rolls and the following crest.

Run Authoring/ChudTools/Titan.ps1 -Take NewFilm -Film -Entrance on a fresh paused titan-rat worker. Restart the hunt before running TitanOrbit.ps1 -Take NewOrbit. The film uses the default bearing. The orbit probe deliberately relocates Daniel beside masonry, commands large turns and measures the return from the cinematic at 60 Hz. Its last pass includes the final close-wall lift filter and turn substeps added after filming.

The quarter turn previously changed yaw by 90 degrees on the first frame. The final trace changed by 1.30 degrees and settled at 90. The steepest combined turn across the stress inputs was 6.23 degrees per tick or less. The bridge records rounded quaternion distances. Read the yaw and pitch columns for small corrections. One maple partly hides the far tip of the opening windup. Hardware feel and party play still need live review.

## Archived shorter cut • The bell falls

[Watch the phase change, sweep and dive](BellFall.mp4) · [Impact](Impact.jpg) · [HUD and impact timing](Combat.jpg) · [Full trace](Timeline.txt)

This is a silent 9.7-second recording in the isolated Unity 2022.3.62f3 editor, sampled every two simulation ticks at 30 fps. The camera footage omits the HUD. The stills include it. The player is Daniel in a solo standard hunt. The bridge weakened the first claw to one remaining HP above the phase boundary and used Q. Both rolls used ordinary combat inputs. The hunter then stayed grounded for the outward crest.

## What to watch

| Seconds after first claw | Event |
| --- | --- |
| 0–0.73 | Chuddle opens its eyes. |
| 1.40 | The jaw strikes the eastern bell tower. Destruction persists on the host and guest. |
| 2.20 | The camera returns and the hunter can reposition. |
| 3.50 | The first sweep begins tracking. |
| 4.92 | Sweep contact. The strip shows where to jump or leave. |
| 7.63 | The diving claw hits inside the fixed circle. The smaller ring counts down to contact. |
| 8.63–9.30 | The exposed claw charges a second wave. At 9.30 seconds it travels outward. |

[Old transformation](Mutation.jpg) · [New transformation](Bell.jpg) · [Dive without a roll](Dive.jpg) · [Scouts](Scouts.jpg) · [Other four picks](Roster.jpg)

The unrolled dive cost 605 damage. Both rolls protected Daniel in the recording. At age 582 the crest and nearby brood hit him. The HUD warning remains useful where the bank and brood hide part of the wave. The ritual can also strike a ruined belfry. The already-broken version was checked in simulation only.

## Difficulty

[100 paired scenarios](Paired.csv) · [Previous runs](baseline-stats.txt) · [Current runs](final-stats.txt) · [Default routes](Routes.txt)

The controller simulated five champions, two attack policies, two starting directions and five roll timings. Both builds won 63 of the same cases. For those wins, average duration rose from 38.7 to 51.4 seconds, evasions rose from 3.9 to 9.1, and health remaining fell from 68.7% to 52.4%. The overall win count rose from 69 to 71. Kaiser improved from 8/20 to 14/20. Sloan fell from 13/20 to 9/20. Daniel, Burger and Crab each stayed at 16/20. These are deterministic tests of timing and pressure. Human enjoyment, reaction time and live party difficulty remain open.

## Movement

[Before](Opening.jpg) · [Original trace](Trace.csv) · [After](Escape.jpg) · [Current trace](Traversal.txt)

At the first controllable frame use masonry 0, then hold forward 180 and 40 ticks, diagonal .707 on both axes for 45, then right for 25. The original route pinned Daniel at (12, 9.59) through both extra holds. He now passes the tower and reaches (17.89, 24.55). The start frame changed from 652 to 240. HuntClimb checks two towers, 24 angles, two directions and five champions.

## Reproduction

From a fresh isolated titan-rat worker run Authoring/ChudTools/Titan.ps1 -Take FreshName -Film. Use a new take name. The output in Library contains 291 clean frames, selected HUD captures and a timeline. Without -Film it saves the HUD sequence only. Follow [the worker guide](../../../Tools/README.md). Use Authoring/Frontend/Check.ps1 for the simulation and loopback, Duels.ps1 for combat, and HuntRoutes.ps1 with no arguments, then separately with -Climb, -Sever, -Compare and -Studies.

[Five confirmation rounds](Confirmations.txt) · [Unity coverage](Unity.txt) · [Other picks at first contact](Roster.txt)

Each confirmation repeated the frontend checks, duels, routes, traversal, sever, timing and study suites. The single loss in the optional studies was Sloan in experiment 6 with 29 boss HP left. Saved build scene order remains as configured. No player build, live Relay, hardware input, audio audition or GPU benchmark was performed.
