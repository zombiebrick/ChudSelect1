# Environment Studio

Use **Chud Select → Tools → Environment Studio** to compare the same shot under different fog and key lighting. Work in Play mode in an offline scene. The window has no scene or asset save operation.

1. Frame the shot in Game view. Choose **Scan scene** to record the current baseline. **Copy report** keeps that snapshot available before another scan overwrites it.
2. Click **Pause to compare lighting**, then **Capture original and begin preview**. A holds the original. The directional light is the scene sun or the strongest active directional light in the active scene.
3. Choose Dawn, Blue hour or Woodland, or change fog colour, falloff and lighting manually. These edits show B. Compare using **Show original** and **Show preview**. Check silhouette separation, ground contact shadows, the horizon and combat readability. Check fog in Game view because the Scene view fog toggle is independent.
4. **Save B locally** writes a single reusable look to `Library/ChudEnvironment.json`. **Load saved look** applies it to another captured shot. **Restore and end** returns to A. Resuming, closing the window, exiting Play mode and script reload end the preview. Restore before stepping, switching scenes or editing the same light in another tool.
5. To publish a look, transfer only reviewed values to the owning shared environment setup separately. Verify during normal gameplay because runtime lighting scripts may override static settings.

## Reading the assessment

A scan replaces `Library/ChudEnvironment.txt`. Counts cover enabled components on active objects in the active scene. Main camera candidates use layer and bounds tests. LOD, occlusion, batching, particle simulation and actual GPU cost require the Unity Profiler or Frame Debugger. Up to twelve missing or unsupported material renderers are linked in the window.

Transmission estimates describe the fraction of unfogged light remaining at each distance using the selected fog equation. Custom shaders, skyboxes, camera depth and post processing can change the final result. A high transmission at the far clip suggests checking for geometry popping into view.

The Play mode integration check `ChudSelect.Editor.EnvironmentStudio.SmokeTest()` applies a temporary fog and light sample, verifies the response, restores it in a finally block and checks the original settings.
