# Zombie Brick lifecycle review

Scope is Zombie Brick presentation only. The root integration owner runs the isolated worker and the shared coverage matrix. Repeat the E cast from Review/Viscera/Tab.png, defeat at tick 18 and immediately attack on respawn. Verify the tablet disappears, the shell stays depleted through defeat, and the released brick reaches full size before the body finishes its spawn animation.

1. Death during E previously left the tablet visible. Hide it at defeat.
2. Stop lingering audio on defeat.
3. Clear particle timers and the paw once per defeat.
4. Hide the loose stage instead of reassembling twenty pieces every defeat frame.
5. Reactivate the stage on the first living sample and restore the authoritative piece count.
6. Normalize each newly detached piece for the shared uniform spawn scale.
7. Preserve the prior scale for pieces already in stage space.
8. Cache constant joint basis products for the 27-joint pose and mouth attachment.
9. Reviewed gallery and face-only paths. Both avoid stage and sound initialization.
10. Reviewed destruction of stage, generated clips, effect bank and per-view materials. Imported slide samples remain resource-owned.

The offline Unity 2022.3 Roslyn runtime compilation passed using a copied editor response file and separate output under Library/BrickLifecycle. No simulation, network, combat costs or shared controller changes. Death and respawn captures, live sound and multi-actor cost remain unverified here.
