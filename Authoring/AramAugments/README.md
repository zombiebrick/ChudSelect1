# Abbey blessings (ARAM augments)

Run `./Authoring/AramAugments/Check.ps1` from the project root. The isolated Mono harness compiles `AramAugments.cs` and `AramAugmentCatalog.cs` against a `BattlePlayer`/`AramBuild` stub. It checks catalogue order and text, library size per rarity, draft odds, one rarity per round, distinct and unowned offers, champion restrictions, guest replication from the 18-byte snapshot, every card reachable, and the effect rules below. Editor integration and art reviews belong to the frontend run (`Authoring/Frontend/Check.ps1` adds two roster-wide coverage rules).

## Draft

Choose one of three opening augments at spawn to unlock movement. Open **G** to choose another or review owned cards. The draft queues at levels 3, 6, 9, 12, 15 and 18, seven picks in total. Cards stay through death. All three offers in a round share one rarity and never repeat an owned card.

| Round | Silver | Gold | Prismatic |
| --- | --- | --- | --- |
| Opening | 60% | 35% | 5% |
| Levels 3 and 6 | 45% | 40% | 15% |
| Level 9 | 35% | 45% | 20% |
| Level 12 | 30% | 45% | 25% |
| Level 15 | 25% | 45% | 30% |
| Level 18 | 10% | 45% | 45% |

## Library

52 hand-designed cards in `AramAugmentCatalog.cs`: 16 Silver, 21 Gold and 15 Prismatic. Two Kacper-only cards (Arcane Reserve, Arcane Battery) need mana, so every other champion sees 15 / 20 / 15. Each card has a rarity, a category (Offense, Arcane, Defense, Sustain, Mobility, Economy, Chaos), a description with its numbers, up to three stat highlights, flavour text and an emblem in `Resources/Aram/Augments/Icons.png`. Repaint the emblems with `python3 Authoring/AramAugments/Icons.py`.

## Runtime rules (host only)

`AramAugments` keeps per-slot cooldowns, stacks, timers and counters. `SharedBattle` calls five hooks and never names a specific card:

* `Hit` on every direct hit. Structures ignore augments. Minions take passive damage bonuses; procs, counters and on-hit effects need a champion target.
* `Take` on every hit against the owner, after item ward. Damage reduction multiplies and caps at 50%. Thorns reflect direct champion damage only.
* `Dealt` after shields resolve, for omnivamp (capped at 35%).
* `Takedown` for the killer and allies within 20 m of a champion kill, and for the killer of a minion.
* `Tick` each 60 Hz step for regeneration, shields, auras, tenacity and maximum health.

Explosions, arcs, auras and reflections go into a queue of at most eight blasts. `SharedBattle.AugmentBlasts` resolves them at the start of the next lane tick as **indirect** magic damage, which never calls `Hit` again, so no augment can trigger itself or another in a loop. Movement haste from augments caps at +35%, combined with boots at +50%, and reaches every champion's movement path (Sloan's kit receives it as negative slow). Maximum health changes are tracked as an applied delta, so level and item growth stay separate and Glass Cannon follows the base as it grows. Takedown and time stacks (Tank Engine, Soul Reaper, Divine Ascension) survive death; everything else resets on respawn.

## Wire

The snapshot carries a 32-bit seed plus seven unsigned 16-bit card IDs. A card ID is its one-based position in `AramAugmentCatalog.All`. Append new cards only and keep builds matched. The upper seven bits of each player's XP word carry the proc signal (four-bit serial, three-bit slot) for `AramAugmentFx`; XP itself never exceeds nine bits.
