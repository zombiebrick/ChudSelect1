# Chud Select pre-match flow

Open Assets/ChudSelect/Scenes/RatTraining.unity and enter Play. The frontend takes control on scene load. The existing Chud Select training test bypasses the menu. The custom Chud Select > Build Windows frontend command builds this scene directly into Builds/ChudSelect without changing the user's saved build scene list. Keep the executable, ChudSelect_Data, MonoBleedingEdge, UnityPlayer.dll and crash handler together.

## Start a party

1. Choose a display name on first launch. Saved names are reused locally. Rename in Settings, including during a match.
2. Play with friends uses private Unity Relay. Host lobby, then Copy join code. Friends use the same build, paste the code and select Join. Keep the host running. Solo and Training ground work offline.
3. Choose a portrait once. Drag the hero to rotate. Click the four icons for ability poses. The host chooses a mode in the lower right. Ready up to lock your pick. A full party has five players.
4. Ready players enter the loading screen together for 2.5 seconds. Press Esc in the arena for Resume, Settings, Controls or Return to lobby. The last option asks for confirmation and returns everyone together. Online combat continues while menus are open.
5. Training starts immediately with base equipment slots empty. Items, gold and augments are disabled in both solo and party training. XP and champion abilities work normally. ARAM starts with three augment choices and 1,400 gold. Choose one to unlock movement. Use **B** at spawn or while dead to buy equipment. Training keeps a respawning target in solo and opponents in parties. ARAM adds towers, waves and a Nexus. Odd ARAM teams get a Crickykaiser bot.
6. **MatchEntry** creates **OnlineArena** even offline. A solo PartySession is its own host and needs no network connection. **SharedBattle** owns the 60 Hz combat simulation. **BattleActor** presents the same champion rig and effects to everyone. Network guests submit inputs and receive snapshots at up to 30 Hz. **LocalArena** contains the training drill and Titan Hunt rules.

### Titan Hunt · The Holy Crick

Choose **Solo play** or form a private party, then open the mode picker in the lower right and choose **Titan Hunt**. All one to five hunters start on the same team with their base kits. Normal roster locks still apply. Slay Chuddle before the whole party falls. There is no extraction or time limit.

* Steer through the gate with your party. The amulet wakes beneath the rose window. Hatchlings seize it and a tremor wakes Chuddle above the cloud bank. You have full control after twenty seconds. Mouse and right stick orbit freely without locking on. Scouts approach from the centre-left before the west bell tower falls. Use them to charge venom before the plunge.
* Hit the active pincer, wrist or forearm as soon as your weapon can reach it. The gold bar tracks the remaining shell. Repeated hits widen the wound around your point of contact, even when the impact transfers damage to a nearby support. Strip seven eighths of the right green shell. After a four-second reaction, fight the left green claw. Break that shell to enrage Chuddle. Both hands grow red armour over their own wounds. Run onto the embedded tip to reach higher armour.
* Watch your flanks. Hatchlings swarm the embedded claw. Watch for a pair to flash orange and lunge along their locked heading. Cleave a group to charge venom for your next strike. Stop hatchlings feeding on torn muscle before they grow larger and hit harder.
* The main claw locks 44 ticks before impact. Read the shape on the ground. Jump or step out of the strip for a low sweep. The claw plants after a circular strike. Roll with **F** in the final 16 ticks to avoid the blow and its returning crest for your hunter only.
* During the molt Chuddle smashes the cathedral. Regroup as soon as the camera returns. The red claws alternate overhead strikes, starting with a charged plunge. The new shell takes 40% more damage to break and the red hatchlings move faster, hit harder and have more health. When it glows again, climb the claw or jump over the outward shockwave. Watch for a chasing overhead strike if you sprint or stay high.
* The hollows are walkable in both directions. Ground speed follows the slope. Approach a ledge and jump toward it to climb. Walk up stairs and planted claws normally. In solo, defeat ends the attempt. With friends, your rescue point stays where you fell.
* Stand still within three metres of a fallen friend for two seconds to revive them. Movement, attacks and taking damage interrupt progress. They return with 45% health and a small shield. If the last hunter falls, the party loses.
* Strip seven eighths of each red shell and destroy the blue cell at each tip. Damage stays on that hand when it withdraws. Destroying a cell takes its claw out of the attack rotation. Once the power drains and Chuddle retreats, a living hunter must approach the amulet in the centre of the court to complete the stage.

[Hunt review](Review/Titan/README.md) · [Blender sources](../Authoring/Source/Titan)

### Where to change a champion

- Edit shared hit areas, ability timing, damage and status rules in [SharedBattle](../Assets/ChudSelect/Frontend/Match/SharedBattle.cs) and the corresponding champion motor. Every player has a build and augment state. Training keeps both empty and uses the build for mana. NPCs have neither. Keep map bounds and objective logic separate.
- Edit model animation under [Champions](../Assets/ChudSelect/Champions) and its replica in [BattleActor](../Assets/ChudSelect/Frontend/Match/BattleActor.cs). Update gallery previews, HUD text and tests when inputs change.
- All playable cameras use ArenaGrade over the Quay lighting. LaneInterface, AramInventory, AramScoreboard, AramMarket, CombatFoley and the damage indicators apply to all maps despite historical names. The podium and portrait use isolated preview cameras. The editor-only Daniel diagnostic bypasses the frontend.
- Run Authoring/Frontend/Check.ps1 for practice, boss and lane transport and Authoring/Frontend/Duels.ps1 for combat timing. The Unity ARAM review also opens training for each hero.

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

Choose Solo play or host a private party, select ARAM Mayhem and ready up. Start with 1,400 gold. Choose one of the three opening augments to leave base. The host enforces that choice separately for each player. Your selection survives death. Press **B** to browse the abbey. Buy and sell on your own end behind the 79 m line or while dead. Pick a recommendation, browse All items or use Item sets. Click a final item to pin it. Right-click or left-click an available part in the recipe to buy it instantly without losing the pinned item. Select an inventory item to inspect a sale. Undo last trade reverses one purchase or sale while still eligible at the shop. Leaving base alive or entering combat clears the option. Parts automatically count toward upgrades. Retreat behind your nexus for health and mana. **G** opens augments. Take an additional choice every third level through 18, for seven picks total. Each round offers three Silver, Gold or Prismatic cards of one rarity from a library of 52. Boots add movement speed, one pair at a time. Press the same key again or Esc to close. The battle continues while browsing.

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

## Roll and solo defence practice

Tap **F** to duck and roll along movement input or forward from rest. The roll covers 6.3 metres on open ground. The first 19 of 32 ticks evade attacks and the next roll is available 60 ticks from the start. Holding F never repeats it. A roll can interrupt a grounded attack even during its downswing or recovery. Delivered damage and spent skill cooldowns stay committed. A fresh left click can interrupt the roll for a ready auto and immediately gives up evasion. Holding left click through the roll keeps evasion. Jumps, control effects, protected transformations and traversal can prevent rolling.

Daniel’s Q resolves on the first accepted tick using the direction at press. The jaws and hit confirmation play during recovery. Only the F8/F9 training opponent telegraphs Chomp for 24 ticks. Holding a movement direction blends the last five roll travel ticks into running or sprinting. Crick alternates left and right swings. Move through either swing, including contact. They hit 22 ticks after starting and chain every 46 ticks. Each hit deals 134 base damage or 176 during Divine. Each confirmed swing builds 22 Mog and briefly checks the mace on contact. The next left and right swings use a second pair of low diagonal cuts. Tap Q for Fault Line or hold Q to walk slowly and aim. The lift waits at tick 39. Release to complete the same 66-tick attack, with a 3.6 by 8 m footprint starting at the caster. Holding does not change damage or range. Stay still for a one-second mace pin or move to lift it early. Press Q during either auto or its recovery to chain directly into a shorter backswing. A buffered Q follows the auto contact without canceling its damage and lands 32 ticks after the transition. A successful Q builds 30 Mog. Hold Ctrl or X to crouch or creep independently. All five champions start with a right shoulder view, a centred reticle and overhead HP. Nameplates display the player name. See Docs/Review/RosterHud for comparison captures. The scroll wheel adjusts distance.

Three confirmed attacks (autos or Q) in succession trigger a 4.5 m aura. Partial stacks expire after four seconds without a hit. Autos and Q refresh the active aura to four seconds. Pulses deal 18 base damage every half second without refreshing themselves. The aura drains 4 Mog per second outside Divine. At full meter, a 90-tick grace period lets C activate before the next drain.

E converts current Mog into four points of base shield per point of Mog and empties the meter, ending the aura or stance. At zero it still plays the drink and pushes at tick 48. Walk while drinking. Attacking after the first 24 ticks discards the can and returns the other hand to the mace. An earlier attack waits for that release. The shield remains and any pending push fires at release. E speeds up the auto chain from 46 to 42 ticks for six seconds. Q and E leave visual fractures that heal without changing collision.

Only C at 100 activates Divine Mog. Its 20-second drain starts immediately. C leaves movement and attacks live and empowers a swing in progress. Autos deal 135 and Q deals 190. Eight portrait cuts fill the side rails on the kicks of the supplied hardstyle excerpt. On the eighth kick the rails light up and the winged halo opens around the mace as it changes into a can over one second. Crick retains his original face. The next three successful strikes crush it in stages. The third sheds the shell and restores the mace for the rest of the stance. Misses, blocks and passive pulses do not spend hits. R is disabled. Use matching builds on both peers for the revised snapshot fields.

In **Solo → Training**, use **F8** to cycle Chomp, mace swing, mace slam and the dummy. Use **F9** to enter the mixed gauntlet. F8 or F9 exits the gauntlet. Every five seconds the next opponent lines up relative to you. You keep your position, movement and cooldowns. Living players refill health and mana. Switching drills manually refreshes the kit in place. The gauntlet varies the order and timing, carries recovery into the next round, and scores successful evasions. Practice shows the result after contact. There is no countdown or timed roll prompt. Read the enemy flash and sound as in a match.

### Champion selection and match camera

The gallery starts each hero in idle. Drag the stage to rotate or select an ability icon to preview it. Head-centred portrait framing uses the HUD camera. The title and lobby retain the existing cathedral and menu artwork with larger controls, including Leave. All champions start matches at the 12 m camera limit and can zoom in.

### Temporary roster availability

Ben is selectable as burger. Kacper remains locked during rework. Normal menu navigation skips Kacper. A previously saved locked choice loads Daniel. The editor review path retains all five entries for asset checks. Match identifiers and saved preferences remain compatible.
