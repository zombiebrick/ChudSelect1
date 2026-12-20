# Crick audio migration

## V2 current pass after listening feedback

Supersedes the original synthesis and table below. Rebuilt all nine from layered Kenney CC0 RPG Audio and Impact Sounds in Authoring/Source/pickle/Field (licenses in each pack) plus original filtered air, debris and pressure. Blender 5.3.1 -b -noaudio --factory-startup --python-exit-code 1 -P Authoring/Source/kaiser/crick_audio.py -- --publish. No Unity, device playback, C# or importer changes by audio owner. Parent owns editor and captured runtime evidence.

Walk and run use different footstep takes, grass, leather and cloth. No oscillating boot or armour tones. Walk energy peaks at 40 ms and rolls into a scuff around 150 ms. Mace air uses fabric, contact uses punches and leather, Q uses slowed stone and rolling debris. E drops the horn section and shortens to .92 s, down 6 dB in first 200 ms RMS. C draws air inward once. Miscellaneous catches now use leather. Still one take per gait with runtime pitch alternation. No separate gauntlet loop or swarm audio found in Crick. Confirm other intended sounds by timestamp.

Muted audit passed for nine PCM16 mono 48 kHz WAVs, 4x peaks below .9, DC below .0001, zero endpoints and final 10 ms RMS below -50 dBFS. Sweep lead 13–15 ticks plus contact peaked at .645 for strike and .713 for Q (rounded up). Offline Crick-v2.wav preview peak .713, eight walks and six runs with illustrative cadence, then two autos, Q, E, C and isolated misc cues. No room or runtime mix verification. Listening review pending.

## V1 archived

Nine original one-shots, no speech, samples or external media. Existing six WAVs replaced in place. New fault, divine and drain require Unity import by the integration owner. No metadata, runtime, worker or live editor edits by this audio pass.

## Integration

Mono PCM16 at 48 kHz. Gains are proposed starting points at pitch 1. Start sweep 14 ticks before impact (auto tick 18, Q tick 52 at 60 Hz). Its loudest 10 ms window starts 170 ms in, leaving about 63 ms before the contact. Keep misses free of flesh impact. Let Q land even on bare ground.

| Cue | Trigger and layers | Gain | Seconds | Peak dBFS | First 200 ms RMS dBFS |
|---|---|---:|---:|---:|---:|
| tread | Plant, packed soil, heel, damped plate | .55 | .32 | -4.0 | -17.4 |
| drive | Sprint or landing, deeper rebound and grit | .62 | .36 | -3.0 | -16.3 |
| sweep | Broad air displacement and trailing pressure | .48 | .48 | -1.9 | -12.1 |
| strike | Confirmed auto, smack and compressed body | .65 | .58 | -1.4 | -10.5 |
| fault | Q tick 66, fracture, rolling stone and settling debris | .72 | 1.95 | -1.2 | -7.6 |
| divine | E tick 48, brass section, open vowel choir, diffuse return | .68 | 2.16 | -1.7 | -9.1 |
| drain | C activation, descending voices, five suction pulses, catch at .8 s | .76 | 1.55 | -1.8 | -13.0 |
| alloy | Short metal catch | .50 | .53 | -2.6 | -13.8 |
| ward | Resonant guard opening | .50 | .88 | -2.6 | -12.6 |

Old plate_steps.py repeated six modes three times per footfall. New steps use one low-level, 12 ms decay plate cluster amid irregular soil bursts. Initial RMS dropped 3.9 and 2.9 dB respectively. Sprint still has grit above 1 kHz (7% energy vs 5.6% before). Check repeated steps for brightness. Sweep energy above 1 kHz fell from 48.7% to 5.1%. Strike gained 5.8 dB initial RMS before runtime gain. For the E attack, upper harmonics fade faster as brass pressure drops, informed by [UNSW brass acoustics](https://www.phys.unsw.edu.au/jw/brassacoustics.html). Choir entries vary in tuning, vibrato and breath length. C uses a darker vowel and closes inward.

## Muted standalone verification

Run Python with NumPy (tested with Blender bundled Python, NumPy 2.3.4) on Authoring/Source/kaiser/crick_audio.py to audit. Append --publish only to regenerate all nine. Same sample analysis before and after on the six existing cues. All nine passed format, 4x interpolated peak below .9 (maximum .872), DC below .0001, zero endpoints and last 10 ms below -50 dBFS RMS. Linear sums of sweep plus strike at 13/14/15 ticks peaked at .710/.621/.656, with fault at .815/.675/.658. No playback or captures. These sums exclude concurrent players, movement, music, compression and spatialization.

Integration owner retains Unity verification per Docs/Tools/README.md. Check imported clips and silent Analyze in Sound Design Studio, then verify trigger counts against CrickReel and CrickCloth. Check KaiserView, CombatFoley and MatchParticles.BreakGround for duplicate layers, including BriarFracture. Verify no stock ward or alloy overlays on E. Actual timbre, relative loudness, repetition and device translation await authorized listening. No sound judgement from muted footage.

## Roster follow-up from static inspection

1. Audit event ownership first. Frontend/Match/CombatFoley.cs schedules some simultaneous cast and contact events 46 ms apart and suppresses further contacts for 120 ms. Count starts by actor, cast, hit and clip in solo and replicated matches before changing the gate. Preserve alerts and test against misses, rapid hits and several players attacking together.
2. Kacper (crab) has six voice WAVs in Kacper resources. CombatFoley uses scissors or wood for prep and RatAudio/glass on every contact. Prioritize dedicated hollow shell knocks, claw snaps and wet scrapes. Reserve a brittle break for a meaningful rupture. Compare basic and heavy at matched level.
3. Ben (burger) uses eight RatAudio effects in BenView. Bell and Shatter both use glass, Heavy and Stomp both use imp_deep. Distinguish a springy bell from a single brittle break, sauce pressure from a splat and a grounded stomp from a body blow. Check Splash against the frontend pop_big_out layer.
4. Daniel (rat) already has ten shuffled edge takes. Keep that behavior. Runtime/RatAudio and CombatFoley both reference bite, contact and upheaval. Trace duplicate starts before mixing. Keep the bite stack pitch detail and let only one source deliver the main transient.
5. Sloan (pickle) already has ten banks and separate pitch voices. Check StoneCut charged ground, tear and contact layers with the local Marker and nonbasic Crack/Firm in CombatFoley. Reduce redundant attack peaks before adding variants. Keep shield block and ready cues legible.
6. Boss attacks share firm, weight and snap with player feedback. Give telegraphs a distinct slow intake and heavy release. Test in a wave where AramWaveAudio reuses wood and imp_deep. Compare equal-gain captures with towers and status cues present.

Only Crick assets changed. Roster findings describe code paths at review time, with no assertion that every path fires together.

