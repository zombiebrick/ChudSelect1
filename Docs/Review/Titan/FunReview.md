# Is Chuddle fun to fight?

## Pass 1 • Maple

**Hold.** The study shows a satisfying consequence for a single swing. The regular fight needs more decisions that change the next exchange. This is a code and capture review, with no human playtest or live party session. The comparison samples published criticism and developer picks. No universal list or consensus ranking exists.

| Comparison | What earns a replay here | Implication for Chuddle |
| --- | --- | --- |
| [Elden Ring, PC Gamer ranking](https://www.pcgamer.com/107-elden-ring-bosses-ranked/) | The reviewers singled out circling Radahn on horseback as a cinematic experience. They ranked Astel ninth for its striking design. | Keep the skyline and let the player choose the spectacular angle. Reward taking a high path with earlier access to a reachable joint or a safe line past a low sweep. |
| [Dark Souls, PlayStation developer picks](https://blog.playstation.com/2022/02/04/the-best-fromsoftware-bosses-as-picked-by-playstation-studio-devs/) and [Ornstein and Smough mechanics](https://darksouls.wikidot.com/dragon-slayer-ornstein-executioner-smough) | Two simultaneous threats test earlier skills. Choosing the first kill changes the opponent in the second half. | The limb a hunter removes first should change what the team reads next. Let the missing limb and shifted weight tell the story. |
| [Monster Hunter World, RPGFan review](https://www.rpgfan.com/review/monster-hunter-world/) | Players can divide jobs among breaking fangs, cutting tails and attacking at range. | Give each role an outcome teammates can exploit. Let any champion switch roles without a weapon gate. |
| [Destiny 2, Destructoid](https://www.destructoid.com/all-destiny-2-raid-bosses-ranked-by-difficulty/) and [DualShockers on Rhulk](https://www.dualshockers.com/destiny-2-hardest-raid-bosses/) | Rhulk keeps pursuing the team during its opportunity to deal damage. | Keep pressure during a punish window, with enough separation between tells that a committed attack still has a fair exit. |

## Priorities and acceptance checks

1. **Read the counterattack.** The Maple 588 reveal works. At 1134 the crest is clear but Sloan almost vanishes below the rim. At 1176 the green splash confirms damage while obscuring his pose. Capture the same sequence in the regular hunt. Keep both shoulders, the weapon and the near wave edge identifiable. Preserve manual aim, guard timing and the permanent crater.
2. **Bring the pack decision into normal play.** MapleB 384 and 393 show a satisfying cleave and scattered pieces. At review time, LocalArena.TickBrood and SharedBattle.Hurt gate the frequent swarm, instant pack cleave and charge mechanic to study 3. Normal hatches come at tick 400 and two later thresholds. Try an early pack and bounded reinforcements. Let players kite it into a group for one same-floor cleave, peel for a partner, or ignore it to reach a joint. Verify that an unrelated pack on a different level survives. Compare a clear-first route against a boss-first route with each champion.
3. **Make an early target choice change the next attack.** JointDamage already gives a three-contact sever, a short delay, a loaded opposite leg and a post-stomp punish. Test removing an inner versus outer limb first and changing the next uncommitted attack or recovery accordingly. Compare identical movement after the cut. Look for visibly different responses and a viable counter to each. Avoid a compulsory sequence.
4. **Test co-op independence.** Simulate one hunter baiting the hook and another clearing brood or striking a flank. Swap roles. Check both views for helpful cues and synchronized rewards. Study 3's WalkTine and contact logic use the local player to move the attack target. A shared climb needs per-hunter contact before it can be safe for the whole party.
5. **Ask about the next run.** In Library/OctTests.txt the study 3 agents won in 8.4–19.5 seconds and each cleared up to six brood in a tick. Those timings describe automation. They cannot establish replay value. Ask solo players and a pair what they would deliberately do differently next time and why they took their last hit. Repeat after a route change. Record disagreements and failures alongside wins.

Evidence inspected from the integration owner's isolated runs includes Library/Maple-588.png, Maple-1134.png, Maple-1176.png, MapleB-384.png, MapleB-393.png and OctTests.txt. The owner controls the worker and the durable capture archive.

## Pass 2 • Regular hunt

**The new decisions pass. Climb visibility still needs work.** I reviewed the integration owner's FunRun captures against Maple, read the changed simulation and checked the rerun logs.

* Fun 588 retains the distant silhouette. At 1134 the rim and crest are distinct and the outline reveals Sloan's stance and sword. At 1176 the pack breaks up beside the claw and the hunt offers three venom charges. Two damage numbers overlap. Separate the boss loss from other hit labels.
* The normal hunt now has grouped hatches, a local same-floor cleave and personal venom. A missing inner leg converts a planned sweep on that side into an overhead. A missing outer brace extends the matching opening by 42 ticks. This gives target selection a concrete consequence. Identical-input left/right runs should still check whether players notice it.
* Fun 1367 to 1402 records a 4.42 m gain with left sprint, zero yaw and no jump. The toppled lamp crosses the entrance at 1367 and the upper shell masks the path at 1402. Retain the outline and open a local sightline through obstructing scenery and the near jaw so the player can choose footing.
* Library/Recheck.txt supersedes an earlier failure at rename. It passes the roster walk-on, shared target and retry checks and the five-hunter replication test. OnlineChecks.HunterState injects separate riding and venom values and verifies snapshots. That validates transport. A moving guest and a host attacking opposite flanks in a live session still need testing.
* Replay appeal remains a player question. A recorded route demonstrates opportunities, while voluntary retries and deliberate route changes would demonstrate that players enjoy taking them.

## Pass 3 • The claw is a route

[Game Informer’s colossus ranking](https://gameinformer.com/b/features/archive/2018/02/06/ranking-all-of-the-colossi-in-shadow-of-the-colossus.aspx) highlights Avion and Phalanx. The useful comparison is the moment an enemy commits to an attack or drops into reach and the player chooses to board. Here a vertical plant offers a path, a grounded attack or time to clear the brood. The player can walk off immediately.

* [The pack](October/956.jpg) enters the regular arena. [The cleave](October/1176.jpg) shows the boss losing 222 HP on the left and Sloan taking 52 on the right. The next joint or blade attack can spend the three earned charges.
* [Entry](October/1367.jpg), [step](October/1381.jpg), [climb](October/1402.jpg) and [upper blade](October/1415.jpg) show a continuous climb through 5.36 m of elevation. The first cutaway removed the walkable surface too. Its renderer now has an explicit exemption. The [climb trace](October/Climb.txt) shows zero yaw throughout the climb. A contour shows parts of the body hidden by another limb.
* [Primary route checks](October/Routes.txt) produced duel and roof wins for the full roster. In [50 paired runs](October/Paired.txt), changing the targeted leg when it lifted affected results for Sloan and Kaiser. The other three champions had identical results across the tested pairs. Treat switching as an option with uneven value. A deliberately different test for those three would compare a brood clear followed by a charged climb with an immediate joint attack.
* The [visual comparison](October/588.jpg) keeps the head above the autumn crowns. [Painted leaves](October/330.jpg) lift from the approach. [Hatchlings](October/B-339.jpg) use an opening mouth and the shared ichor effect during [breakup](October/B-393.jpg).
* The selected reviews are a sample. Neither automated wins nor reviewer agreement establish long-term human replay value.
