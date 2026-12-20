# Command centre

Open index.html in the chat's right-hand browser panel. It reads state.js locally every two seconds. No server runs and no conversation data is collected.

For a new request in this chat, write a short plan in Library/CurrentPlan.json. Use a title, subtitle and pairs of task names and evidence requirements.

```json
{"title":"Champion consistency","sub":"Health and aiming","tasks":[["Capture baseline","Review the original frame."],["Verify the fix","Compare identical inputs."]]}
```

Start a fresh checklist with the plan. Advance the count only after checking each item. Include any unresolved issue in the flag.

```powershell
./Docs/CommandCentre/Update.ps1 -Plan Library/CurrentPlan.json -Completed 0 -Detail 'Recording the original view.'
./Docs/CommandCentre/Update.ps1 -Completed 1 -Detail 'Comparing the updated view.' -Flag 'Guest testing pending.'
```

The progress count reflects milestones recorded by the integration owner. It is independent of the simulation and requires an explicit update for each milestone.
