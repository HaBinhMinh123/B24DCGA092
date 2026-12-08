using System.Collections.Generic;
using FMOD.Studio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.Audio
{
    [DisallowMultipleComponent]
    public sealed class WaterSound : MonoBehaviour
    {
        public const string Flow = "Ambience/WaterFlow", Still = "Ambience/WaterStill";
        const float Every = .1f, FadeIn = 1.2f, Glide = 30;

        sealed class Kind
        {
            public string path;
            public readonly List<Collider2D> shapes = new List<Collider2D>();
            public EventInstance voice;
            public float maxDistance;
            public Vector2 at, target;
            public float distance = float.PositiveInfinity;
            public bool placed;
        }

        static WaterSound instance;
        readonly List<Kind> kinds = new List<Kind>();
        float nextUpdate, started;

        public static WaterSound Instance => instance;
        public int Bodies { get { int n = 0; foreach (var k in kinds) n += k.shapes.Count; return n; } }
        public bool Playing(string path) { var k = Find(path); return k != null && GameAudio.IsPlaying(k.voice); }
        public float DistanceTo(string path) { var k = Find(path); return k != null ? k.distance : float.PositiveInfinity; }
        public Vector2 SoundAt(string path) { var k = Find(path); return k != null ? k.at : Vector2.zero; }

        public static string KindOf(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Contains("Plants") || name.Contains("Bank")) return null;
            if (name.Contains("River") || name.Contains("Stream")) return Flow;
            if (name.StartsWith("Pond") || name.Contains(" Pond") || name == "Sea" || name.Contains("Lake")) return Still;
            return null;
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start() => Scan();
        void OnDestroy() { if (instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Release(); instance = null; } }
        void Release() { foreach (var k in kinds) GameAudio.Stop(k.voice); kinds.Clear(); }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (mode == LoadSceneMode.Single) Scan(); }

        Kind Find(string path) => kinds.Find(k => k.path == path);

        void Scan()
        {
            Release();
            if (GameAudio.Ensure() == null) return;
            foreach (var c in FindObjectsByType<PolygonCollider2D>(FindObjectsSortMode.None))
            {
                string path = KindOf(c.name);
                if (path == null) continue;
                var k = Find(path);
                if (k == null)
                {
                    if (!GameAudio.Find(path, out var description)) continue;
                    description.getMinMaxDistance(out _, out float max);
                    description.createInstance(out EventInstance voice);
                    k = new Kind { path = path, voice = voice, maxDistance = Mathf.Max(2, max) };
                    kinds.Add(k);
                }
                k.shapes.Add(c);
            }
            started = Time.unscaledTime; nextUpdate = 0;
        }

        void Update()
        {
            if (kinds.Count == 0) return;
            Vector3 listener = GameAudio.ListenerPosition;
            if (Time.unscaledTime >= nextUpdate)
            {
                nextUpdate = Time.unscaledTime + Every;
                foreach (var k in kinds)
                {
                    float best = float.PositiveInfinity;
                    foreach (var c in k.shapes)
                    {
                        if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                        Vector2 p = c.ClosestPoint(listener);
                        float d = ((Vector2)listener - p).sqrMagnitude;
                        if (d < best) { best = d; k.target = p; }
                    }
                    k.distance = Mathf.Sqrt(best);
                    if (!k.placed && !float.IsInfinity(best)) { k.at = k.target; k.placed = true; }
                }
            }
            float fade = Mathf.Clamp01((Time.unscaledTime - started) / FadeIn);
            foreach (var k in kinds)
            {
                k.at = Vector2.MoveTowards(k.at, k.target, Glide * Time.unscaledDeltaTime);
                bool heard = k.placed && k.distance < k.maxDistance + 2;
                if (!k.voice.isValid()) continue;
                GameAudio.PlaceAt(k.voice, k.at);
                k.voice.setVolume(fade);
                bool playing = GameAudio.IsPlaying(k.voice);
                if (heard && !playing) k.voice.start();
                else if (!heard && playing) k.voice.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            }
        }
    }
}
