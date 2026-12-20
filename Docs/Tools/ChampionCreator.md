# Champion Creator

Open **Chud Select > Tools > Champion Creator**. Review the ownership map in MIGRATION.md and choose the canonical ID before creating files. To work on an existing hero, skip creation and use the scanner.

## Start a champion

1. In idle Edit mode enter a new lowercase ID, starting with a letter and containing only letters and digits, up to 32 characters. The tool rejects reserved Windows names, existing output roots and IDs already quoted in the front door or visual checklist.
2. Read the path preview and click **Create scaffold**. This writes new files and triggers a Unity import and script reload. Do this between Play tests. Writes use create-new mode. If interrupted, inspect any partial folders before continuing.
3. Start with `Docs/Champions/<id>/MIGRATION.md`. It contains the integration checklist and evidence log. Place editable Blender projects in `Authoring/Source/<id>/`. Publish reviewed runtime assets under `Assets/ChudSelect/Champions/<id>/Resources/<id>/`.
4. Implement the simulation in the generated controller and consume its snapshots in the view. The starter tracks a simulation tick and guards repeated presentation ticks. It does not register a playable champion. Coordinate shared spawning, input, roster, host snapshots, guest playback, HUD and tests with the integration owner. Keep the original champion ID in every mode.
5. Add the hero ID, view component, review focus and required asset paths to the Heroes array in `Assets/ChudSelect/Editor/HeroVisualChecklist.cs`. Follow Docs/READ_FIRST_VISUALS.md and Docs/Champions/Development.md.

## Audit the roster

Run **Scan all heroes and save report** after import and again during Play with the hero active. **Reveal report** locates the text file under `Library/ChudTools/`. The existing checklist checks registered assets, rendering configuration and active instances. An appended section compares champion folders to checklist source entries and looks for missing migration logs. Registration detection is a source-text hint and may miss a computed entry.

Use **Open manual checklist** for motion, materials, readability and performance review. Record evidence in the champion migration log. Missing live instances need a separate Play test. A clean scan alone cannot establish visual quality.

## Editor automation

`ChudSelect.Editor.ChampionCreator.SmokeTest()` validates rejected IDs and a generated path plan without writing a champion. `Scan()` runs the roster audit and returns the saved report path. `CreateScaffold(id)` writes the same files as the button and triggers compilation. Only call it for an intended new champion.
