# Abbey blessings

Run ./Authoring/AramAugments/Check.ps1 from the project root. The isolated Mono harness uses a BattlePlayer stub. It checks catalogue reachability, wire replication, three options on spawn and each third level, stale picks, champion restrictions, damage charges, timed healing, cooldowns and NPC exclusion. Editor integration and art reviews belong to the frontend run.

Choose one of three opening augments at spawn to unlock movement. Open G to choose another blessing or review owned cards. The draft queues at levels 3, 6, 9, 12, 15 and 18. Cards stay through death. All offers in a round share one rarity. Round odds are 30% Common, 25% Rare, 20% Epic, 13% Emerald, 8% Deluxe and 4% Perk Sipper. The opening, level 3 and level 12 rounds include a champion option. The remaining rounds have a one in four chance.

Each card combines a distinct condition with two different effects. The 25 general and 5 signature triggers each support 105 unordered pairs from 15 effects. That yields 2,625 shared cards and 105 exclusive to each champion. Names and strength differences do not count toward the 3,150 combinations. Daniel needs a heavy Q, Ben his sixth shot, Kacper his third page, Sloan Warden form and Crickykaiser his R buff. These are new rules inspired by the original conditional perks in mayhem.js. They do not implement all 39 legacy perks.

Only direct champion hits count. The internal cooldown is per card, including cleaves. Charges store one next-hit bonus per effect per card. A subsequent activation replaces a charge of the same card. Bonus shield gain stops at 25% of max health and shares the normal shield timer. The host runs the effects and resets counters, cooldowns and pending bonuses on respawn.

The snapshot carries a 32-bit seed plus seven unsigned 16-bit IDs. Clients reconstruct offers and request a slot with its expected card ID. Keep builds matched. Changing the trigger order, effect order or draft algorithm can change ID meanings or future offers.
