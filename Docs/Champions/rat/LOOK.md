# Lantern Quay · art and camera review

The requested direction across the project is gritty stylized realism. Author finished silhouettes in Blender, close the meshes, preserve curves and group distant meshes for culling. Reserve primitives for invisible gameplay proxies. Use responsive camera-facing foliage where it holds up. This implementation covers Daniel's training presentation. Other champions and shared assets remain under their owners.

[Blender reach study](../../../Authoring/Champions/rat/Harbour/sweep.png) · [Arch detail](../../../Authoring/Champions/rat/Harbour/detail.png) · [Animated coat proof](../../../Authoring/Champions/rat/Harbour/Wind.png)

## Reference review

Sucker Punch discusses stylized realism, lighting, wind, atmospheric depth, white balance and local tonemapping in [Real-Time Samurai Cinema](https://advances.realtimerendering.com/s2021/jpatry_advances2021/index.html). The quay uses a warm grazing sun against cool fog, coherent gusts and a global grade. Local exposure adaptation is outside this pass.

Sledgehammer's [Advanced Warfare post-processing presentation](https://advances.realtimerendering.com/s2014/) describes motion blur, bokeh and veil bloom. The training camera needs stable hit markers. It uses a restrained highlight halo, a distant Gaussian blur during draws and a short camera smear during Rush. Guerrilla's [Nubis](https://www.guerrilla-games.com/read/nubis-authoring-real-time-volumetric-cloudscapes-with-the-decima-engine) addresses animated skies in Horizon Zero Dawn. Our sky uses two scrolling density samples with a warm solar highlight. These are design comparisons. Performance and visual equivalence have not been measured against those games.

## URP 14 camera decisions

Reviewed the [Unity effect list](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/EffectList.html) and the 17 override classes installed in URP 14.0.12. Values are first-pass choices pending in-game calibration. The runtime volume uses layer 28 on the main camera. The inventory and portrait use their existing layers 29 and 30.

| Override | Decision and review point |
|---|---|
| Bloom | Threshold 1.03 on HDR, 0.84 on LDR. Rise on C confirmation and Rush. Watch white clipping on the three trails. |
| Channel Mixer | Mix 3% blue into green for cooler foliage. Check ally green versus hostile red. |
| Chromatic Aberration | Short edge separation on ignition and Rush. Disabled on the performance tier. |
| Color Adjustments | Mild contrast, reduced saturation and a small exposure lift. Recover some warmth during C. |
| Color Curves | Two internal control points to shape midtone contrast. Check coat detail near dark rocks. |
| Color Lookup | Leave off. There is no calibrated show LUT, and the live grading controls remain editable. |
| Depth of Field | Blur distant architecture beyond 18 units during the draw and channel on HDR. Keep the nearby dummy sharp. |
| Film Grain | Fine grain on HDR, stronger on the draw. Check low-resolution shimmer. |
| Lens Distortion | Up to -0.047 during the draw. Check screen-space HUD anchoring. |
| Lift Gamma Gain | Lift midtones slightly to keep the fur readable. |
| Motion Blur | Camera only, low intensity and clamped during Rush on HDR. |
| Panini Projection | Leave off at the normal 55-degree vertical field of view. Avoid moving world-space UI anchors. |
| Shadows Midtones Highlights | Slight blue shadow bias and warm highlights. |
| Split Toning | Cool mineral shade and firelit highlights. |
| Tonemapping | ACES with HDR and Neutral on LDR. |
| Vignette | 0.15 baseline, up to 0.375 on draw plus 0.045 during Rush. Smooth falloff through exhale and interruption. |
| White Balance | Cool ambient light warms during the draw. |

SMAA is requested on HDR tiers and FXAA on the performance tier. The project renderer assets and quality settings remain unchanged. Profile the effect stack and verify the cinematic moments alongside plain traversal, aim, inventory handoff, idle tail, sprint, Rush, Q and repeated autos. The shader and camera changes need a real Unity capture for evaluation.
