# Pickle Tab simulation review

The current rules supersede the free scratch and empty Recall described in the original [combat notes](Combat.md). Only Zombie Brick changes. The same host simulation runs in training, ARAM and Titan.

* Autos spend one brick every 0.48 s at base speed. Nya reaches 11 m and leaves its three bricks 10 m forward. All other costs remain unchanged.
* A successful cast takes armour without subtracting health. If it removes the last brick, its hit still commits before collapse. Even the last Recall is lethal. Its return path can hit, but the latch cannot restore a dead player. Recall with at least two bricks available still rebuilds the shell.
* Incoming lethal damage drops the remaining bricks. Either lethal route checks E readiness and the active eight-second buff. A save consumes the buff, starts an 18 s cooldown, and holds the hero at zero HP for 48 simulation ticks. The hero returns in place with 20 bricks, 40% HP rounded up, 60 protected ticks and 240 total dream ticks. No kill, death, ARAM shop access or Titan wipe for a pending save.
* An unavailable save gives the usual respawn or rescue, including a solo Titan defeat. Self-exhaustion counts one death and awards no kill. Unsaved enemy damage still passes through standard rewards.
* The host packs echo, collapse and dream into separate bytes plus one reserved byte in the old 32-bit echo slot. The hero payload remains 17 bytes. All peers need this build. Loose coordinates still use the ordered companion stream.

## Checks

GameCoverage exercises armour and HP thresholds, cooldown, collapse duration, blocked inputs, grace, full dream expiry, unsaved last Recall, ordinary respawn or wipe, final ult, normal latch and an extended training dummy shove. GuestCoverage drives actual loopback input and checks replicated last-shot collapse, a forced lethal burn through the shared damage path, revival and ordinary death on cooldown. The forced burn isolates lethal handling from aiming and enemy AI.

The integration owner controls AramReview. This simulation pass did not run a Unity editor, live Relay, an external build, mixed-version peers or a sustained performance test. The bridge and presentation evidence belong in the champion migration log.
