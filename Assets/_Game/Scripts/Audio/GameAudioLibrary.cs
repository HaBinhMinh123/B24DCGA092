using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MineDemo.Audio
{
    public sealed class GameAudioLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Layer
        {
            public AudioClip[] clips;
            [Tooltip("-1 = always; else only for this footstep surface (0 grass, 1 dirt, 2 stone, 3 wood).")]
            public int surface = -1;
            public float volumeDb;
        }

        [Serializable]
        public sealed class Event
        {
            public string path;
            public string bus;
            public float volumeDb;
            [Tooltip("Random pitch, +- semitones.")]
            public float pitchSemitones;
            public bool spatial, loop;
            public float maxDistance = 15;
            public Layer[] layers;
        }

        [Serializable]
        public struct TileSurface
        {
            public TileBase tile;
            public int surface;
        }

        public Event[] events = Array.Empty<Event>();
        public TileSurface[] tileSurfaces = Array.Empty<TileSurface>();

        private Dictionary<string, Event> byPath;
        private Dictionary<TileBase, int> bySurface;

        public Event Find(string path)
        {
            if (byPath == null)
            {
                byPath = new Dictionary<string, Event>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in events) if (e != null && !string.IsNullOrEmpty(e.path)) byPath[e.path] = e;
            }
            return path != null && byPath.TryGetValue(path, out var found) ? found : null;
        }

        public bool TrySurface(TileBase tile, out int surface)
        {
            if (bySurface == null)
            {
                bySurface = new Dictionary<TileBase, int>();
                foreach (var t in tileSurfaces) if (t.tile != null) bySurface[t.tile] = t.surface;
            }
            surface = -1;
            return tile != null && bySurface.TryGetValue(tile, out surface);
        }

        private void OnValidate() { byPath = null; bySurface = null; }
    }
}
