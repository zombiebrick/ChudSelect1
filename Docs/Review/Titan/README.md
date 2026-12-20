# Titan Hunt review

Start a solo hunt or join a private party with matching builds. Stay in formation on the castle walk. The camera follows each player into the courtyard and looks up as the ridge turns. Move into masonry and jump to pull up onto a ledge. The gallery also has a ground route under its arches. You can strike the joints before the tower falls, change sides when a leg lifts, attack the other claw, catch an impact with F or interrupt the hatchlings. Killing Chuddle wins.

## Evidence

* The review worker uses Unity 2022.3.62f3, URP High Fidelity and a 60 Hz simulation. The film captures every second simulation tick. It uses an offline mix because the worker is muted. Still captures with the HUD use the same commands as their clean counterparts.
* Run `./Authoring/Frontend/Check.ps1` for combat contracts and local host and guest replication. `./Authoring/Frontend/HuntRoutes.ps1 -Climb` tests stairs, ledges, the undercroft and interrupted climbs. Omit the switch for the combat matrix. The test harness exercises all five kit IDs including roster locks. The route controllers use real movement and combat commands from spawn, with no teleport or ride. They start at the combat fixture. The castle has separate loopback checks.
* In the isolated worker, start a fresh paused Titan Hunt for each script. Use `./Authoring/ChudTools/TitanFilm.ps1 -Take FreshName` or `./Authoring/ChudTools/TitanRamparts.ps1 -Take OtherName`. Use new names for repeated runs. See the [tools guide](../../Tools/README.md).
* The walk takes six seconds and allows small movement adjustments. The camera turn and return take just under five seconds. Repeated attacks use host-side prediction and per-player memory. The first western bell tower strike remains staged.
* Manual review still matters for enjoyment, touch of the controls, real-party timing, GPU headroom and sound levels. The loopback checks do not render a guest camera. The artwork is a real-time interpretation of the supplied reference.
