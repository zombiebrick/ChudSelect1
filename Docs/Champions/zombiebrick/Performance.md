# Zombie Brick performance
Integrating with Docs/Tools/README.md. Root owns the isolated worker. Initial reference Review/Masonry/FinalIdle.png and the supplied exposed screenshot show a mannequin stance with fixed eyes and no useful change between idle beats. Failure cases: static partial armour silhouette, detached hands drifting away from throw timing and ground clipping. Compare a fresh stationary idle, depleted idle, right and left toss, double Nya, tab contact, paw anticipation and recoil, return, airborne and moving character at the same angles.

## Animation changes and evidence

Ten passes in the animation workstream

1. Replaced the previous fixed pose with 27 rigid pivots and a Blender timeline. Rebuild with Authoring/ZombieBrick/Performance.ps1 or use -FromBlend to sample the edited timeline.
2. Shaped the 6.8 second idle around a glance and hesitant paw wave. Added asynchronous blinks, hair follow-through and ear flicks.
3. Added the depleted cower with a separate 130-frame rhythm. Crossfade from nine through eighteen spent bricks.
4. Authored separate forward and lateral strides, driven by distance. Reverse phase on retreat and mirror lateral steps.
5. Alternated throwing hands, gave unarmed scratches their own arc and added a short slip before each projectile leaves the shell.
6. Added Nya wink and opposite paw echo, swallow and hand-to-mouth Tab tracking, Recall embrace and overhead ultimate slam.
7. Layered vault, guard, hit recoil, landing and roll on the existing controller.
8. Added the heartbeat double pulse, jaw tremor and viscera sway. Pulse rate accelerates with exposure and Pickle Tab.
9. Reviewed the first ten Blender poses. Corrected the exposed inward arm pose, increased the greeting lift and coordinated with sculpt to cover the protruding pupil in the closed lid. Added separate gut follow-through to the stride, throw, cower and slam.
10. Fixed movement wrap discontinuity and determined jump ascent from replicated height. Re-baked on the booted sculpt and inspected all ten stills again. The covered pupil, visible hands by the cheeks, gesture, cape and leg silhouettes read in the second set.

Blender 5.3.1 generated 15 tracks and 142537 bytes. Re-export from editable Performance.blend matched SHA256 EF9CAA1B69D7835E1227407D5AA4040DD2DA74CCA30F78F6D1CF2BB20B603AE7. The exporter checks pivot presence, active tracks and closed loop rotations. Review/Performance holds the JSON audit with duration and active rotation counts and ten keyframes from Authoring/ZombieBrick/PerformanceReview.py. These stills hide selected bricks to inspect authored poses. Props, mixed animation layers and detached bricks require Play verification. The integration owner handles Unity and shared checks. Ground contacts at speed, armour intersections, network interpolation, attack sync and live visual quality remain open here.
