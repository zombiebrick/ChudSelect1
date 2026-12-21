# Zombie Brick ability art

For zombiebrick at idle in gallery and at tick zero in the normal training HUD, expect four distinct silhouettes in Q E C R order. The previous two paw stamps were almost identical. Compare [old strip](Review/GlyphsBefore.png) and [32 px preview](Review/Glyphs32.png).

1. Q carries the pink heart pad and two forward shock crests.
2. E uses the smiling green pickle on white tilted paper.
3. C keeps all three holes in the block inside the mint return arrow.
4. R has a downward gold claw and magenta ground burst to separate it from Q.
5. Verified quarter-strip sampling against ChampionGallery.cs.
6. Traced the offset lower gutter to keep the left impact spike on R.
7. Centred by opaque bounds and retained at least six transparent pixels on each edge.
8. Reviewed the 512 × 128 strip and 32 px reduction. The main symbols hold. Small highlights merge at that size.
9. Ran Authoring/ZombieBrick/Glyphs.ps1 twice with identical PNG hashes, following the existing publish order. The generated original is Authoring/Source/ZombieBrick/Glyphs.png.
10. Verified unchanged importer hash and GUID 54dfa8c21575d7b459e64db02f968f12. No shared UI or rule edits.

Unity tint, mip filtering, cooldown overlap and Play review belong to the integration owner. These previews are offline.
