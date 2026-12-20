# Daniel · reactive particle accents

RatAccents samples the player once after TrainingPlayer.LateUpdate. The two particle systems operate in world space, so flecks stay behind as Daniel moves. The script observes hit counters, sprint state, the animated paw transforms and the existing cigarette prop. No changes to the simulation, damage, timing, terrain collision or tail.

## Effect design

- A confirmed slash adds five directional amber streaks at the near rim of the target. RatParticles already supplies the radial core and status cues. The hit counter and swing serial must both advance, preventing idle replay and missed autos from triggering this layer. The current single-dummy scene uses target zero.
- A lit cigarette releases tiny rising flecks only during C and the first part of a successful exhale. The source is the existing Small Cig coal segment, currently child six, aligned to the same local axis as RatSmoke. The existing smoke, ignition and Rush effects remain intact.
- Each rear paw must first rise above 0.202 m and return below 0.148 m. Grounded sprints then kick up three tumbling leaf silhouettes per paw. An analytic approximation of the Fallow path bake limits leaf scatter on the paving. Very low frame rates may skip a paw-height transition.

## Technical choices

Unity 2022.3 supports immediate [ParticleSystem.Emit](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.Emit.html) calls and per-particle [EmitParams](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.EmitParams.html) overrides. This pass uses event-driven position, velocity, lifetime, rotation, size and tint. The [main module simulation space](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.MainModule-simulationSpace.html) keeps the particles in the arena after launch. The [renderer mode](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystemRenderer-renderMode.html) stretches sparks along velocity while the leaves rotate independently.

Flecks.shader uses the particle UV and color streams. Leaf silhouettes have serrations, a curved midrib and two differently lit faces. The spark pass uses a tapered hot core and lower-energy halo. Emission, shape generation, shadow casting and particle collision are disabled. Two systems and two materials are allocated at setup, capped at 40 leaves and 32 sparks. A separate seeded generator avoids touching simulation or global Unity random state. Reset clears particles and contact latches. The controller disposes both systems and materials.

## Verification handoff

Reviewed TrainingPlayer, RatParticles, RatSmoke, RatGait and RatCombat. Unity Play mode and render costs require the integration chat. In training, compare a hit and miss, watch a C success and interruption, then sprint through grass and over an old path. Check planted turns, jumps and resets. Inspect the game camera at native resolution for clipping, bloom overload and blade aliasing.
