# ARAM shop

Run `./Authoring/AramItems/Check.ps1` from the project root to compile the item rules and fixtures under Unity's bundled Mono. This standalone test does not launch Unity.

Six pockets can each hold a different item. The first eight entries are ingredients, 9–20 are intermediate goods and 21–36 are relics and 37–41 are boots. Buy any entry outright or work up its recipe. The price includes a 100% credit for each owned part consumed, even if the intermediate is missing. For example, the Mace of the Eighth Son costs 2450. A Brine Blade, Sesame Plate and Onion Cloak bring it down to 800. An extra Greasy Cleaver stays in the inventory because the owned Brine Blade already covers it. The merchant pays back 70% on sale.

The host checks shopping access before applying transactions. After a successful trade, apply the change in bonus health to both current and maximum HP. The build handles mana capacity changes. Snapshot slots hold item IDs with 0 for empty. Append new IDs and use matching builds. Recipe parents must precede their upgrades. Keep branches disjoint so all ingredients can coexist in unique slots.

## Boots

Items 37–41 are boots. Pilgrim's Sandals (300) give 8% movement speed and upgrade with one component into Warden's Greaves (ward), Bloodrunner Boots (leech), Spellstride Slippers (mana and magic) or Berserker's Treads (basic attacks), each 12% movement speed. Only one pair fits in the inventory: the quote refuses any boots while another pair is held outside the recipe. Equipment haste multiplies with augment haste and the total stays below +50%. Icons come from `python3 Authoring/AramItems/Boots.py`. `Stubs.cs` supplies `DamageKind` for the standalone harness.

## Damage and sustain

The three power percentages scale shares of base damage. Add situational bonuses to the weighted total before mitigation. Ward multiplies incoming damage by 100 / (100 + ward). Leech restores up to 25% of actual non-structure damage. Healing and shielding power includes half the essence bonus. Leech is separate.

| Champion | Item scaling |
| --- | --- |
| Daniel | Physical except R at 75% essence and 25% physical |
| Ben | Physical basics and E. Q and R split equally between magic and physical |
| Sloan | Physical basics. Q uses 25% essence, other ability hits use 60% essence, with physical for the remainder |
| Kacper | Basics use 65% magic and 35% physical. C uses 60% essence and 40% magic. Other abilities use magic |
| Crickykaiser | Physical basics and Q. C and R deal essence damage |

Burn uses magic regardless of source. Magic damage from gear, ammunition or a burning target costs no additional mana. Kacper starts at 350 mana and spends 35 / 40 / 65 / 90 on Q / E / C / R. Crickykaiser starts at 260 and spends 0 / 45 / 50 / 85. Both regenerate 2 plus 0.8% of maximum mana per second and refill on spawn. Other champions stay manaless. No basic attack costs mana.

The component recipes, hybrid channels, costs and balance are new for this prototype. Some names come from the original Mayhem shop. Effects and prices have changed.
