# Chud Select development

**Read [Docs/Tools/README.md](Docs/Tools/README.md) before game work.** Every agent should select the relevant Chud Select tools, run the applicable checks and record results, captures and unresolved flags in the appropriate migration log. Include the guide path and current worker owner in delegated tasks. One integration owner controls the isolated Unity worker at a time. Use the bridge for repeatable offline Play evidence, compare the same inputs before and after, inspect the images and report anything untested. Never take over the user's live Play session or run a second editor on the same project.

Read MIGRATION.md and Docs/SourceMap.md before extending the port. Keep MIGRATION.md current at each milestone. Work in the existing Unity 2022.3.62f3 URP project. Preserve user scenes, settings and edits. The gameplay target is native C# with no embedded browser. PortReference is immutable source evidence. Never run generators against that directory.

Use Blender automatically for appropriate character and environment modelling, rigging and animation. Read Authoring/README.md. Save editable assets under Authoring/Source outside Assets. Work on the copy of Daniel21.blend. The Blender 5.3.1 executable is detected automatically. From the project root run:

```powershell
./Authoring/Export.ps1 -Preview
# Inspect Authoring/Build/audit.json and Daniel.png before publishing edits
./Authoring/Export.ps1 -Publish
```

The current exporter is Daniel-specific. Extend the authoring tools for new assets with their own checks, Blender source and publish destination. Keep file units, hierarchy and named materials consistent. Preserve .meta GUIDs. Do not put .blend or game reference folders into Assets.

Refresh the open Unity editor after changes. Never run two editors against this project. RatImport.cs handles Daniel FBX import. Scene overrides bind the coat materials by slot and animation references by sub-asset. Revalidate those on re-export. With the saved RatTraining scene active use Chud Select > Test open training scene. It briefly enters Play mode, substitutes test input and exits. Inspect Library/ChudSelect.result, Library/RatFront.png, Library/RatRear.png and the Unity console. The test also runs on script reload if Library/ChudSelect.test exists and the training scene is active and clean. Normal Play uses player input. Do not overwrite the saved scene to update content.

Keep core gameplay rules independent of presentation as the training prototype grows. Compare against the source tests in Docs/SourceMap.md. Preserve host authority, timings and original champion IDs. Record actual Unity verification separately from Blender or Node tests.

For Daniel, keep nonrepeating slash autos, a physics-only tail and Q Chomp at zero to three cheese stacks with a 150 ms dodge window unless the user revises it. See the latest sections of MIGRATION.md. Prefer supplied photographic textures for real props. Keep the HUD pack on layer 29 and the isolated portrait on layer 30. End the training Play session before replacing the character FBX to avoid invalidating live Playables. Verify the tail relative to its root during sprint, check idle drift and inspect the inventory handoff in motion.
During concurrent champion work use the ownership map at the end of MIGRATION.md. Champion chats record results in their own Docs/Champions/<id>/MIGRATION.md. Coordinate editor runs through the integration chat.

For frontend work read Docs/Frontend.md. Preserve the modelled Blender cathedral and use authored 3D assets for environments and backdrops. Keep the verified QoS dependency. Offer only private Unity Relay codes for friends and offline solo. Keep LAN out of the player flow. Use Authoring/SkyIsles for the island lobby. Chud Select > Test front door uses loopback. The separate private Relay test makes live service calls. Do not log invites or credentials. Chud Select > Build Windows frontend builds RatTraining directly without changing existing user build scene order.

For all character, shader, scene art and effects work, read Docs/READ_FIRST_VISUALS.md before editing. Use Chud Select > Hero visual checklist in Unity, register each new hero there, and record visual review evidence and open issues in the relevant migration log.

For every game change follow Docs/Tools/ChangeReview.md. Treat general player requests as roster-wide across every mode even in a champion chat. Use explicit user scope for exceptions. Add or update the relevant behavioural rule in GameCoverage.cs and run Chud Select > Tools > Change Review or the bridge coverage command. Run Authoring/Frontend/Check.ps1 and applicable presentation checks. Record coverage by layer and exceptions with evidence. Never infer full coverage from a standalone champion pass.
