# Broccosloan online combat

SharedBattle runs PickleCombat on the host at 60 Hz. Online Sloan retains 2160 max HP. Stillgrove applies HealTick continuously for 389 HP over 180 ticks at that cap, with 50% damage reduction while channeling. Warden uses the kit's burst targeting, protected transitions, 28% giant damage reduction, claw slow, Stonecast root and leap launch. The guest sends input only. Airborne Q preserves takeoff velocity while steering toward the reticle. The midair catch reports its age separately from the arrival slam.

Use matching builds. Each snapshot has an 11-byte header and 80 bytes per actor, including two bytes for root stacks and remaining root ticks. Five players and the boss fit in 491 bytes or 656 Base64 characters. The nine existing ability bytes hold C/R cooldowns, Grove, catch age, one packed form timer and one action byte (1–52 maul, 53–128 Earthfall, 129–173 C Bough Leap, 174–253 E Stonecast). BattleActor replays the accepted phases for presentation. Only the local Sloan gets HeartwoodSolo.

## Verification

Authoring/Frontend/Check.ps1 passed loopback, online combat and full-party checks. Coverage includes continuous healing, mitigation and interruption, giant transitions, all four Warden attacks, R cooldown, airborne Q after turning, midair catch height and one E hit plus one slam on arrival. Standalone Roslyn compilation using Unity's editor assembly references and the new champion scripts passed.

Local Unity Play mode covered the Warden chain. Live Relay remains unverified. Check local camera framing, remote animations and phase transitions under packet delay in integration. Visual replay may differ by a few ticks from host simulation.
