# Zombie Brick sculpt review

The Blender 5.3.1 source is [ZombieBrick.blend](../../../Authoring/Source/ZombieBrick/ZombieBrick.blend). Rebuild through [build.py](../../../Authoring/ZombieBrick/build.py) and [sculpt.py](../../../Authoring/ZombieBrick/sculpt.py) from the project root. The first file assembles the shell, pivots and packed materials and exports the rigid model before the throw study. Performance.blend carries the separate animation work.

## Iteration record

These are sculpt passes grouped into four inspected Blender builds. Compare [the original](Review/Model/) with [the new front](Review/Sculpt/Full.png), [back](Review/Sculpt/Rear.png), [half-spent shell](Review/Sculpt/Half.png), [body](Review/Sculpt/Exposed.png) and [face](Review/Sculpt/Detail.png).

1. Replaced isolated faceted shapes with connected rings following the cranium, cheekbones and deep orbital sockets. Smooth normals stay on the body.
2. Cut a recessed oral cavity and set irregular individual upper and lower tooth rows around an articulated Jaw. Torn cheek fibres overlap it.
3. Separated the eyes, limbal rings, highlights and lids. Offset the pupils and modelled the brow in relief to keep the glare legible at distance.
4. Gave the ears articulated roots, inner folds and jewellery. Built a separate forelock pivot.
5. Split the limbs into joint-local masses with cords of muscle, bony hands, knuckles and toes. Kept the paw prop independent.
6. Sectioned the chest around a broken rib cage. Added heart chambers and vessels to Heart, hanging loops to Guts.
7. Cut a sweeping cloth silhouette with folded panels and a torn hem behind the back tag. First build, 26,974 triangles. [Body](Review/Sculpt/01.png) and [rear](Review/Sculpt/01Rear.png).
8. Drew the hair out of the rear surface of the head. Reworked exposed meat around the face, limbs and abdominal cavity with narrow sagging tendons, clots and stretched skin. Extended a separate loop towards the knee. Second build, 29,922 triangles. [Body](Review/Sculpt/02.png) and [rear](Review/Sculpt/02Rear.png).
9. Anchored the legs in welted boots with gold lace hooks and crossed laces. Added shoulders, metal trim, claws and strapped paw emblems to break up plain slab edges.
10. Framed the crown with a headband, rivets, ear trim and a swept fringe. Extended the cape beyond both shoulders. Added the double star clasp, utility pouches and green flask. Third build, 38,338 triangles. [Front](Review/Sculpt/03.png) and [open wrist rings](Review/Sculpt/03Exposed.png).
11. The third build left large gaps inside the wrist guards with the bricks spent. Filled in the leather, added side braces and seated the pads against a backing.
12. Nya preview showed eye highlights through the wink. Expanded lid clearance to 31 mm beyond the eyeball and lowered the cap edge. Inspected Nya6 and Waiting1 from the motion build. The highlight is hidden on the closed side.

## Checks and scope

The fourth build exported at 39,202 triangles including props. Blender validated meshes, atlas bounds, 20 brick objects, six outward quad faces apiece, minimum length ratio 2.16, and ascending horizontal spend order with the smile reserved. Brick faces retain a second UV channel for the joint shading. The two packed Blender images preview the colour artwork. Runtime lighting, spell particles, physics and controller timing require separate Unity verification by the integration owner. Intersections between rigid clothing and bricks at extreme joint angles remain possible. Snapshot comparisons do not cover every frame.
