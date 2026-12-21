## Auto audio

Input is three spaced auto taps from full masonry. The character should release a distinct gritty scrape per spent brick, strike at the 115 ms contact point and leave a few short grains behind. Bare swipes and repeated snapshots should remain quiet of sliding sounds. Scope is the Zombie Brick presentation across modes. Root owns the muted Play worker and behavioural review.

### Offline review

The original samples peaked at 148, 157 and 165 ms. The first revision brought the impact to 115 ms, but the first take still peaked early at 71 ms and the overall level jumped about 5 dB. Reducing body resonance, friction gain and saturation preserved a sharper impact. The source is Authoring/ZombieBrick/Foley.ps1. The Unity gain is 0.78.

| Check | Result |
| --- | --- |
| Format | All three mono 44.1 kHz, 16-bit PCM |
| Length | 380, 396 and 412 ms |
| Onset and release | First and last samples zero in each take |
| Leading scrape | RMS over 0–90 ms rose from −21.9 to −17.1 dBFS on take one, comparable across takes |
| Impact time | Absolute peaks 117.7, 115.2 and 115.6 ms |
| Peak headroom | −2.08 dBFS each before playback gain |
| Body balance | Whole-file RMS −20.32, −20.71 and −20.24 dBFS |
| DC offset | Absolute mean under 0.0002 full scale |
| Chip tail | Last 10 ms below −73 dBFS RMS |
| Repeatability | Re-baked in a new shell and compared SHA-256 hashes. All unchanged |
| Trigger inspection | Cast serial plus spent-count increase gates the sliding cue. Three takes rotate in order. Audio data loads on stage setup with a swat fallback |

Measurements use raw PCM before Unity compression. No live output, listening test, mixer, guest or hardware validation by the audio contributor. Unity and shared simulation checks belong to the integration owner.
