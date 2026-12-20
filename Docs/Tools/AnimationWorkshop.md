# Animation Workshop

Open **Chud Select > Tools > Animation Workshop**. The editor window reads transforms and previews a skeletal reconstruction. Scrubbing and blending leave gameplay and assets untouched.

## Inspect a live attack

1. Enter Play in training. Choose **Sloan** for the first friendly PickleController, or select a character root in the Hierarchy and click **Selected**.
2. Set **Floor Y** to the world height of the test surface and **Ankle band** to the maximum ankle height for a planted foot. Defaults are 0 and 0.4 m.
3. Click **Record live**, refocus the Game view, perform a charged attack, then click **Stop**. Each take holds up to 900 samples. Editor updates can skip rendered frames. Check tick and time before diagnosing a jump.
4. Drag to orbit, scroll to zoom and use the arrows or slider to step. Gold shows Sloan's blade and the last 20 tip segments in his human form. **Track joint** highlights a joint and reports its world position.
5. **Pin** a contact pose, move to recovery, enable **Ghost** and drag **Blend to**. This interpolates local position and scale linearly and rotations spherically. The gold weapon trace appears only at zero blend. Coordinates and diagnostics always describe the raw cursor pose.
6. Use **Next flag** to inspect amber marks. **Export CSV** saves measurements to `Library/ChudTools/Motion-*.csv`. Export before recording again, sampling a clip or reloading scripts. Takes are held in memory.

The rig is fixed at record start. For a newly spawned Warden, start recording after it appears. Choose a smaller root if the hierarchy exceeds 512 tracked transforms. Skinned rigs use skin bones and their ancestors. Other rigs use all descendants.

## Interpret flags

| Measurement | Review condition |
| --- | --- |
| Lowest | Ankle or live Sloan blade tip more than 2.5 cm below the floor |
| Slide | Horizontal ankle speed above 0.65 m/s when both consecutive samples are within or below the ankle band |
| Hilt gap | Live Sloan primary hand more than 24 cm from the grip during an unembedded combo outside E |
| Plant drift | Tip moves more than 5 cm from the start of an embedded interval |

Sloan uses his rig indices for ankles. Other rigs use names containing foot or ankle. NaN means unavailable. Check intended embeds, pivots and slopes in Play before treating a flag as a bug. These are joint checks. Mesh clipping requires visual inspection.

## Sample a clip

Choose the matching model root at rest, assign a **Generic clip** and click **Sample**. Aim for an unparented root at origin with identity rotation and unit scale. The workshop evaluates explicit local position, quaternion and scale curves by relative path at about 60 samples per second, capped at 900 across the full clip. Unbound channels retain the current pose. Use live capture for Humanoid retargeting, Euler curves, procedural weapons, IK or controller transitions.

## Editor automation

Use static methods on `ChudSelect.Editor.AnimationWorkshop`. Call `StartCapture(root)` in Play, allow game frames to pass, then call `StopCapture()`. Use `Count` and zero-based `SelectFrame(index)` to inspect raw samples. `Export()` returns the CSV path. `SmokeTest()` checks a synthetic clip for interpolation, contact, sliding and preservation of the original transform.
