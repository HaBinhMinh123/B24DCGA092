# Merchant detail art — 2026-10-31

Created for this project with the built-in image_gen tool. No external/downloaded asset pack was used. Original generated PNGs remain at the tool's output location; the selected copies and their alpha are saved in this folder.

- `MerchantDetails.png`: six independent sprites, sliced by Unity import metadata: merchant supplies shelf, bookkeeping kit, packing bench, weighing-scale banner, decorative wall clock and waiting bench.
- `TableLantern.png`: compact brass/teal tabletop oil lantern.
- `TradeRug.png`: teal/ochre woven display mat.

All use Sprite import, Point sampling, no mipmaps and uncompressed textures. The atlas is separated by SpriteRect metadata rather than image-editing/copying pixels. Props and their ground footprints are separate editable prefabs in `Assets/_Game/Prefabs/ShopInterior/`. The rug, ledger, wall banner, wall clock and tabletop lantern have no blocking collider. Furniture has small solid ground footprints and reuses the existing Y-sort behavior.

Exact prompts are in `Documentation/QA/ShopDetail/ArtPrompts.json` outside Assets. The atlas's actual object layout was inspected and sliced to its drawn bounds rather than assuming equally sized cells. Transparency was checked. A decorative clock is not a second game-time system; parcels/supplies are not spendable inventory or static sale ore.
