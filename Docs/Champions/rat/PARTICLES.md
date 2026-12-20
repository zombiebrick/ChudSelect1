# Fallow Court · ambient motion

The lighting reference has warm windows set against cold outdoor shade. In the court, rising gold flecks draw the eye to the lanterns. The cooler, irregular lights stay close to the grass. A gust picks up copper leaves from the perimeter and carries them inward across the sunlit patches.

## Implementation

Three Unity Particle Systems share the Motes shader, with one material per effect. The court controller owns their lifetime. Each uses [manual emission](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.Emit.html) and [EmitParams](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.EmitParams.html) to set world position, velocity, lifetime, rotation, tint and size independently. The [Noise module](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.NoiseModule.html) adds a single octave of drift. The actor, target, combat random stream and movement rules remain independent.

| Effect | Nominal rate per second | Maximum live count | Detail |
| --- | ---: | ---: | --- |
| Maple leaves | 9 | 124 | Angular velocity, folded three-lobe silhouette, thin stem and center vein. Fall time scales with spawn height. |
| Amber sparks | 31 total | 88 | One shared system cycles through eight lamp anchors in steps of three. HDR core with an additive halo. |
| Fireflies | 8 | 62 | Slow flutter between 6 and 20.5 m from the middle. Individual pulse phases follow their tint. |

The 274-particle ceiling falls to 153 on hardware reporting less than 3 GiB of graphics memory or a shader level below 4.5. Emission drops to 55% there. These are tunable budget choices, not measured frame times. World-space simulation stays active when turning away from the lanterns. Emission catches up at most 80 ms per frame. Fade ramps near the ground and camera prevent cards from covering the player. Only leaves use distance sorting. Sparks and fireflies add light in the shader and do not create per-particle lights.

## Review in training

Check for a continuous drift across the courtyard, active sparks at every lantern, a clean transition on T reset and no near-camera flashes when zooming. Check the C portrait and HUD against the regular camera, then compare HDR and LDR. At 4K, inspect particle overdraw in the Frame Debugger and profile the three systems before raising the live counts. Unity Play mode and GPU timings remain with the integration chat.
