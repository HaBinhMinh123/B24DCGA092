# Workshop UI assets

`WalnutPanel.png` was generated with the built-in image_gen tool on 2026-10-29, then copied into this project. The original generated PNG and its alpha were preserved. It is a blank decorative background, imported as a nine-slice Sprite (144px borders), Point filtering, no mipmaps, no compression. Live Unity text, controls, icons and opaque interior remain separate editable objects. No frame-sized UI screenshot is used.

Saved project path: `E:/game/demo/Assets/_Game/UI/Hub/Workshop/WalnutPanel.png`.

Generation prompt:

> Create ONE production game UI panel background sprite intended for Unity nine-slice, not a mockup or full screen. Square 1024x1024 canvas. Cozy pixel fantasy mining village / ore merchant game. A very clean refined square panel, front-facing perfectly symmetric, straight horizontal and vertical edges. Dark walnut outer frame with chamfered corners, subtle hand-carved timber grain, thin aged brass inner inlay, small forged iron corner braces with a single brass rivet each. Only the corners and outer 90 pixels carry decorative detail. Entire center must be an uninterrupted flat warm charcoal-brown #30271F, NO grain or illustration in the center, suitable for cream-colored live text overlay. Border color muted walnut #684B32, highlight #B68D52; no blue, teal, turquoise or green. Limited coherent palette, handcrafted crisp pixel-art edges at a logical 256px pixel resolution, no blurry painterly gradient, no glow. Isolated on genuinely transparent background outside the frame, small 12px transparent margin. Opaque interior. Do not put text, letters, icons, buttons, divider lines, gear, tools, a scene or a screenshot inside the panel. Clean upscale indie game inventory/settings skin. Corners need to survive nine slicing with 128px border at native resolution.

`HubBody SDF.asset` is a baked TextMeshPro font atlas created from the project's existing `Assets/TextMesh Pro/Fonts/LiberationSans.ttf`, including the Vietnamese characters used in the UI. Existing pixel VT323 is retained for titles. No new external font was downloaded.

Cog/folded-map icons are editable native Unity UI shapes from the existing toolbar workflow; coin, pickaxe and other equipment icons reuse `Assets/_Game/Art/MachDa/` sprites.

## Soft Hub UI revision — 2026-10-29

`MinerRepairingLantern.png` was created with the built-in image_gen tool using the existing `Assets/_Game/Art/MachDa/MinerIdle0.png` as a character/style reference. True alpha is preserved. Imported Point, no mipmaps, uncompressed, PPU 100. Decorative illustration only; no gameplay code embedded in it.

Saved path: `E:/game/demo/Assets/_Game/UI/Hub/Workshop/MinerRepairingLantern.png`.

Prompt: Create one transparent UI vignette for a cozy pixel fantasy mining and trading game. Depict the same friendly bearded miner in amber hardhat and teal work clothes sitting at a compact wooden workbench, carefully repairing an old brass lantern with a screwdriver. Warm amber lantern. Three-quarter view, whole character and bench visible, centered with transparent margin, readable at 200 pixels tall in a settings sidebar. Polished deliberate pixel clusters, clean silhouette. Walnut, muted teal, amber, ivory. A few small tools and a restrained spark. No background, panel, text, watermark or second character. Preserve recognizable beard, hardhat, teal jacket, boots and backpack.

`SoftRound.png` and `MapGlyph_*.png` are original deterministic UI masks authored by `HubSoftUIAuthoring.cs`: anti-aliased rounded nine-slice and a matching symbolic set (pickaxe, shopfront, anvil, bed, food bowl, notice board, player navigation arrow). Bilinear filtering is intentional for these UI silhouettes; world pixel art remains Point. Rounded controls, labels and icons are separate native editable UI objects.

`VillageUI HD SDF.asset` is the current Hub typeface, baked from the existing licensed LiberationSans font with Vietnamese glyphs at 96px sampling / 4096px atlas, bilinear SDF sampling. Earlier pixel title font is no longer assigned to live Hub Canvas text. World signs use a separate outlined material, leaving UI text clear and unoutlined.

`VitalFill.png` is a 512x32 transparent capsule mask authored by HubCharacterHUDAuthoring for the live Health/Stamina fill Images. Bilinear, uncompressed, no mipmaps. Native Image.fillAmount follows GameSession.Character data; labels are live TMP text. Current Hub portrait reuses Assets/_Game/Art/Village/Miner_0_0.png.
