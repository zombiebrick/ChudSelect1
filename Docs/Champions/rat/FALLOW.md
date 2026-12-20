# Fallow Court · 17 December 2026

[4K Blender plate](../../../Authoring/Champions/rat/Harbour/Fallow/Court4K.png) · [Chase-camera study](../../../Authoring/Champions/rat/Harbour/Fallow/chase.png) · [Wind proof](../../../Authoring/Champions/rat/Harbour/Wind.png)

## Reading the references

The old deck occupied most of Daniel's default view with a high-value repeating pattern. Its sedge shader emitted a constant colour even inside the character shadow. The pale stone, uniformly spaced bridge and regular perimeter signals competed with the target. The reference scenes use an irregular foreground, strong middle-distance silhouettes, small warm sources and cooler, lower-contrast distance layers. The close foreground texture alone cannot produce that separation.

The new ground bake has approximately 83% meadow and 14% worn stone coverage, with the rest soil and soft transitions. Winding paths intersect beneath the start and target. The player still walks on the same level collision surface. Autumn maple sprays and ivy break up the ruin edges. Deeper layers use fir silhouettes, three ridge profiles and two nave silhouettes. The largest landmark has a 62 m authoring height before scale and a base roughly 93 m from the arena centre. The window is a nearer carved structure. The main camera keeps the original yaw and lifts the horizon into view by lowering the chase position and easing the pitch at ordinary zoom. Close zoom and steep angles taper out the change.

## Research and implementation decisions

- [Kesta's breakdown of Skyrim lighting and weather](https://stepmodifications.org/wiki/User%3AKesta/LightingWeathersPostProcessing) distinguishes fixture placement, weather, cell lighting and image-space changes. The [Step preset discussion](https://stepmodifications.org/forum/topic/19859-step-skyrimse-enb-by-step-modifications/) shows how fire, ambient light and wet reflections need to be balanced together. Lantern light is tied to the first authored lamp transform. One folded eight-sector distance function supplies local illumination instead of eight shadow maps. Daylight still supplies real directional shadows. The visible glass receives HDR emission, while warmer light pools reach the wall, foliage and ground.
- The public [Skyrim Community Shaders grass lighting source](https://github.com/community-shaders/skyrim-community-shaders/blob/dev/features/Grass%20Lighting/Shaders/GrassLighting/GrassLighting.hlsli) models thin surfaces, clump normals and canopy occlusion. The [collision feature](https://github.com/community-shaders/skyrim-community-shaders/blob/dev/src/Features/GrassCollision.h) exposes wind response separately from movement. This pass gives the blades darker roots, a view-dependent warm transmission term, shadow reception, lateral movement and a local bend field. The player and the breeze act independently. No extracted commercial assets or external plugins were used.
- [Cain Rademan's Unity grass implementation](https://github.com/cainrademan/Unity-Grass) and [Cyanilux's URP example](https://github.com/Cyanilux/URP_GrassGeometryShader) informed the choice of tapered blades and shadow reception. Our 1,760 clumps share one indexed mesh with 61,600 vertices. The CPU updates cut times on swings. The GPU does the camera-facing deformation and regrowth. Canopy cards use a separate alpha-tested shadow pass. The ground uses two 2,048-square map bakes plus a tiled wear texture for close-range breakup.
- [URP Fog Volumes](https://github.com/sinnwrig/URP-Fog-Volumes) demonstrates volume integration in Unity. The local [sunlight pass](ATMOSPHERE.md) accumulates directional shadow visibility into one low-resolution field. The distant environment also uses a height- and direction-dependent haze function so lower tiers retain depth without the volumetric pass.
- [PostProcessingURP](https://github.com/8izips/PostProcessingURP) and [KinoBloom](https://github.com/keijiro/KinoBloom) informed the review of effect stacking and threshold control. We retained the installed URP stack and an original camera pass. Glare is strongest on fireglass and ignition. The [override review](LOOK.md) covers all installed categories. Current base bloom is 0.31 before quality scaling. Exposure is +0.05 EV on HDR and −0.09 EV otherwise.
- The [Unity particle system](https://docs.unity3d.com/2022.3/Documentation/Manual/class-ParticleSystem.html), [Noise module](https://docs.unity3d.com/2022.3/Documentation/Manual/PartSysNoiseModule.html) and [Renderer module](https://docs.unity3d.com/2022.3/Documentation/Manual/PartSysRendererModule.html) informed three [environment systems](PARTICLES.md) and two [character systems](ACCENTS.md). World-space emission leaves debris behind moving characters. The added systems have a combined ceiling of 346 particles at full settings. Extra systems already owned by the shared kit are outside that count.

## Diagnostic boundary

The first screenshot shows the replacement deck, reeds and weathered carry material. A still cannot demonstrate motion or establish which coat pass ran. Blender read the actual Daniel.fbx and found 33,675 free tips in its corner colours. The saved fur material GUID resolves to the shared coat shader. The original idle wind depended on a late material-property update. The new Gust variant clones the existing material slots in memory, preserves their paint and face parameters and drives phased lift and lateral flutter from shader time even at zero input. The forward, shadow and depth passes use the same deformation. At editor startup in training, look for the Gust movable-tip count and active shader name. The expected name is ChudSelect/Daniel/Gust. The offline fixed-pose animation is an independent reproduction of the formula. Confirm imported colour alpha, idle movement and the stowed prop's clearance from above and behind in Play mode.

## Checks and rebuild

The FBX reimport audited 36 meshes and 174,668 triangles. All solid meshes were checked for manifold edges, winding and positive triangle area. Canopy and fir sheets intentionally have open boundaries. The grass mesh adds 36,960 triangles. Frustum rejection, overdraw and real GPU timing remain unmeasured. All presented Blender shots use their own lighting and the separate Flow pose. They are not URP footage. The Blender camera proof cannot validate the animated shaders, particle sorting, gameplay overlays, stow transition or GPU cost.

Run the following from the project root. The editable scene and media live under the rat authoring folder. Save manual variations separately before rebuilding. Review the audit and previews before copying the five approved files to the champion resource folder. Keep Unity metadata intact.

~~~powershell
$b='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$h='Authoring/Champions/rat/Harbour'
$f="$h/Fallow"
& $b -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$f/meadow.py"
& $b -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$f/grove.py"
& $b -b --factory-startup --disable-autoexec "$f/Fallow.blend" --python-exit-code 1 -P "$f/proof.py" -- --full
& $b -b --factory-startup --disable-autoexec Authoring/Champions/rat/Flow.blend --python-exit-code 1 -P "$h/wind.py"
node Authoring/Champions/rat/package.cjs --wind
node "$h/shaders.cjs"
~~~

The resource set is Fallow.fbx, Moor.png, Relief.png, Autumn.png and Fir.png. LanternQuay remains the fallback and supplies the lagoon and target. Avoid placing any blend files inside Assets.
