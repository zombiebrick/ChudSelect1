# Titan Hunt play review

[Opening film](CloudDescent.mp4) · [Phase two](BelfryImpact.mp4) · [Sloan before and after](SloanReview.jpg) · [4K outline crop](Outline4K.png)

The integration owner ran offline Unity Play with repeatable inputs. A second reviewer inspected the captures and code independently. The clips use the game camera without OnGUI and a separate mix of game sounds. Daniel's Q was staged at the end of phase one. Sloan used normal movement, attacks and roll inputs.

## Addressed in this pass

- Chuddle's face and claw surfaces were blending in the sky. The cloud bank now obscures the shoulders and lower edge of the face. The eyes, brow and pincers read solid.
- The claw shots tracked a fading wrist. A fixed destination gives the hands room to curl into frame. An angular ridge intersecting the close cameras is excluded during those two shots.
- The three thieves used a running cycle even while stationary. They approach from the slopes, take a guarded pause, then rush the relic. Travel controls stride and leg movement.
- An already broken tower could take no new damage. The host now records a fresh crater and the camera frames the belfry before impact. The impact launches broken stone and a low dust front. The earlier ruin timestamp survives. Intact tower verified visually, prior destruction checked in simulation.
- The old outline used a 960-wide point-filtered mask. Filtered coverage and visibility now use separate channels. The UHD close-up still shows fine noise around fur and whiskers.

## Remaining observations

1. **High priority, reading the dodge.** On a low free-look angle the descending tip can enter view only a frame before impact. The ground ring follows raised banks and looks U-shaped in Sloan frame 1640. The player must rely heavily on that ring and audio. A timing cue near the feet could help without taking control of the camera.
2. **Close combat visibility.** At 1676 the sword, pincer, rock and swarm compete with the silhouette. Some outlines trace internal equipment edges. Daniel's fur gives a finer but still noisy edge. Test occlusion and selective effects reduction before increasing outline brightness.
3. **Opening pressure and balance.** An idle Sloan lost 429 of 2160 HP before the first targeted hammer, then another 683 through tick 588 including bites. In the controlled [timing matrix](HuntTiming.txt) Sloan won 5/20, Kaiser 10/20 and each other hero 16/20. These are fixed input routes, not player win rates. Rolls initiated 20 ticks early lost all 20 runs. Rolls 8 ticks early won 17/20. Investigation should distinguish attack commitment from warning readability before tuning damage.
4. **Contact feedback.** The first short hold gave Sloan no credited damage. After turning, Q and the next hold brought the counter to 438. It stayed there during the final roll and hold. This sample does not establish a hitbox bug. The game could distinguish armour hits, misses and health damage more clearly.
5. **Cinematic polish.** The thieves briefly merge with the foreground after the theft. There is a short sky beat as the second hand enters. Green ichor competes with the grey masonry near the tower impact.
6. **Other scenarios.** [Standard routes](SolidRoutes.txt) won 14/15 skilled tests and no basic-only runs. [Sever](HuntSever.txt) passed 5/5. [Studies](HuntStudies.txt) won 48/50 with Daniel and Kaiser losing study six. No balance changes were made based solely on these simulations.

[Baseline inputs](SloanBaseline.txt) · [Sloan play trace](SloanPlay.txt) · [Change Review](SolidCoverage.txt)

The paired Sloan shots show the first outline revision and the original on the left. The 4K crop is from the final filter on Daniel. Real-time 4K performance, live Relay, hardware audio and standalone builds remain unverified.
