# Block contact poses

Gnash is Daniel's spring, clamp and recoil. Swing is Crickykaiser's wide cut. Breaker is his overhead Q. Each editable Blender file has samples 0–108 at 60 Hz. The sword intercepts at frame 43 and the attackers break contact around frame 74. ClashStage blends the live attack into samples 36–43, stretches the loaded part of the strike across the bind and blends out through separation. The original anticipation is skipped. Contact is 14% into the 1.25-second interaction and release starts at 77%. GuardCamera pans from each player's orbit. Keep the original 109 samples since playback uses normalized time. The guard point follows the centre section of Crick's shaft, Sloan's blade or the ward between raised paws. The attacking surface uses the muzzle marker or Bell with a 0.59 m face offset. The torso pivots with the weapon to keep the hands on the grip. The visible models share a temporary spacing adjustment during the bind. Only the attacker is in each Blender file.

From the project root, use Blender 5.3.1 to export edits. Keep the per-action JSON files with the blends. They store the joint order.

```powershell
$b='C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$a='Authoring/Source/Blocking'
& $b -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$a/author.py" -- --rebake
& $b -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$a/review.py"
```

author.py handles Daniel only. Without --rebake it replaces Gnash.blend using Daniel21. Run Blender with -P Authoring/Source/Blocking/iron.py to regenerate Swing and Breaker from 11-Warden.blend. This replaces both Crick blends. The script reads only the solver definitions of RoyalChain/bake.py and royal_swivel.py. It never runs the shared publishing code. Use -P Authoring/Source/Blocking/check.py to test the hand positions and orientation data. Use -P Authoring/Source/Blocking/review.py -- --iron to inspect only the two mace clips. Inspect each take at frames 30, 43 and 83. Confirm the muzzle clears the paws, the mace clears the helmet, the recoil is distinct from the lift and the hind paws reach the floor. Copy approved bytes to Assets/ChudSelect/Frontend/Match/Resources/Clash<take>.bytes, retaining the existing metadata. Verify contact and handoff in the isolated Unity bridge.

The Gnash bake writes frame and joint counts, ASCII joint names prefixed with one byte of length, then body height and XYZW armature-space rotations relative to rest per sample. Only signed vertical travel on Body is supported for Daniel. IronWarden stores armature-space XYZ positions and XYZW rotation deltas on all 60 game joints including the independent Mace, Bell and Impact. Daniel's Jaw marker drives Snarl as the joint is unweighted. The tail has no keys and stays under the existing simulation. Both mace actions must keep identical bone order.


