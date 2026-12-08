using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MineDemo.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class GameAudioSetup
{
    const string AudioRoot = "Assets/_Game/Audio/";
    const string LibraryPath = "Assets/Resources/GameAudioLibrary.asset";
    static readonly string[] Scenes = { "HubScene", "HuntScene", "HomeScene", "RestaurantScene", "ShopScene", "MineScene" };

    [Serializable] class Manifest { public ManifestEvent[] events; }
    [Serializable] class ManifestEvent { public string path, bus; public float volume, pitch, maxDistance = 15; public bool spatial, loop; public ManifestLayer[] layers; }
    [Serializable] class ManifestLayer { public int surface = -1; public float volume; public string[] clips; }

    [MenuItem("Game/Audio/Rebuild Audio Library")]
    public static void Run()
    {
        var json = File.ReadAllText(AudioRoot + "AudioEvents.json");
        var manifest = JsonUtility.FromJson<Manifest>(json);
        var surfaceCounts = Regex.Matches(json, "\"surface\"").Count;

        var library = AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(LibraryPath);
        if (library == null)
        {
            Directory.CreateDirectory("Assets/Resources");
            library = ScriptableObject.CreateInstance<GameAudioLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        var events = new List<GameAudioLibrary.Event>();
        int clipsTotal = 0, surfaced = 0;
        foreach (var e in manifest.events)
        {
            var layers = new List<GameAudioLibrary.Layer>();
            foreach (var l in e.layers)
            {
                var clips = l.clips.SelectMany(Expand).Select(p => Import(p, e.loop)).ToArray();
                if (clips.Length == 0) throw new Exception("No clips for " + e.path + ": " + string.Join(",", l.clips));
                bool hasSurface = Regex.IsMatch(json, "\"surface\"\\s*:\\s*" + l.surface + "\\s*,\\s*\"clips\"\\s*:\\s*\\[\\s*\"" + Regex.Escape(l.clips[0]));
                if (hasSurface) surfaced++;
                layers.Add(new GameAudioLibrary.Layer { clips = clips, surface = hasSurface ? l.surface : -1, volumeDb = l.volume });
                clipsTotal += clips.Length;
            }
            events.Add(new GameAudioLibrary.Event
            {
                path = e.path, bus = e.bus, volumeDb = e.volume, pitchSemitones = e.pitch, spatial = e.spatial, loop = e.loop,
                maxDistance = e.maxDistance > 0 ? e.maxDistance : 15, layers = layers.ToArray(),
            });
        }
        if (surfaced != surfaceCounts) throw new Exception($"Surface layers: matched {surfaced}, json has {surfaceCounts}");
        library.events = events.ToArray();
        library.tileSurfaces = MeasureTiles();
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Audio] GameAudioLibrary: {library.events.Length} events, {clipsTotal} takes, {library.tileSurfaces.Length} ground tiles " +
                  string.Join(", ", library.tileSurfaces.GroupBy(t => t.surface).OrderBy(g => g.Key).Select(g => $"{SurfaceName(g.Key)} {g.Count()}")));
        foreach (var e in library.events)
            Debug.Log($"[Audio]   {e.path}: " + string.Join(" + ", e.layers.Select(l => (l.surface >= 0 ? SurfaceName(l.surface) + ":" : "") + l.clips.Length)));
    }

    static string SurfaceName(int s) => s switch { 0 => "grass", 1 => "dirt", 2 => "stone", 3 => "wood", _ => "?" };

    static IEnumerable<string> Expand(string pattern)
    {
        string dir = AudioRoot + Path.GetDirectoryName(pattern).Replace('\\', '/');
        var re = new Regex("^" + Regex.Escape(Path.GetFileName(pattern)).Replace("\\*", "\\d+") + "\\.(wav|ogg)$");
        return Directory.GetFiles(dir).Select(f => f.Replace('\\', '/')).Where(f => re.IsMatch(Path.GetFileName(f)))
            .OrderBy(f => int.TryParse(Regex.Match(Path.GetFileNameWithoutExtension(f), "\\d+$").Value, out int n) ? n : 0);
    }

    static AudioClip Import(string path, bool loop)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Not imported: " + path);
        var s = importer.defaultSampleSettings;
        bool change = !importer.forceToMono || importer.loadInBackground != loop;
        var load = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        float quality = loop ? .55f : .7f;
        if (s.loadType != load || s.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(s.quality - quality) > .01f) change = true;
        if (change)
        {
            importer.forceToMono = true; importer.loadInBackground = loop;
            s.loadType = load; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = quality; s.preloadAudioData = !loop;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new Exception("No clip at " + path);
    }

    static readonly (string word, int surface)[] Forced =
    {
        ("Rock", GameAudio.Stone), ("Stone", GameAudio.Stone), ("Cobble", GameAudio.Stone), ("Brick", GameAudio.Stone), ("Cliff", GameAudio.Stone),
        ("Wood", GameAudio.Wood), ("Plank", GameAudio.Wood), ("Floor", GameAudio.Wood), ("Bridge", GameAudio.Wood), ("Pier", GameAudio.Wood), ("Deck", GameAudio.Wood),
        ("Earth", GameAudio.Dirt), ("Dirt", GameAudio.Dirt), ("Soil", GameAudio.Dirt), ("Mud", GameAudio.Dirt), ("Sand", GameAudio.Dirt),
        ("Meadow", GameAudio.Grass), ("Lawn", GameAudio.Grass),
    };

    static GameAudioLibrary.TileSurface[] MeasureTiles()
    {
        var guids = new HashSet<string>();
        var tileArray = new Regex(@"m_TileAssetArray:(.*?)m_TileSpriteArray:", RegexOptions.Singleline);
        var guid = new Regex(@"guid: ([0-9a-f]{32})");
        foreach (var scene in Scenes)
        {
            string file = $"Assets/Scenes/{scene}.unity";
            if (!File.Exists(file)) continue;
            foreach (Match block in tileArray.Matches(File.ReadAllText(file)))
                foreach (Match g in guid.Matches(block.Groups[1].Value)) guids.Add(g.Groups[1].Value);
        }
        var textures = new Dictionary<string, Texture2D>();
        var result = new List<GameAudioLibrary.TileSurface>();
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(path)) continue;
            foreach (var tile in AssetDatabase.LoadAllAssetsAtPath(path).OfType<TileBase>())
            {
                int surface = Classify(tile, textures);
                if (surface >= 0) result.Add(new GameAudioLibrary.TileSurface { tile = tile, surface = surface });
            }
        }
        foreach (var t in textures.Values) UnityEngine.Object.DestroyImmediate(t);
        return result.OrderBy(t => t.tile.name).ToArray();
    }

    static int Classify(TileBase tile, Dictionary<string, Texture2D> textures)
    {
        foreach (var (word, surface) in Forced)
            if (tile.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return surface;
        var sprite = tile is Tile t ? t.sprite : new SerializedObject(tile).FindProperty("m_DefaultSprite")?.objectReferenceValue as Sprite;
        if (sprite == null || sprite.texture == null) return -1;
        string texPath = AssetDatabase.GetAssetPath(sprite.texture);
        if (!textures.TryGetValue(texPath, out var tex))
        {
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!File.Exists(texPath) || !tex.LoadImage(File.ReadAllBytes(texPath))) { UnityEngine.Object.DestroyImmediate(tex); tex = null; }
            textures[texPath] = tex;
        }
        if (tex == null) return -1;
        var r = sprite.rect;
        float sx = tex.width / (float)sprite.texture.width, sy = tex.height / (float)sprite.texture.height;
        int x0 = Mathf.FloorToInt(r.x * sx), y0 = Mathf.FloorToInt(r.y * sy), w = Mathf.Max(1, Mathf.FloorToInt(r.width * sx)), h = Mathf.Max(1, Mathf.FloorToInt(r.height * sy));
        int grass = 0, dirt = 0, stone = 0;
        var px = tex.GetPixels(x0, y0, Mathf.Min(w, tex.width - x0), Mathf.Min(h, tex.height - y0));
        foreach (var c in px)
        {
            if (c.a < .5f) continue;
            Color.RGBToHSV(c, out float hue, out float sat, out float val);
            if (sat < .16f || val < .08f) stone++;
            else if (hue >= .17f && hue <= .47f) grass++;
            else dirt++;
        }
        int total = grass + dirt + stone;
        if (total < 4) return -1;
        if (grass >= dirt && grass >= stone) return GameAudio.Grass;
        return dirt >= stone ? GameAudio.Dirt : GameAudio.Stone;
    }
}
