# Pickle Tab HUD

For Zombie Brick only, press E in solo training and capture HUD after 18 ticks, then after 61 ticks. Expect the printed tab above the centre reticle at 18 and a clear screen at 61. The parent integration owner handles Unity, coverage and frontend checks.

The previous GUI routine rotated an atlas region and drew 26 boxes. The new HUD samples a single frame from [the 16-frame sheet](../../../Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/TabFlipbook.png) on repaint. Buff timing and world effects are unchanged.

From the project root run Blender 5.3 in background with factory startup and -P Authoring/ZombieBrick/Tab.py. The editable Tab.blend lives alongside Atlas.png in Authoring/Source/ZombieBrick. Inspect Authoring/Build/ZombieBrick/Tab/TabFlipbook.png before copying it to Resources/ZombieBrick with its existing metadata.

Reviewed all frames in reading order. The opening edge (1), lift (2), turn (3), forward snap (4), overshoot (5), rebound (6), readable face (7), counterturn (8–9), settle (10–12), upstroke (13), fall (14–15) and trailing edge (16) stay inside their cells. The first pack doubled the gamma. The second preserved the original colour values. The Blender alpha bounds assertion passed all frames, with at least 15 clear pixels on every edge. Unity screen placement and guest playback remain separate integration checks.
