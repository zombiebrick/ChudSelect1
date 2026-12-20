# Replay Inspector

Open **Chud Select → Tools → Replay Inspector** during Play. Capture a short duel to check whether a hand meets the hilt, an impact agrees with the weapon arc, or a planted foot slides. This is an editor-only rolling recording of rendered poses. Scrubbing never rewinds the simulation, writes to the source skeleton or changes the live camera.

## Record a take

1. Enter an offline training match. In the Hierarchy choose the actor root containing the mesh and skeleton, such as the object with PickleController for Sloan. Click **Selection** or drag the root into the first field. Optionally drag a second actor root into the second field for contact checks.
2. Choose 2–5 Hz for a long transformation, 10–15 Hz for a combo or 30–60 Hz for a short impact. Click **Record**, return focus to the Game view and perform the action.
3. Click **Stop** promptly. The rolling buffer keeps at most 360 snapshots with a 256 MiB estimated geometry budget. Large rigs shorten the window. The time readout is relative to the oldest surviving sample. Use a lower rate if the opening has rolled off.
4. Drag the slider or use the step buttons to move by one captured sample. **Loop** starts from the current index and repeats the take at the selected speed. Pause the loop before changing speed. Recording ignores editor pauses. The game continues while reviewing unless you pause the editor separately.
5. Drag to orbit, Shift-drag to pan, scroll to zoom and click **Reset view** to return to the default framing. Disable **Follow** to retain root travel relative to the first captured position. Compare front and side angles, then use **PNG** to export the displayed pose to `Library/ChudTools/Replay/`. Copy evidence to the champion log before cleaning Library.
6. **Clear**, a new take, closing the window, exiting Play or reloading scripts releases the recording. Export evidence before leaving Play.

## Automation

From another editor tool on the main thread, use `ChudSelect.Editor.ReplayInspector.Command`. Recording by command captures the specified primary actor alone. Leave the editor running between commands so successive Game frames can arrive.

```csharp
ReplayInspector.Command("record", actorRoot);
// Perform the action in Play, then on a later update
string status = ReplayInspector.Command("stop");
ReplayInspector.Command("seek", frame: 0);
ReplayInspector.Command("orbit", yaw: 90, pitch: 10, distance: 7);
string path = ReplayInspector.Command("export");
ReplayInspector.Command("clear");
```

**status** returns the recording flag, count and selected index. The **seek** index starts at zero. Use the number of recorded samples, not the Unity frame number. **export** optionally accepts an index. Invalid actors and indices raise exceptions. Export only after recording a visible actor.

## Scope and acceptance

**Studio** is on by default. It lights opaque geometry with a neutral clay material and excludes transparent effects, lines and trails for silhouette checks. Uncheck it to inspect source materials and trails under preview lighting. The same choice applies to PNG exports. Editor scripts can call `ReplayInspector.Command("studio")` or `ReplayInspector.Command("materials")`.

The preview draws frozen skinned and static geometry, dynamic mesh copies, line and trail geometry, materials and property blocks under separate preview lighting. HUD and portrait layers 29 and 30 are excluded. Texture references and shader time can still change. Particle systems, scene lighting, audio, gameplay events, terrain and objects outside the chosen hierarchies are excluded. Compare against a normal gameplay capture for those. Sampling and mesh baking cost CPU and memory. Stop and clear before profiling gameplay.

Smoke check with two rapidly different poses. Seek the first pose, orbit 90 degrees and export. Seek the final pose, export again and confirm different silhouettes. Check that the live actor and Game camera remain under normal control. Clear and verify that the frame count returns to zero.
