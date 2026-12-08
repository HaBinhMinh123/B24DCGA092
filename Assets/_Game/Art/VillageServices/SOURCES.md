# Village service identity assets

Three original transparent sprites generated with the built-in imagegen tool and copied into this project. No external download. Runtime-ready sprites are trimmed/downsampled with Point filtering, no compression and no mipmaps. Existing buildings and terrain art were retained.

## SignSource.png → WoodenPlaque.png

Prompt: Single reusable blank HORIZONTAL WOODEN SHOP SIGNBOARD sprite for cozy three-quarter top-down 2.5D pixel fantasy mining village. Broad rectangular plaque, width four times height, thick dark carved wood border, two small iron rivets at each end, warm chestnut brown plank center with subtle grain. The middle seventy-five percent is FLAT EMPTY DARK WOOD so large ivory lettering can be added in Unity. Symmetric straight-on front face, no angled perspective distortion, only very shallow bevel. Crisp detailed pixel clusters, warm daylight, matches wooden buildings and teal-roof mining outpost. Transparent alpha all around plaque. No post, no chains extending outside plaque, no text or symbols, no background, no other objects.

## FoodStallSource.png → FoodStall.png

Prompt: One isolated modular FOOD STALL sprite for a cozy 2.5D pixel fantasy mining village, three-quarter top-down front perspective matching detailed pixel-art wooden houses with stone feet, earth tones, teal/burgundy accents. Small permanent wooden soup-and-bread kiosk, warm muted red canvas striped awning, front counter with round bread loaves, small bowls, a steaming iron soup pot and a basket of apples; little side shelf, one lantern. Wooden supports with stone base. Large empty wooden fascia on the front below the canopy for a separate Unity text sign. Open serving window facing directly SOUTH/downscreen. Proportions compact, overall width about 1.25 times height, designed as a separate walk-up building prop. Daylight from upper left. Crisp pixel clusters, no blur, no thick cartoon outlines. NO people, NO readable lettering, NO text, NO whole map, NO ground rectangle, NO shadow plane. Transparent alpha background outside the object. Keep all parts inside image with generous transparent margin.

## InnSignSource.png → InnBedSign.png

Prompt: One isolated small hanging INN SIGN sprite for cozy pixel fantasy mining village. Wooden shield-shaped sign hanging from a short iron bracket and two little chains, warm dark brown wood with a LARGE clearly recognizable golden bed-and-pillow pictogram. Bed symbol is simple and readable at small game scale. Front view with shallow three-quarter thickness, detailed crisp pixel clusters matching cozy fantasy wood/stone village props. Transparent alpha everywhere outside sign. No letters, no text, no background, no wall, no building, no other props. Entire compact object visible.

## Lettering and reused assets

Sign lettering is editable TextMeshPro text, not baked into generated images. `ServiceSigns SDF.asset` contains the Vietnamese characters used on signs, baked from the project's existing VT323 font. Its existing OFL license is at `Assets/_Game/UI/Figma/Fonts/OFL-VT323.txt`. `SignLettering.mat` is a dedicated preset; existing UI fonts/materials were not replaced.

The Inn reuses `VillageHall.prefab`. Food seating reuses `PicnicTable.prefab` and `Chair.prefab`. Soup steam reuses `ChimneySmoke.prefab` at reduced scale. Dialogue introductions reuse NpcDefinition/DialogueDefinition/PlayerInteraction/DialogueUI. No stamina/hunger/purchase logic is embedded in the art.
