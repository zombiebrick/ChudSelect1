# Sloan and Heartwood Warden handoff

This supersedes the pre-Stillgrove checkpoint in MIGRATION.md for Q, E and R. Keep hooded Sloan, pickle ID and the main thread's Stillgrove C and GrovePose. Timings use 60 simulation steps per second.

## Moves

* Q tracks the reticle independently of travel. A sharp turn from a sprint brakes for seven ticks and bounds toward aim for eleven. Jumping is available during each auto. Running jump Q1 and Q3 carry takeoff velocity through the natural arc, hold the windup at the apex and land the hit just before touchdown. Stationary plunges retain the faster drop. Q2 and E cast in flight. C and R queue for legal ground contact. The fallback takeoff speed accounts for slows.
* Clicking during the E return dash sends the blade back from the plant. Sloan catches it 3.35 m above the midpoint of the return path at tick 16 and dives onto the original mark at tick 32. Arrival damage (115) and eruption (340) resolve together there. The last dash tick accepts the catch. After an ordinary arrival a click within the 27-tick window uses a 12-tick local hop and only the slam damage.
* E erupts in a 3.2 m radius with 1.32 s launch. The 1.4 s kneeling recovery holds the blade at 19 degrees for 55 ticks and retimes clip 10 for two tugs and release by tick 84.
* R begins on the ground with 276 protected ticks. Sloan draws the sword into his chest, buckles and is wrapped in vines as the Warden rises around the heart. The active form lasts 1080 ticks with 28% damage reduction. Recast R to exit early. A committed leap or airborne stone resolves before the return. On either exit the Warden collapses into roots, Sloan reforms and hovers, then the sword erupts on tick 78. Control returns after 104 protected ticks. The 80 s cooldown starts on return.
* Warden LMB smashes 2.1 m ahead in a 3.65 m radius on tick 30 of 52 for 225 damage and 28% slow for 0.65 s. Q Earthfall is a grounded slam on tick 48 of 76, dealing 390 in a 6 m radius centered 3 m forward with a 0.6 s launch and 5 s cooldown. C Bough Leap travels up to 12 m inside the arena, peaks at 5 m and lands after 45 ticks for 310 damage and a 0.85 s launch in a 5.4 m radius. Leap cooldown is 330 ticks.
* E Stonecast uproots a boulder aimed at a locked terrain point up to 22 m away. Release on tick 46, impact on 74 of 80. Deals 280 once in a 4.2 m radius and always roots surviving non-structure targets for 1 s. Six second cooldown. A stun before release cancels the throw. Buffer the next Warden attack in the last 12 ticks of recovery.

* Aim down at 75 degrees to target Warden C and E at your feet. Maximum reach stays 12 and 22 metres.
* In human form each damaging auto or Q adds one mark per target, refreshed for six seconds. The fifth consumes the marks and roots for one second. The E catch follow-up is excluded. A rooted target can still attack.

## Presentation and review

[Editable Warden](../../../Authoring/Source/pickle/HeartwoodV2.blend) and [Blender preview](Previews/HeartwoodV2.png). The Warden uses one welded skin with 16 bones. Its bark now uses a separate shader branch with luminous eyes and core. Check the two-hand ritual grip, vine growth, maul contact, ground indicators and sword regrowth in Unity.

LocalArena supplies the buttons. HeartwoodSolo has no separate input listener. BindTarget attaches the camera component for the local friendly actor. For an unbound review camera call HeartwoodSolo.Apply(lens, actor, combat) once after regular camera placement. Check orbit clearance, transition to widened framing and ordinary camera on return.

RosterCheck now spans 1420 frames. It adds 66 frames for early extraction and 44 for late extraction. Photograph precedes simulation, so allow one step when selecting captures. Old sequence.py indexes need remapping for later shots.

| Physical frame | Event |
| --- | --- |
| 492 / 508 / 524 | Early click, catch, impact |
| 538 / 608 / 660 | Planted blade check, release, Q3 |
| 688 / 956 | Second segment reset, quick throw |
| 1128 / 1140 / 1152 | Ordinary arrival, late click, slam |
| 1276 / 1334 / 1386 | Q1, Q2 and Q3 contacts |

## Verification

See the Heartwood V2 entry in [the migration log](MIGRATION.md) for Play mode results and the Blender publish command. Source and published HeartwoodV2.bytes share SHA-256 B8A54646A0C37BBEB5FE17F3577243AD226A06C7CC1A24422FAD538B68AB9059.