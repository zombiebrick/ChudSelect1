# The Last Parish

From the project root, run Blender 5.3.1 with these arguments.

1. `-b --factory-startup --python-exit-code 1 -P Authoring/Aram/parish.py` rebuilds the editable `Authoring/Source/Aram/Parish.blend`, stages the FBX and writes `audit.json` after a clean reimport. Back up any manual edits to the generated source before rebuilding. The generator borrows the Fallow court geometry functions and packed leaf art without rerunning its generators.
2. `-b Authoring/Source/Aram/Parish.blend -P Authoring/Aram/proof.py` renders the city, cottages, passage, houses, square and nature views. These use approximate materials. The Unity shader supplies moss, aged brick, rain streaks, lamp pools, wet stone, brass inlays and camera clearance. Match actors and structures are separate.
3. Check the audit and images. Repeat the first command with `-- --publish` to copy the validated FBX to `Assets/ChudSelect/Frontend/Resources/Aram`, retaining the Unity meta file.

The Blender +Y end of the road is the city. AramDistrict checks the brick bounds after FBX conversion and turns the model if necessary so city is world +Z. The play surface is level at Y zero. Use the same limits in parish.py, ParishStone.shader and SharedBattle. The renderer uses the training atmosphere, sun, leaf atlas and patina. It hides the practice deck's renderers during the match and restores them on teardown.


## Layout and checks

The Blender collection `LEVEL | verge and arcade guides` holds cubic guides for planting sweeps, lost façades and the surviving spans. They stay outside the runtime FBX. The meshes are baked. Edit the control coordinates in `verge.py` to change the generated layout on the next build. Manual changes to the guides in Blender do not update the meshes automatically.

The export checks triangle counts, colour and leaf UV streams, 18 connected tree skins per woodland section and both closed merchant skins with three morph targets each. See `components.json` for the remaining independent pieces by object. Lamps, windows, clothing colour assignments, masonry and canopies use named renderers in `AramDistrict.cs`. Keep the mesh names when exporting. Unity loads the `Thicket` and `ParishStone` shaders from Resources. Match actors, structures, river effects and interfaces do not appear in Blender proofs.

Run `-b Authoring/Source/Aram/Parish.blend --python-exit-code 1 -P Authoring/Aram/clearance.py` to write `clearance.json`. Positive numbers indicate clearance in metres for low scenery vertices relative to the lane edge. This sample excludes vegetation intended to overlap the paving and does not test triangle interiors or camera visibility. Use Unity review for playability and shading.

## Whole-map review, 18 December

Reviewed the Unity shots from 02:07 including Village, Street, Skyline, Woods, Hollow, Belfry, Forest, River, Cottages, Alley, Chapel and Centre. Rebuilt the district in Blender.

* The white gables and cathedral doors read as blank panels. Added side lights, shutters, iron strapwork, ogee trims, carved panels, eroded steps and dressed the ruined arcade. Broken slate surfaces now use their dominant face for mapping to limit streaking. The cathedral remains set back for haze.
* The old edge planting formed a bright continuous stripe. Changed heights and density, broke up plantings into drifts, added tapering twigs at trunk tips, scattered fern shadows, mossy rock strata, cool air in low woodland and uneven ground contact. Ford coordinates and bridge-free route are unchanged.
* The two merchants previously stood at isolated counters. Softened cap spots, sculpted mask rims, changed eye paint, reduced lantern intensity and carved the plinths. A projecting cathedral aisle now encloses the city vendor. Fungal banks, understory, roots and an outer ring of smaller caps join the nature vendor to the forest.
* The first bank crossed the playable edge and clipped through the counter. Cut back both terrain and roots, then reran the FBX checks, clearance report and complete proof sequence. The selected low-vertex test has no negative clearance in the final build. The shops are beyond the end line. This test does not cover individual fronds or triangle interiors.

Proofs use approximate Blender materials. Check Unity lighting, shader compilation, long-lens fog, coverage from moving cameras and performance separately. Product geometry totals 441,352 triangles before Unity culling. The backdrop cliffs and roof damage are still stylized. Some distant leaf groups use flat cutout sprays.

## Shop and lane assets

The later export includes the coroner, arched shop, revised woodland bank and turned glass. It has 468,544 triangles across the district. The two keepers are single connected skins with three shape keys each. Keep both UV sets on the shops and the coroner. UV0.x selects surface regions, UV1 carries the projection. The shop shader samples five Cleveland Museum of Art CC0 images from the item source cache. Glass, Jar, Binding, Pages and Brocade use IDs 167883, 153142, 130051, 121708 and 95777 respectively. See ../AramItems/Photos/Sources.json for URLs. Preserve those JPGs and import settings in Resources/Aram/Wares. The Blender preview shows geometry and base pigment. Unity applies the photos and reflections.

Run foley.py with Blender's bundled Python and NumPy to rebake the seven mono 44.1 kHz effects from the project DanielFoley stems. The game loads the clips through ParishAssets.Sound. The preview WAV includes the separate river sound, heartbeat and impacts.

## Using the art in another scene

Use ChudSelect.Frontend. Drag a prefab from Assets/ChudSelect/Frontend/Match/Resources/ParishPieces into the scene, or use the following in Play mode.

    var crab = ParishAssets.Spawn(ParishPiece.Model.Chuddle, transform);
    crab.speed = 3f;
    var tower = ParishAssets.Spawn(ParishPiece.Model.ParishTower, transform);

Other models are BrickKnight, GroveTower, GroveNexus, ParishNexus and Ford. They build renderers and bones on Awake, so edit mode displays roots only. Parent siblings together to share generated meshes and materials. Keep that parent alive for the lifetime of its instances. A rise in windup starts the attack pose. Disable autoAnimate when driving Pose(dt, speed, attackPulse) directly. These are presentation assets. Supply movement, health and hit detection from the destination mode.

ParishAssets.Hud(champion), ParishAssets.ItemPhotos(), AramMarket.Icon(rect,id), AramItems.All and AramDistrict.Build(parent,camera) are shared entry points. The district takes over the camera far plane and hides training deck geometry during its lifetime. The district contains the two merchants. The live scoreboard, damage tracking and draft still use match state. Reuse the art without loading a match or starting a network session.
