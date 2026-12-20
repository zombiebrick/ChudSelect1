# Sound Design Studio

Open **Chud Select → Tools → Sound Design Studio** in Edit mode. This is an offline editor mixer. It never changes game cue mappings, scenes, import settings or source clips.

1. Drag a project audio clip into the first slot. Click **+ Add layer** for each additional sound. Use standalone mono or stereo clips imported with **Decompress On Load**. A missing or unsupported active clip prevents mixing. Mute it or assign another source.
2. Try a blade sweep at 0 ms, stone contact at 190 ms, then debris at 245 ms. Tune start time, gain and pitch for each layer. Pitch changes speed and duration together. **Solo** isolates one or several layers. Mute takes priority.
3. Click **Audition** after each change. Unity's editor preview channel plays one stereo mix. **Stop** can also interrupt unrelated previews in that channel. **Analyze** calculates the waveform and meters silently. Red peaks exceed digital full scale. The meter counts individual over-range channel samples before clamping and reports the first overload time. RMS is measured over the full mix including leading silence. Lower the master to leave headroom.
4. Name the recipe and click **Save preset**. **Load** replaces the current mix, so save drafts first. Save two named variants to compare them. Recipes live under `UserSettings/ChudTools/Sound/` and reference clip GUIDs. They remain local and survive source moves that retain the original meta files.
5. **Export WAV** renders a new timestamped 48 kHz stereo PCM16 file under `Library/ChudTools/Sound/` and reveals it in Explorer. Export stops on clipping. Both playback and export stop at 12 seconds. Move approved files out of Library before clearing caches. Review in-game spatialization and loudness separately.

The integration smoke entry point `ChudSelect.Editor.SoundStudio.SmokeTest()` uses two generated impulses to check timing, stereo peak detection, solo, WAV byte length, local recipe serialization and Unity preview API availability. It does not audition audio or write any files.
