# Prototype assets

Downloaded on 2026-10-05 from the approved publisher pages. Images are unmodified.
Original downloads and extracted source files: `Downloads/PrototypeAssets/` at the project root.
Only the selected art is copied into this Assets folder; no gameplay, scenes, prefabs or import metadata were created manually.

## Sources and licenses

| Folder | Asset / creator | Source | License |
| --- | --- | --- | --- |
| TinyWorlds | Spelunky inspired Tileset / TinyWorlds; miner animations by withthelove and TinyWorlds | https://opengameart.org/node/82529 | CC0 1.0; the animation contributor also explicitly releases the additions as CC0 in the comments |
| GrafxKid | Cave Tileset / GrafxKid | https://grafxkid.itch.io/cave-tileset | CC0 1.0; original `_LICENSE.txt` retained |
| DavoltC | Ore Tileset - Eight Ores / DavoltC | https://opengameart.org/content/ore-tileset-eight-ores | CC0 1.0 |
| HDST | Treasure hunter game assets / hdst (HaveDream) | https://opengameart.org/content/treasure-hunter-game-assets | CC0 1.0; original readme retained as `HDST/SOURCE_README.txt` |
| GameIcons | Backpack and Exit door / Delapouite | https://game-icons.net/1x1/delapouite/backpack.html and https://game-icons.net/1x1/delapouite/exit-door.html | CC BY 3.0; attribution required |

License links:
- CC0 1.0: https://creativecommons.org/publicdomain/zero/1.0/
- CC BY 3.0: https://creativecommons.org/licenses/by/3.0/

CC0 permits modification and commercial use without mandatory attribution.
CC BY 3.0 permits modification and commercial use with appropriate credit, a license link and identification of derivative changes.

## Credits to include when using the GameIcons images

Backpack by Delapouite, Game-icons.net, licensed under CC BY 3.0.
Source: https://game-icons.net/1x1/delapouite/backpack.html
License: https://creativecommons.org/licenses/by/3.0/
Changes: none.

Exit door by Delapouite, Game-icons.net, licensed under CC BY 3.0.
Source: https://game-icons.net/1x1/delapouite/exit-door.html
License: https://creativecommons.org/licenses/by/3.0/
Changes: none.

Optional credits: TinyWorlds and withthelove; GrafxKid; DavoltC; HDST / HaveDream.

## Suggested prototype selection

- Player: `TinyWorlds/oldmanminer_animated-sheet_0.png`.
  The publisher's frame order is: standing, walking 1, walking 2, jump, fall, hurt 1, hurt 2.
  Standing and jump are single poses. This is a simple walk cycle, not a separate run animation.
  The actual sheet is 144 x 16 pixels: slice with a 16 x 16 grid and use the first seven cells for the states above.
- Cave terrain: GrafxKid's brown or gray tile sheet, using a 16 x 16 slicing grid.
- Background/platform details: GrafxKid's scaffolding sheet and complete static background.
- Three resources: `DavoltC/coal.png`, `DavoltC/copper.png`, `DavoltC/iron.png`.
  The other five ore images remain available. The same sprites can serve as temporary inventory icons.
- Pickaxe: `HDST/pickaxe.png`.
- Pixel exit: `HDST/door/door.png`; `exit1.png` through `exit11.png` are supplied animation frames.
- Backpack icon: `GameIcons/backpack.png`.
- Alternative exit marker: `GameIcons/exit-door.png`.

## Manual Unity setup

Select the pixel images and set Texture Type to Sprite (2D and UI), Filter Mode to Point,
Compression to None and Generate Mip Maps off. Use Pixels Per Unit 16 as a starting point for the 16-pixel art.
DavoltC's ore files are 63/64 pixels wide; use Pixels Per Unit 64 to display each ore at approximately one world unit.
Set Sprite Mode to Multiple for sheets and slice them in the Sprite Editor. Individual images use Single.
The GameIcons images are smooth UI icons, not pixel art; keep them separate from pixel terrain settings.
Unity will generate its own .meta files during import. No scene references, animation clips or Animator were configured here.

Download SHA-256 hashes and verified PNG dimensions are recorded in `Downloads/PrototypeAssets/`.
