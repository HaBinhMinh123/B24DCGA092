using System.Collections.Generic;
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
            public readonly List<(AudioSource source, float volume)> voices = new List<(AudioSource, float)>();
            public Vector2 at, target;
            public float distance = float.PositiveInfinity;
            public bool placed;
        }

        static WaterSound instance;
        readonly List<Kind> kinds = new List<Kind>();
        float nextUpdate, started;

        public static WaterSound Instance => instance;
        public int Bodies { get { int n = 0; foreach (var k in kinds) n += k.shapes.Count; return n; } }
        public bool Playing(string path) { var k = Find(path); return k != null && k.voices.Exists(v => v.source != null && v.source.isPlaying); }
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
        void OnDestroy() { if (instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; instance = null; } }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (mode == LoadSceneMode.Single) Scan(); }

        Kind Find(string path) => kinds.Find(k => k.path == path);

        void Scan()
        {
            foreach (var k in kinds) foreach (var v in k.voices) if (v.source != null) Destroy(v.source.gameObject);
            kinds.Clear();
            var library = GameAudio.Library;
            if (library == null) return;
            foreach (var c in FindObjectsByType<PolygonCollider2D>(FindObjectsSortMode.None))
            {
                string path = KindOf(c.name);
                if (path == null) continue;
                var k = Find(path);
                if (k == null)
                {
                    var e = library.Find(path);
                    if (e == null) continue;
                    k = new Kind { path = path };
                    foreach (var layer in e.layers)
                    {
                        if (layer.clips == null || layer.clips.Length == 0 || layer.clips[0] == null) continue;
                        var s = new GameObject(path.Substring(path.LastIndexOf('/') + 1) + " " + layer.clips[0].name).AddComponent<AudioSource>();
                        s.transform.SetParent(transform, false);
                        s.clip = layer.clips[0]; s.loop = true; s.playOnAwake = false; s.volume = 0; s.priority = 40;
                        s.spatialBlend = 1; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1; s.maxDistance = Mathf.Max(2, e.maxDistance);
                        s.time = Random.Range(0, s.clip.length * .9f);
                        k.voices.Add((s, Mathf.Clamp01(Mathf.Pow(10, (e.volumeDb + layer.volumeDb) / 20))));
                    }
                    if (k.voices.Count == 0) continue;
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
                bool heard = k.placed && k.distance < k.voices[0].source.maxDistance + 2;
                foreach (var (source, volume) in k.voices)
                {
                    if (source == null) continue;
                    source.transform.position = new Vector3(k.at.x, k.at.y, listener.z);
                    source.volume = volume * fade;
                    if (heard && !source.isPlaying) source.Play();
                    else if (!heard && source.isPlaying) source.Stop();
                }
            }
        }
    }
}
