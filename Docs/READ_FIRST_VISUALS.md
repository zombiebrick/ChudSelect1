# Read first when building a hero, environment or effect

Run **Chud Select > Hero visual checklist** in Unity. Scan once after import and again in a playing match. Add new champion IDs, controller types and must-load assets to the Heroes array in Assets/ChudSelect/Editor/HeroVisualChecklist.cs. Repeat for transformations, summons and alternate skins. A green import check does not certify motion, art direction or performance.

## Before authoring

1. What does the player need to recognize at normal zoom in the first half-second? Capture the same camera in the training ground and the darkest and brightest lane sections. Keep the surrounding foliage, weathered masonry and sky visible for colour comparison.
2. Which shared controller, rig, shader and VFX resources already solve part of the problem? Trace gameplay events to the renderer, including host and guest. Reuse the shared path in every mode. Keep presentation timing independent of gameplay. Review Docs/SourceMap.md and Authoring/README.md. Inspect PortReference as read-only evidence.
3. What are the silhouette, material, light direction and visual hierarchy? Write down three concrete failure cases and record a baseline before editing.

## Model, surface and light

- [ ] Save editable Blender sources outside Assets. Inspect scale, transforms, weighting, silhouette and all LODs. Test the nearest cinematic camera. Model forms that need parallax and self-shadow. Reserve cards and flipbooks for transient particles.
- [ ] Assign UVs, believable texel density and material-specific wear. Check rock fractures, grain direction, fabric folds and edge wear under moving light. Use licensed or project-owned texture sources. Use sRGB for colour, linear for masks and the normal-map importer for normals. Inspect mips, compression and oblique surfaces in motion.
- [ ] For opaque hero shaders use Assets/ChudSelect/Art/HeroLighting.hlsl. Match visible deformation and clipping in shadow, depth and depth-normal passes. Check both lit and occluded faces. Apply indirect occlusion once, keep emissive accents independent and test without SSAO. Avoid baked black cavities plus heavy screen-space shading.
- [ ] Inspect skin, bark, metal and cloth separately under the same key light. Check contact shadows under boots, fists and weapons. Confirm fog, shadow distance and outline behaviour in the actual venue. Avoid global brightness changes to repair one material.

## Motion and effects

- [ ] Can a player distinguish anticipation, contact, recovery, danger radius and team from the other end of the encounter? Watch at full speed, then step through contact frames. Check hands, feet, props, chained input, cancellation, replay, death, respawn and two consecutive running jumps.
- [ ] Give the effect a physical source. Bind growth to animated bones. Time Unity ParticleSystem bursts to crossed events, including multi-tick frames. Layer short directional debris, lingering dust, a light response and a quieter recovery. Reuse textures and emitters. Cap particle counts and test overlapping casts.
- [ ] Keep the HUD readable. Test obstructions during camera moves and restore camera, HUD, shadows and audio on every exit. Respect shake and performance settings. Compare bloom at normal exposure in motion, including bright foliage and thin edges.

## Review loop

1. Capture before and after at matched resolution, camera and lighting. Include a real-time clip, frame strip, gameplay view, close-up, enemy perspective and a crowded fight. Use a clean isolated editor when the shared project is in use.
2. Ask a second reviewer to identify the weakest moment, name the exact frame and describe the concrete defect. Change the model, timing, lighting or effect at its source. Recheck the whole sequence and the other champions sharing changed assets. Repeat while material issues remain.
3. Use Frame Debugger for passes and the Profiler for GPU time, allocations, overdraw and draw calls. Compare high and performance profiles on the same machine. Document unmeasured costs and untested scenes.
4. Paste the editor report and capture paths into Docs/Champions/<id>/MIGRATION.md. Record Blender checks, motor and guest tests, Unity Play results and remaining visual risks separately. Update MIGRATION.md.

## Reference shelf

- [URP 14 ambient occlusion and depth normals](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/post-processing-ssao.html)
- [URP 14 Lit surface inputs](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/lit-shader.html)
- [Bloom threshold and filtering](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/post-processing-bloom.html)
- [Unity 2022.3 texture import](https://docs.unity3d.com/2022.3/Documentation/Manual/texture-type-default.html)

## Transformation and prop continuity

- [ ] Never use a shrinking character, transparency fade or unexplained despawn to stand in for a transformation or exit. Stage an entrance, weight transfer and physical exit at full scale. For buried models check the last visible frame against actual ground height. Retract root tips along their paths in reverse order.
- [ ] Track the hand, holder, socket, release and landing for the entire prop path. Check the centre of mass during free flight. Compare a front and side shot at contact. Verify every attachment against animated bones, especially in crouched or twisted poses.
- [ ] Check the return with the same care as the entrance. Review forced and voluntary exits, recovery, camera handoff, the first playable frame and another cast.
