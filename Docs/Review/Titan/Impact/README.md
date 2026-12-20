# Chuddle · impact review

[Continuous Unity take](../Impact.mp4) · [Route results](Routes.txt)

Sloan starts on the castle walk, enters the courtyard and takes both the sweep and the overhead attack. The motion comes from two simulation ticks per captured frame. The muted worker exports Unity pixels. Blender adds the offline cue mix. Run `./Authoring/ChudTools/TitanFilm.ps1 -Take NewName -Slam` on a fresh paused titan-pickle worker and use `Authoring/Source/Titan/reel.py` to encode it.

| Tower | Sweep | After withdrawal |
| --- | --- | --- |
| ![Bell tower](908.png) | ![Earth and shale](1107.png) | ![Permanent trench](1252.png) |
| [Overhead impact](1353.png) | [Crater orbit](pit1252.png) | [Daniel attacks a leg](Leg.png) |
| [Climb](HighCourt.png) | [Rampart breaks](Collapse.png) | [At ground level](Fallen.png) |
| [Defeat](lose.png) | [Retry](retry.png) | [Victory](win.png) |

[Walk](0140.png) · [Reveal](0588.png) · [Tower](0898.png) · [Debris](1106.png) · [Hit feedback](1176.png) · [Windup](1332.png) · [Contact](1352.png) · [Ejecta](1360.png) · [Aftershock](1376.png)

The final HUD run repeats the same inputs. See [sweep](Hud1088.png), [150 damage](Hud1176.png), [overhead warning](Hud1332.png), [605 damage taken](Hud1352.png), [ground rupture](Hud1360.png) and [timeline](Timeline.txt). [Play](Play.txt) and [Edit](Edit.txt) each recorded 217 passes with the preserved build order flagged. [Selected loopback checks](Contracts.txt) cover the host and guest. The first row and crater orbit above are earlier V5 stills before the last overhead staging, ground warning and crusher alignment changes. The leg hit is from V4. The result captures use editor-supplied lethal damage and invoke the retry callback. The repeated take skips the procession. The player must still kill Chuddle.

## Lighting in the High Fidelity renderer

Titan uses the training camera's runtime URP Volume and the shared hero lighting functions. The numbers below are the resting gameplay values. Combat effects can briefly override them.

| Control | Value |
| --- | --- |
| HDR tone mapping | ACES |
| Color Adjustments | Exposure −0.22 EV, contrast +23, saturation −5 |
| White Balance | Temperature +9, tint +5 |
| Vignette | Intensity 0.27, smoothness 0.48 |
| Bloom | Threshold 1.19, scatter 0.52, intensity 0.32, four iterations |
| Shared SSAO renderer feature | Depth normals, full resolution, intensity 0.5, direct lighting strength 0.25, radius 0.25, falloff 100 |
| Directional light | Euler 21°, 159°, 0°. Intensity starts at 1.04 times scene daylight, settles at 0.70 after reveal and reaches 0.99 on victory |
| Vespers exponential haze | Starts at 12 m, density 0.0058, height falloff 0.064 per metre. A separate moving cloud mask covers the brow and jaw |

Bloom responds to brightness. Other bright effects can cross its threshold. Lite or non-HDR configurations can differ. The distant city is a backdrop. Only authored destructible structures, props and terrain take damage. Craters survive until the hunt ends. The review does not measure hardware audio, online Relay latency or sustained frame cost.

## Strategy check

Use `./Authoring/Frontend/HuntRoutes.ps1 -Compare` for [100 deterministic runs](Pairings.txt). This pairs a fixed-leg controller and a controller that changes legs when the current one is unavailable. Each uses the same movement, Q, escape, attack and defense policy. Vary the starting leg and lead time for guard across five kits. These are scripted outcomes, not estimates of player win rates.

| Kit | Stay on one leg | Change legs |
| --- | --- | --- |
| Daniel | 0/10 | 10/10 |
| Ben | 10/10 | 10/10 |
| Sloan | 10/10 | 10/10 |
| Kacper | 10/10 | 10/10 |
| Crickykaiser | 0/10 | 9/10 |

Ben finishes faster on one leg, averaging 20.1 seconds against 25.6 when switching. Daniel and Crickykaiser account for all the losses on a fixed leg. The trial tests one kind of adaptation. It does not test human aim, varied builds or teamwork.

[Mode picker](Modes.png)
