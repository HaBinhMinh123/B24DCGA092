# Cozy rounded shop art — 2026-11-01

Created with the built-in image_gen tool for this project; no external asset download. Selected original PNGs and alpha are preserved in this folder. Exact prompts are stored outside Assets in `Documentation/QA/ShopCozy/ArtPrompts.json` and `EnclosurePrompts.json`.

- `UnifiedWarehouse.png`: a continuous U-shaped cupboard. Three contiguous SpriteRect regions partition the same original image to preserve all joins while supporting independent back/arm Y sorting. Its interior/outside alpha is genuinely transparent. One saved `WarehouseUCabinet.prefab`, separate slanted solid arm footprints and a solid rear footprint.
- `HoneyOakFloor.png`: warm oak repeat texture used by the saved Honey Oak Floor Tilemap.
- `WarmClayFloor.png`: warm pale pavers on the warehouse Tilemap.
- `CozyShopWindow.png`: front wall window with curtains and ivy.
- `CozyWallBand.png`: a repeating walnut/rose-clay wall strip. Saved native mesh sections wrap it around the room's rounded outline, with separate timber cap, contact shade and a dark exterior. The enclosure is not a full-room painted background.
- `ShopSideWindow.png`: foreshortened side window, mirrored on the opposite wall.
- `ShopOpenDoorway.png`: open doorway with transparent center and doorstep; it decorates the existing Hub exit, not a new transition system.

World sprites/texture strips use Point filtering, no mipmaps and no compression. Floor tiles do not have blocking colliders. No source image was processed with an image-editing script; SpriteRect metadata and mesh UVs are native Unity authoring.

The wall mesh strips use Unity's existing URP Unlit shader for a stable wall tint; floor/furniture/door/window sprites retain the existing Sprite-Lit material and 2D lights. No custom shader or runtime scene builder was added. Native mesh/material assets live under `Enclosure/` and are editable from the saved scene.

WallFittedWarehouse.png was generated with the built-in image tool for the Shop counter follow-up. Its three saved native mesh sections fit the cupboard to the existing warehouse boundary, with independent ground-footprint colliders in WallFittedWarehouse.prefab. The material uses URP Unlit with a fixed warm tint to match the enclosing wall. Source asset and prompt details: Documentation/QA/ShopCounters/WallFittedAsset.txt. The old UnifiedWarehouse image remains available for reference; its scene instance has been replaced.
