# Chud Select pre-match flow

Open Assets/ChudSelect/Scenes/RatTraining.unity and enter Play. The frontend takes control on scene load. The existing Chud Select training test bypasses the menu. The custom Chud Select > Build Windows frontend command builds this scene directly into Builds/ChudSelect without changing the user's saved build scene list. Keep the executable, ChudSelect_Data, MonoBleedingEdge, UnityPlayer.dll and crash handler together.

## Start a party

1. Choose a display name on first launch. Saved names are reused locally. Rename in Settings, including during a match.
2. Play with friends uses private Unity Relay. Host lobby, then Copy join code. Friends use the same build, paste the code and select Join. Keep the host running. Solo and Training ground work offline.
3. Choose a portrait once. Drag the hero to rotate. Click the four icons for ability poses. The host chooses a mode in the lower right. Ready up to lock your pick. A full party has five players.
4. Ready players enter the loading screen together for 2.5 seconds. Press Esc in the arena for Resume, Settings, Controls or Return to lobby. The last option asks for confirmation and returns everyone together. Online combat continues while menus are open.
5. Training starts immediately with base equipment slots empty. Items, gold and augments are disabled in both solo and party training. XP and champion abilities work normally. ARAM and Cove start with three augment choices and 1,400 gold. Choose one to unlock movement. Use **B** at spawn or while dead to buy equipment. Training keeps a respawning target in solo and opponents in parties. Cove adds a cooperative boss. ARAM adds towers, waves and a Nexus. Odd ARAM teams get a Crickykaiser bot.
6. **MatchEntry** creates **OnlineArena** even offline. A solo PartySession is its own host and needs no network connection. **SharedBattle** owns the 60 Hz combat simulation. **BattleActor** presents the same champion rig and effects to everyone. Network guests submit inputs and receive snapshots at up to 30 Hz. **LocalArena** contains the training drill and Titan Hunt rules.

### Titan Hunt · The Holy Crick

Choose **Solo play** or form a private party, then open the mode picker in the lower right and choose **Titan Hunt**. All one to five hunters start on the same team with their base kits. Normal roster locks still apply. Slay Chuddle before the whole party falls. There is no extraction or time limit.

* The west tower falls first. Sweeps run across the court and slams strike a circle. Chuddle tracks the target until 32 ticks before impact, just over half a second. Get clear, or begin holding **F** on the ground at the incoming tip during the final 20 ticks (one third of a second). A long-held guard reduces damage but cannot catch the claw. The nearest eligible guard within six metres catches the claw for the party. Guarding farther down the sweep reduces damage to that player.
* The host remembers recent damage, movement, previous dodge direction and catches. Chuddle can lead a sprint, delay his windup after a catch, reverse the sweep or dive towards a fort intercept. The west and east keeps and the high church platform each collapse when an uncaught strike lands within six metres of the centre.
* Climb the stairs from the centre of the arena or keep moving against a platform edge to pull yourself up. A low sweep passes under a hunter on a raised platform. Look for the claw tip and the warning outline to flash gold together for the catch window.
* Catching the claw itself deals 70 base damage. Guarding a hatchling bite kills it and deals another 35 base damage to Chuddle. Either counter can land the killing blow.
* The cinematic uses the standard guard commitment, stamina, cooldown and 75-tick clash clock. Only the defender's camera follows the weapon. The whole party can attack the exposed claw for two seconds. That opening shortens as the fight progresses.
* To ride the claw, stand within four metres of its exposed tip and press **Space** on the ground. The host accepts one rider per strike. Keep the hatchlings away from the rest of the party while the rider ascends.
* As the rider, use **left mouse** when Chuddle opens his eye. You have just over a second to land a single strike worth 440 base damage. Chuddle tips you off even if you miss. The four-second ride returns you to your boarding spot.
* Below 60% the second tower falls. One hunter can touch the amulet at the rose window to heal living allies by 40% of maximum HP and empower party damage by 35% for the rest of the hunt. At 25% the church falls and Chuddle attacks faster. Only lethal damage wins.
* Catch a strike to protect the party from the aftershock. After a missed catch, board before the pulse lands to lift the claw, get inside the inner ring, move beyond the outer ring, jump or guard before the gold wave reaches the inner edge.
* Clawless hatchlings emerge from the ruins. Their jaws open and flash before they bite. Sidestep, leap, interrupt them or guard the bite to kill them.
* Titan Hunt replicates encounter timing, target, approach angle, sweep width, slam radius, fort collapse times, hunter elevations, rider input state, eye strike and six hatchlings. Use matching builds. Other modes retain their snapshot layout.

[Unity capture with preview sound mix](Previews/Titan/Ascent.mp4) · [Rampart collapse](Previews/Titan/Collapse.png) · [Blender sources](../Authoring/Source/Titan)

### Where to change a champion

- Edit shared hit areas, ability timing, damage and status rules in [SharedBattle](../Assets/ChudSelect/Frontend/Match/SharedBattle.cs) and the corresponding champion motor. Every player has a build and augment state. Training keeps both empty and uses the build for mana. NPCs have neither. Keep map bounds and objective logic separate.
- Edit model animation under [Champions](../Assets/ChudSelect/Champions) and its replica in [BattleActor](../Assets/ChudSelect/Frontend/Match/BattleActor.cs). Update gallery previews, HUD text and tests when inputs change.
- All playable cameras use ArenaGrade over the Quay lighting. LaneInterface, AramInventory, AramScoreboard, AramMarket, CombatFoley and the damage indicators apply to all maps despite historical names. The podium and portrait use isolated preview cameras. The editor-only Daniel diagnostic bypasses the frontend.
- Run Authoring/Frontend/Check.ps1 for practice, boss and lane transport and Authoring/Frontend/Duels.ps1 for combat timing. The Unity ARAM review also opens training for each hero and Cove for Sloan.

See [in-game settings](Previews/Front/GameSettings.png), [shared combat](Previews/Front/Training.png) and [ability preview](Previews/Front/Pose.png). The lobby geometry is authored in [Blender](../Authoring/SkyIsles/README.md). Authoring/Frontend/Skills.cjs renders the original game skill art for the other four champions. ChapelAudio synthesizes quiet harp, leather and cloth sounds.

## Visual comparison

| Original HTML | Unity |
| --- | --- |
| [Title](Previews/Front/Original-title.png) | [Title](Previews/Front/Title.png) |
| [Play with friends](Previews/Front/Original-multi.png) | [Host and join](Previews/Front/Friends.png) and [party](Previews/Front/Party.png) |
| [Selection](Previews/Front/Original-solo.png) | [Modes](Previews/Front/Modes.png), [solo](Previews/Front/Lobby.png), [full party](Previews/Front/Five.png) and [loading](Previews/Front/Loading.png) |
| [Settings](Previews/Front/Original-options.png) | [Settings](Previews/Front/Settings.png) |

The original game was opened from the local 2.3 browser bundle in headless Chromium. Automated input supplied the sample name and activated the original menu buttons. The reference directory was read only. The Unity cathedral and podium are live 3D renders. See [cathedral authoring](../Authoring/Cathedral/README.md). The five portrait thumbnails are captured from the models during startup.

## Verification

Run ./Authoring/Frontend/Check.ps1 for isolated session and combat checks. Chud Select > Test front door runs the connected Play mode review with four loopback guests. It writes Library/Front.result and updates Docs/Previews/Front. The check includes all five local champion handoffs. Chud Select > Test private Relay online explicitly creates an online test allocation and uses dedicated anonymous profiles. It checks a guest moving into melee, attacking, casting Q, observing replicated damage and returning together. It writes Library/Front.online.result. No credentials or invitations belong in the log.


## ARAM Mayhem · The Last Parish

Choose Solo play or host a private party, select ARAM Mayhem and ready up. Start with 1,400 gold. Choose one of the three opening augments to leave base. The host enforces that choice separately for each player. Your selection survives death. Press **B** to browse the abbey. Buy and sell on your own end behind the 79 m line or while dead. Pick a recommendation, browse All items or use Item sets. Click a final item to pin it. Right-click or left-click an available part in the recipe to buy it instantly without losing the pinned item. Select an inventory item to inspect a sale. Undo last trade reverses one purchase or sale while still eligible at the shop. Leaving base alive or entering combat clears the option. Parts automatically count toward upgrades. Retreat behind your nexus for health and mana. **G** opens augments. Take an additional choice every third level through 18, for seven picks total. Press the same key again or Esc to close. The battle continues while browsing.

Take the wave with you. Towers prefer minions within their 19 m range. Every third wave includes a heavy unit. The two kill counts track progress and catch-up income. Only a destroyed nexus ends the match. See [shop rules](../Authoring/AramItems/README.md) and [draft rules](../Authoring/AramAugments/README.md).

Use matching builds. The ordered party channel carries the usual actor frame followed by a shared progress frame with up to six 44-byte player records plus thirty 15-byte unit records when the lane is present. Purchases, sales, undo and drafts are requests to the host. The level byte includes the level in bits 0–4, the purchase sound sequence in bits 5–6 and undo availability in bit 7. Chud Select > Test ARAM lane runs an offline Play mode review in a clean RatTraining scene, writes Library/Aram.result and captures Library/Aram*.png. This review advances the hero between viewpoints and grants a draft for inspection.

### Champion inventory

The portrait on the left is a separate animated HeroStage actor on layer 30, framed by AramInventory. HeroStage face mode skips the lobby pedestal. The stat panel shows equipment bonuses, ward and K/D. The diamond skills reuse Sloan’s training art and use original transparent glyphs drawn with Authoring/AramHud/Glyphs.py for the remaining four kits. The bar above shows health and either MP or a kit cue. The right side mirrors the six host inventory slots. Generate the five illustrated borders with Authoring/AramHud/Paint.ps1. Generate the transparent item sheet from [the photo workflow](../Authoring/AramItems/Photos/README.md). Original subjects and CC0 records are in Sources.json.

The trial scene owns the Cold salt / firelight camera profile, sun, sky and atmosphere. Every playable mode starts with Moonstone applied over this base. F7 cycles through Wildwood, Silver print, Ashfall, Trial, Hearth, Sunbreak and back to Moonstone. ArenaGrade only overrides the local camera while one of the six alternative looks is selected. This shortcut never selects or spends an augment. Use the AramReview menu command to check all five portraits, item views, wave skins, two road directions, cottage approaches and lobby cleanup. The additional closeups move the review camera for inspection.


### Lane warnings and merchants

Towers defend a 19 m radius even while sealed. Destroy the outer tower, then the inhibitor turret. This silences the Nexus and opens it to damage. A red line and two bell notes warn the targeted player. There is at least 0.56 s to leave range after a new lock. A wave in range takes priority over champions. Each discharge has its own spatial sound.

The mushroom seller at the river end and plague doctor at the parish end are in Parish.blend. Their Offer, Inhale and Nod keys animate in AramDistrict. AramWildlife animates the Marshwing mesh and lantern flies locally. The player’s position scatters them without adding network traffic.


### Combat feedback and review

A root limits travel while allowing stationary attacks and casts. A stun prevents new actions. ARAM keeps the latest skill tap briefly during stun, respecting cooldown, targeting and resource checks at recovery. A committed Daniel Chomp still resolves after a 400 ms windup. Crickykaiser launches on Fault Line. His R slot is disabled. The overhead timer distinguishes a launch, a stun and a root. The high bit of the root stacks byte carries airborne status.

Use Chud Select > Test ARAM lane with clean RatTraining. Then run `./Authoring/Aram/Scan.ps1 -Project .` from the project root. The scanner defaults to Library/AramReview for an isolated copy. Inspect the visual sheet and play Library/AramAudio.wav to review the audition mix. Test captures include staged positions and the walk cameras. They are not GPU benchmarks.

## Held guard and solo defence practice

In a frontend match, **hold F** to guard. Release to recharge. A full bar lasts four seconds and refills in two. A successful block protects both fighters for 1.25 seconds while their cameras pan toward the clash in the arena. The defender then has two seconds of recovery. Exhaustion also forces two seconds of recovery. Keeping F held raises guard again when ready. All five champions face the shared crosshair while guarding, even when strafing or walking backwards. Release F to jump, attack or cast. F can interrupt an early windup, including a held charge. Cooldowns stay spent and queued attacks are cleared. Committed attacks, stuns and jumps still prevent guard. Crick and Sloan use steel catches, with different sounds for teeth, a sweep and a heavy slam.

Daniel’s Chomp and Crickykaiser’s basic and Q are blockable. The rest of the moves, including Sloan’s giant attacks, bypass guard. A gold ring indicates an active guard. Only opponents see the orange glint and hear its short steel ping. Chomp gives defenders 24 simulation ticks (400 ms) to react. The jaws open through anticipation and snap shut on contact. Chomp, mace autos and chained Q signal at cast. A full Q signals as it passes the hold point. Crick alternates left and right swings. Move through either swing, including contact. They hit 32 ticks after starting and chain every 72 ticks. Each confirmed swing builds 22 Mog and briefly checks the mace on contact. The next left and right swings use a second pair of low diagonal cuts. Tap Q for Fault Line or hold Q to walk slowly and aim. The lift waits at tick 39. Release to complete the same 66-tick attack, with a 3.6 by 8 m footprint starting at the caster. Holding does not change damage or range. Stay still for a one-second mace pin or move to lift it early. Press Q during either auto or its recovery to chain directly into a shorter backswing. A buffered Q follows the auto contact without canceling its damage and lands 32 ticks after the transition. A successful Q builds 30 Mog. F still guards toward the crosshair. Hold Ctrl or X to crouch or creep independently. All champions start at the maximum orbit distance of 12 m and the scroll wheel remains available.

Three confirmed attacks (autos or Q) in succession trigger a 4.5 m aura. Partial stacks expire after four seconds without a hit. Autos and Q refresh the active aura to four seconds. Pulses deal 18 base damage every half second without refreshing themselves. The aura drains 4 Mog per second outside Divine. At full meter, a 90-tick grace period lets C activate before the next drain.

E converts current Mog into four points of base shield per point of Mog and empties the meter, ending the aura or stance. At zero it still plays the drink and pushes at tick 48. Walk while drinking. Attacking after the first 24 ticks discards the can and returns the other hand to the mace. An earlier attack waits for that release. The shield remains and any pending push fires at release. E speeds up the auto chain from 72 to 60 ticks for six seconds. Q and E leave visual fractures that heal without changing collision.

Only C at 100 activates Divine Mog. Its 20-second drain starts immediately. C leaves movement and attacks live and empowers a swing in progress. Autos deal 135 and Q deals 190. Eight portrait cuts fill the side rails on the kicks of the supplied hardstyle excerpt. On the eighth kick the rails light up and the winged halo opens around the mace as it changes into a can over one second. Crick retains his original face. The next three successful strikes crush it in stages. The third sheds the shell and restores the mace for the rest of the stance. Misses, blocks and passive pulses do not spend hits. R is disabled. Use matching builds on both peers for the revised snapshot fields.

In **Solo → Training**, choose Sloan for the sword catch. Use **F8** to cycle Chomp, mace swing, mace slam and the dummy. Use **F9** to enter the mixed gauntlet. F8 or F9 exits the gauntlet. Every five seconds the next opponent lines up relative to you. You keep your position, movement, guard and cooldowns. Living players refill health and mana. Switching drills manually refreshes the kit in place. The gauntlet varies the order and timing, carries stamina and recovery into the next round, and scores blocks and successful evasions. Practice shows the result after contact. There is no countdown or timed guard prompt. Read the enemy flash and sound as in a match.

### Champion selection and match camera

The gallery starts each hero in idle. Drag the stage to rotate or select an ability icon to preview it. Head-centred portrait framing uses the HUD camera. The title and lobby retain the existing cathedral and menu artwork with larger controls, including Leave. All champions start matches at the 12 m camera limit and can zoom in.

### Temporary roster availability

Ben and Kacper remain listed as locked during rework. Normal menu navigation skips both. A previously saved locked choice loads Daniel. The editor review path retains all five entries for asset checks. Match identifiers and saved preferences remain compatible.
