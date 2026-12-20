# VFX Studio

Open **Chud Select > Tools > VFX Studio** while playing a local training match. Cast once before scanning because many controllers build their renderers on demand. This is a Play mode preview. No scene save, shader reimport or prefab edit is required.

## A quick review

1. Cast Sloan's C and pause Unity before detonation. Type `LeafburstWard` into the search box and choose **Scan**. Select the renderer with that shader. A blank scan lists particle systems, trails and lines. Search any part of an object name, renderer type or first shader name to find meshes. Results include inactive objects and stop at 128. **Use selection** takes the first renderer in the selected hierarchy, so select the actual child when possible.
2. Check the material slot. Move `_Flow` to inspect the phase of the filigree. Toggle **Compare original** and **Preview edits**, then unpause and compare across another cast. A property override pins that value until restored, so this is useful for sampling an animated shader.
3. For a particle emitter, adjust lifetime, launch speed, size, emission rate, gravity or simulation speed. **Emit burst** adds 1–128 particles at the system's configured origin. **Repeat burst** uses editor time and stops emitting while paused. Capacity is enforced. For lines and trails try width and trail duration while moving.
4. Use **Save edits as new preset** before switching renderers. Pick a timestamp and **Load** to reapply to a matching renderer type and shader. Each preset is a local JSON file under `Library/ChudTools/Vfx`. Copy valuable presets into your review evidence before clearing Library. Only changed properties are stored.
5. Choose **Restore and release**. Switching targets or material slots, closing the window, reloading assemblies and leaving Play also restore the settings. To ship an improvement, update the owning material or effect code separately, replay with no overrides and run **Chud Select > Hero visual checklist**.

## Editor bridge

The editor API is `ChudSelect.Editor.VfxStudio.Command(action, id, property, value)`. It returns text or throws on invalid input. Use the bridge's matching action names. The following calls illustrate the C# contract.

```csharp
VfxStudio.Command("list", 0, "LeafburstWard", 0);
// Replace id with a live renderer instance ID from list.
VfxStudio.Command("inspect", id, "", 0);
VfxStudio.Command("edit", id, "_Flow", 1.25f);
VfxStudio.Command("restore", 0, "", 0);
// For a live particle renderer ID only
VfxStudio.Command("replay", emitterId, "", 12);
```

Inspect first for supported names and ranges. Color properties expose separate `.r`, `.g`, `.b` and `.a` channels. The bridge and editor window share one active target. Bridge edits use material slot zero unless the same target already has another slot selected in the window. IDs expire on despawn. Stop on errors and restore in a finally block. `VfxStudio.SmokeTest()` in Play creates a temporary emitter, checks property isolation, restoration and preset reload, then removes the emitter.

## Limits

- The tool edits module values and per-renderer shader property blocks. It cannot edit a shader without exposed numeric or color properties. Existing game code can overwrite modules or property blocks every frame. Compare in paused Play mode when this happens.
- Burst replay uses Unity's particle defaults. It does not recast an ability, trigger combat, reproduce script-supplied EmitParams, rewind already emitted particles or reconstruct a trail's history. Recast the skill to verify the whole effect.
- Replay blocks systems with enabled collision, trigger or sub-emitter modules or a non-default stop action. Use a local test session. Restoring values does not undo simulation events.
- Check readability in bright and dark backgrounds, an airborne cast and several overlapping effects. Capture matching angles for comparison. Record overdraw and frame cost separately with Unity's Frame Debugger and Profiler.

