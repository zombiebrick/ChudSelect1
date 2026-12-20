# Chud Select

Co-op and solo combat in Unity 2022.3.62f3 URP. Start in `Assets/ChudSelect/Scenes/RatTraining.unity`. Use the in-game mode picker to launch Titan Hunt.

## Set up

Install Git LFS before cloning. In a working copy run `git lfs pull` to retrieve the Blender and exported model assets. Keep the local QoS package under Packages. Open this directory in Unity Hub. The first import builds a fresh Library.

Read [the tools guide](Docs/Tools/README.md) and [project instructions](AGENTS.md) before starting development. [Frontend](Docs/Frontend.md) covers matches and private parties. Editable sources live under [Authoring](Authoring/README.md). Treat PortReference as immutable.

## Verify

From PowerShell on Windows with the Unity version above installed via Hub, run

```powershell
./Authoring/Frontend/Check.ps1
./Authoring/Frontend/Duels.ps1
./Authoring/Frontend/HuntRoutes.ps1
```

The route test compares deterministic solo controllers. Review gameplay separately in the isolated worker. Do not start a second editor against the main project. Machine-generated builds, caches and previews remain local. Historical migration links to local captures may be unavailable on a clean clone.

Private development repository. Third-party content remains subject to its original licences.
