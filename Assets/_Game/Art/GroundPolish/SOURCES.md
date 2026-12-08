# Hub ground polish

Original textures generated for this project with the built-in imagegen tool; no external downloads. The source images are saved here rather than referenced from the tool cache. The game uses editable Tile assets and a shared SpriteAtlas, with Point filtering, uncompressed RGBA, and no mipmaps.

## MeadowSource.png

Prompt: Single seamless tileable GROUND GRASS TEXTURE for a cozy 2.5D pixel fantasy mining village, overhead ground plane, orthogonal not isometric. Entire square filled edge to edge, no borders no transparent area. Base muted moss forest green around hex #486B45. Rich but restrained pixel clusters: irregular low grass blades, tiny clover leaves, subtle soft organic tufts and patches, little dark moss accents, occasional desaturated olive highlights #64804C. Pixel art must have clearly visible crisp square pixel clusters, suitable downsampled to a 128x128 texture; avoid high-frequency photographic noise. Small low contrast organic mottling across the tile, no large blank plain green fields. Seamless wrap on ALL four edges, no directional lighting gradient. No trees, no tall bushes, no buildings, no paths, no objects, no rocks, no flowers, no text, no perspective horizon, no black outlines. Calm readable ground under characters, not neon, not a busy decorative carpet.

Imported as sixteen 64px subtiles covering a continuous 4x4-world-unit ground pattern. Existing natural props supply additional flowers and fern silhouettes.

## EarthSource.png

Prompt: One seamless tileable texture of WARM PACKED EARTH for the roads and mine entrance apron in a cozy pixel fantasy mining village. Top-down flat ground plane. Entire square filled to all edges with same uniform warm medium ochre brown soil, dominant base #A17C4E, lighter dust #B28A56, sparse tiny pebble flecks #8A6B48. Restrained low contrast pixel clusters and broad packed areas, subtle footprints of worn soil WITHOUT actual tracks, no large stones, no grass, no puddles, no cracks, no objects. Crisp pixel art, intentionally quiet detail, suitable downsampled to a 64x64 tile. All four edges seamlessly tile. No gradient, no vignette, no dark border, no background framing, no text. Must match a warm golden-brown sandy ground apron painted into an existing wooden mine gate sprite. Even color across the whole tile.

Imported as sixteen 16px subtiles on the existing quarter-unit road grid. All road branches and the added curved mine apron use the same palette and global tile phase. Existing gate/building/prop sprites are unchanged.

Authoring: `Assets/_Game/Editor/GroundPolishAuthoring.cs`; the saved result is in `Assets/Scenes/HubScene.unity`. No runtime terrain generator.
