# North village art

Three original raster assets generated with the built-in imagegen tool for this project. Source files remain here; runtime uses imported, trimmed sprites with Point filtering, no compression and no mipmaps.

- `GrassEdgeSource.png`: independent narrow grass-overhang border, muted forest-green pixel clusters, olive highlights, short tufts, small brown roots, transparent background. Generated for the user's grass-edge reference. Used by `GrassEdge_1..15` tiles in the separate `GrassEdgeTilemap`.
- `RockCliffSource.png`: single reusable broad angular gray rock-cliff module, moss on ledges, south-facing three-quarter perspective, transparent silhouette; no cave/building/map baked in. Trimmed as `RockCliff.png`, assembled as three independent solid prefabs around the existing mine entrance.
- `SmokeSource.png`: one pale warm-gray pixel smoke puff, irregular three-lobed silhouette, transparent background, no chimney/fire baked in. Trimmed as `SmokePuff.png`; the smoke prefab animates four staggered puffs rising, expanding and fading over 3.6 seconds.

Prompt set: cozy pixel-fantasy mining village, crisp pixel clusters, top-left daylight, earthy desaturated palette, independent reusable transparent sprites, no text, no whole-village background. No external asset download.

All generated images were copied from the tool output into this folder. Editor authoring: `NorthVillageAuthoring`; saved scene: `Assets/Scenes/HubScene.unity`. No runtime map generator is involved.
