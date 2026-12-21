# ARAM shop

Run `./Authoring/AramItems/Check.ps1` from the project root to compile the item rules and fixtures under Unity's bundled Mono. This standalone test does not launch Unity.

Six pockets can each hold a different item. The shop is a parody: it uses well-known League of Legends item names with slimmed-down stats on this game's channels. Items 1–16 are basic components, 17–26 attack damage, 27–36 ability power, 37–46 tank, 47–56 support (ten finished items per class) and 57–62 boots. `AramItems.Class(id)` returns that class and drives the shop filters. Every finished item is built from exactly two basic components. Buy any entry outright or work up its recipe. The price includes a 100% credit for each owned part consumed. The merchant pays back 70% on sale.

Ability power items raise magic and essence by the same amount, so every champion's ability mix scales the same way. Ward is shown as armor in descriptions.

The host checks shopping access before applying transactions. After a successful trade, apply the change in bonus health to both current and maximum HP. The build handles mana capacity changes. Snapshot slots hold item IDs with 0 for empty. Both sides of a party must run the same table. Recipe parts must precede their upgrades and the table must stay at 64 entries or fewer (purchase plans use a 64-bit mask).

## Icons

The icons are modelled and rendered in Blender, then composited:

```
blender -b -P Authoring/AramItems/IconsBlender.py -- Library/AramIcons
python3 Authoring/AramItems/Icons.py Library/AramIcons
```

IconsBlender.py builds each item from simple modelled parts (extruded outlines with bevels, cylinders, spheres, low-poly gems, tori), lights it with a warm key and two class-coloured rim lights and renders 320 px Cycles images on a transparent film. Icons.py puts each render on a dark class-coloured tile with bloom, glow, outline, vignette and frame and writes `Assets/ChudSelect/Frontend/Resources/Aram/ItemIcons.png` (8 x 8 cells of 128 px, item 1 top left). All models are original. No Riot artwork is used or traced.

## Boots

Items 57–62 are boots. Boots (300) give 8% movement speed and upgrade with one component into Berserker's Greaves, Plated Steelcaps, Mercury's Treads, Sorcerer's Shoes or Ionian Boots of Lucidity, each 12% movement speed. Only one pair fits in the inventory: the quote refuses any boots while another pair is held outside the recipe. Equipment haste multiplies with augment haste and the total stays below +50%. `Stubs.cs` supplies `DamageKind` for the standalone harness.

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

Prices loosely follow League. Stats are simplified to this game's channels and are a first balance pass.
