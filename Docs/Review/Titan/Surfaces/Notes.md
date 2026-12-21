# Titan Hunt material review

[Interactive comparison](index.html) · [Approach](entry.jpg) · [Footing](close.jpg) · [Flank](side.jpg) · [Slam warning](danger.jpg) · [Overhead](high.jpg) · [Impact](impact.jpg) · [Crossroads](plaza.jpg) · [Aisle](aisle.jpg) · [Stairs](gate.jpg)

## What to read first

A player should be able to spot the next hit, locate their own feet and choose an exit before noticing paving detail. [Riot's clarity article](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) ties recognition to the time available to respond. [Riot Aeon's Rift update, archived on MOBAFire](https://www.mobafire.com/league-of-legends/forum/news/dev-blog-updating-summoners-rift-28680) places the map behind abilities and units in the visual hierarchy. [Valve's illustrative rendering paper](https://cdn.akamai.steamstatic.com/apps/valve/2007/NPAR07_IllustrativeRenderingInTeamFortress2.pdf) describes checking whether a character reads from its silhouette. In our third-person view, the nearest few metres of stone can fill half the image. Their fine contrast matters more than it does in a fixed overhead view.

## Decision

- Use C across dodge lanes. In the strike view the danger line and minion feet separate from the ground. The large seams still give a sense of travel.
- Keep E for broken borders and alcoves. Inspect the stairs to see how a green joint crosses an enemy silhouette. A mixed C/E layout is a proposal. The frames show each material on its own.
- Use D as a test for excessive detail. It is the quietest by the measured pixel step, but reads as a continuous wash with fewer distance cues.
- F improves the dark character silhouette at the cost of a paler warning edge. G does the opposite in deep shade. H competes with the warm damage colour and I introduces false target circles.
- Move the bright angular leaf cards away from the centre line. Preserve the larger leaf masses framing the route. The bank still bends the warning ring and impact dust still hides the contact point. These need terrain and effects work separately.

## Evidence

Nine matched rows in the Unity 2022.3.62f3 Play worker, 1280 × 720, Daybreak, no HUD. [Capture ticks](trace.txt) list frame, hunt tick and any orbit yaw, pitch and distance. Daniel is stationary through the first strike. Sloan advances from the gate approach. Four views use the gameplay camera and five use the inspection orbit. No online players. Each comparison freezes game input and simulation. Minor shader animation can still vary across captures.

A retains live materials. B applies the broad slate texture over the paved region, including the old inlay, preserving relief, wet highlights, banks and foliage. C to I share a low-contrast verge, stone wall texture, reduced wear, ground relief and glints, brass route trim and muted foliage. This tests the combined treatment. Individual wall, relief and leaf effects cannot be isolated from C alone.

[Detail.csv](Detail.csv) uses indices 0–8 for A–I. In each 1280 × 720 frame, the two samples cover x 395–550 and 730–884 at y 540–674. FFmpeg decodes 8-bit grayscale. Each pixel contributes the mean of its absolute difference from the pixel above and to the left. Shadows, combat effects, debris and any other content in those patches count too. At the strike warning the average step fell about 60% from A to C at similar mean brightness (110.2 and 108.7). This is a measure of local image variation. It does not establish better player performance or visibility in motion.
