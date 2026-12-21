# Zombie Brick particle review

The isolated Unity worker belongs to the integration owner. This is one effects author's revision record. The ten passes below describe changes to the work, with no claim of ten independent approvals or ten Play runs.

1. Replaced generated shapes with original transparent game art. StreetMagic contains the paw print, seal, green splash and star. Arcana contains a painted swat, heart, mint vortex and clay shard.
2. Separated the atlases onto two URP Unlit Particle materials. StreetMagic needed stronger alpha rejection because of haze in the transparent space. Kept a softer cutoff on the Arcana brushwork.
3. Moved particle shape, timing, colour, gravity, motion and size curves into an editable Unity prefab. The editor-only bake uses a temporary preview scene. Play reads the prefab once per actor.
4. Separated the Q paw, graffiti swipe, spray and floating hearts. Reversed the swipe and shifted the spray to mint for the empowered second swat, 15 ticks later.
5. Gave Pickle Tab a delayed splash, ground fizz and gold sparks. The smaller persistent bubbles run only during the buff. The first-person HUD has its own owner.
6. Made Recall contract on both the ground and the hero, followed by a late snap near the 24-tick reattachment. It tracks the player through movement.
7. Split the R warning into a ground seal, countdown and rising hearts. Authored the falling prop on a 42-tick animation clip. The landing has its own expanding ring, paw print, ballistic clay fragments, flash and staggered hearts.
8. Attached sparse mint motes to active brick magic. Gave the thrown model separate release chips, world-space trail and contact fragments at its presentation contact time. Preserved the three rotating masonry slide clips.
9. Bound playback to the presentation clock. Cached emitters, cleared live cues on death or rewind and sampled spell previews with the gallery clock. Fixed two partial-class name collisions found at integration.
10. Cross-checked BrickCombat and expanded Q with two angled ground swipes to suggest the forward cone. Added a small unarmoured claw swipe and a distinct gold fracture cue on the third brick in the combo. The heavy cue signals a charged shot even if it misses.

## Checks

The initial worker bake reported PASS with 13 groups and 36 particle systems. Inspected serialized output for 36 renderers, 36 disabled playOnAwake settings and animation position and Euler curves. Reviewed Review/Viscera/{Camera,Full,Nya,Throw,Pickle,Paw,Slam,Open,Bare}. The Nya paw was legible but large in the close camera, the Pickle burst was obscured by the head, and the R target was outside the close-up.

Follow-up pass after those captures capped the viewport size of Q billboards, added lime sprays on both sides of the head, shifted the buff toward lime and gave R a separate caster stamp and delayed kickback. The revised source passed both offline compilation checks. It requires the integration owner's second bake with 14 groups and 42 systems. The first captures do not demonstrate these revisions or the distant R landing.

Offline Unity 2022.3 Roslyn response-file compilation of the runtime and editor authoring source passed. The integration owner runs the worker bake, bridge captures, coverage and shared presentation checks. To regenerate the prefab, use Chud Select → Tools → Bake Zombie Brick particle show in Edit mode. Rebuilding overwrites the particle prefab, materials and PawDrop animation from the editor recipe.

Review the actual game camera for ground orientation, transparency, bloom, target clarity and HUD overlap. Verify the isolated preview layer and the mix on real audio hardware. Network catch-up, other arenas and frame cost with several simultaneous ultimates are unverified in this review.
