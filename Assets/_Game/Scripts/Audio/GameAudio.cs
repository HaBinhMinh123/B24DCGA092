using System.Collections.Generic;
using MineDemo.Hunting;
using MineDemo.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.Audio
{
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        public const int Grass = 0, Dirt = 1, Stone = 2, Wood = 3;
        const int PoolSize = 20;
        const float AmbienceFade = 1.6f;

        static GameAudio instance;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        GameAudioLibrary library;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<AudioSource, float> started = new Dictionary<AudioSource, float>();
        readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();
        readonly List<(AudioSource source, float target)> ambience = new List<(AudioSource, float)>();
        readonly List<AudioSource> fadingOut = new List<AudioSource>();
        float ambienceStarted, nextScan;
        AudioListener listener;

        public static GameAudioLibrary Library => Ensure() != null ? instance.library : null;
        public static string Ambience { get; private set; }
        public static bool AmbiencePlaying => instance != null && instance.ambience.Exists(a => a.source != null && a.source.isPlaying);
        public static int PlayCount(string path) => counts.TryGetValue(path, out int n) ? n : 0;
        public static string LastPlayed { get; private set; }
        public static int LastSurface { get; private set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => Ensure();

        public static GameAudio Ensure()
        {
            if (instance != null) return instance;
            if (!Application.isPlaying) return null;
            var go = new GameObject("Game Audio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameAudio>();
            return instance;
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            library = Resources.Load<GameAudioLibrary>("GameAudioLibrary");
            if (library == null) Debug.LogWarning("[Audio] Resources/GameAudioLibrary missing: run GameAudioSetup.Run.");
            for (int i = 0; i < PoolSize; i++)
            {
                var s = new GameObject("Voice " + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1;
                pool.Add(s);
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            gameObject.AddComponent<WaterSound>();
        }

        void OnDestroy() { if (instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; instance = null; } }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            listener = null; nextScan = 0;
            coinsQuietUntil = Time.unscaledTime + CoinsQuiet;
            SetAmbience(AmbienceFor(scene.name));
        }

        public static string AmbienceFor(string scene) =>
            scene == "HubScene" ? "Ambience/Hub" : scene == "HuntScene" ? "Ambience/Hunt" : scene == "RestaurantScene" ? "Ambience/Restaurant" : scene == "HomeScene" ? "Ambience/Home" : null;

        public static Vector3 ListenerPosition
        {
            get
            {
                if (instance == null) return Vector3.zero;
                if (instance.listener == null) instance.listener = FindAnyObjectByType<AudioListener>();
                return instance.listener != null ? instance.listener.transform.position : Vector3.zero;
            }
        }

        public static bool Has(string path) { var self = Ensure(); return self != null && self.library != null && self.library.Find(path) != null; }

        public static bool Play(string path, Vector3? at = null, int surface = -1, float volumeScale = 1)
        {
            var self = Ensure();
            if (self == null || self.library == null) return false;
            var e = self.library.Find(path);
            if (e == null) { Debug.LogWarning("[Audio] no event " + path); return false; }
            bool any = false;
            for (int i = 0; i < e.layers.Length; i++)
            {
                var layer = e.layers[i];
                if (layer.clips == null || layer.clips.Length == 0) continue;
                if (layer.surface >= 0 && layer.surface != surface) continue;
                var source = self.Voice();
                source.clip = self.Pick(path + "#" + i, layer.clips);
                source.volume = Mathf.Clamp01(DbToLinear(e.volumeDb + layer.volumeDb) * volumeScale);
                source.pitch = Mathf.Pow(2, Random.Range(-e.pitchSemitones, e.pitchSemitones) / 12f);
                source.loop = false;
                if (e.spatial && at.HasValue)
                {
                    var p = at.Value; p.z = ListenerPosition.z;
                    source.transform.position = p; source.spatialBlend = 1; source.maxDistance = Mathf.Max(2, e.maxDistance);
                }
                else { source.transform.localPosition = Vector3.zero; source.spatialBlend = 0; }
                source.Play();
                self.started[source] = Time.unscaledTime;
                any = true;
            }
            if (any) { counts[path] = PlayCount(path) + 1; LastPlayed = path; if (surface >= 0) LastSurface = surface; }
            return any;
        }

        AudioClip Pick(string key, AudioClip[] clips)
        {
            int n = clips.Length, last = lastTake.TryGetValue(key, out int l) ? l : -1;
            int i = Random.Range(0, n);
            if (n > 1 && i == last) i = (i + 1 + Random.Range(0, n - 1)) % n;
            lastTake[key] = i;
            return clips[i];
        }

        AudioSource Voice()
        {
            AudioSource oldest = pool[0];
            foreach (var s in pool)
            {
                if (!s.isPlaying) return s;
                if (started.TryGetValue(s, out float t) && (!started.TryGetValue(oldest, out float o) || t < o)) oldest = s;
            }
            oldest.Stop();
            return oldest;
        }

        static float DbToLinear(float db) => Mathf.Pow(10, db / 20);

        public static void SetAmbience(string path, bool fromStart = false)
        {
            var self = Ensure();
            if (self == null || path == Ambience) return;
            Ambience = path;
            foreach (var a in self.ambience) if (a.source != null) self.fadingOut.Add(a.source);
            self.ambience.Clear();
            var e = path != null && self.library != null ? self.library.Find(path) : null;
            if (e == null) return;
            foreach (var layer in e.layers)
            {
                if (layer.clips == null || layer.clips.Length == 0 || layer.clips[0] == null) continue;
                var s = self.gameObject.AddComponent<AudioSource>();
                s.clip = layer.clips[0]; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; s.priority = 32;
                s.time = fromStart ? 0 : Random.Range(0, layer.clips[0].length * .8f);
                s.Play();
                self.ambience.Add((s, Mathf.Clamp01(DbToLinear(e.volumeDb + layer.volumeDb))));
            }
            self.ambienceStarted = Time.unscaledTime;
        }

        void Update()
        {
            float k = Mathf.Clamp01((Time.unscaledTime - ambienceStarted) / AmbienceFade);
            foreach (var a in ambience) if (a.source != null) a.source.volume = a.target * k;
            for (int i = fadingOut.Count - 1; i >= 0; i--)
            {
                var s = fadingOut[i];
                if (s == null) { fadingOut.RemoveAt(i); continue; }
                s.volume -= Time.unscaledDeltaTime / AmbienceFade * .5f;
                if (s.volume <= 0) { Destroy(s); fadingOut.RemoveAt(i); }
            }
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 1; AttachObservers(); if (huntReport == null) huntReport = FindAnyObjectByType<MineDemo.UI.HuntReturnReport>(FindObjectsInactive.Include); if (restaurantHud == null) restaurantHud = FindAnyObjectByType<MineDemo.Restaurant.RestaurantHUD>(); }
            Celebrations();
        }

        const float CoinsQuiet = 2.5f;
        int seenCoins = -1, seenOpenings;
        float coinsQuietUntil;
        object coinSession;
        bool huntReportShown, shiftReportShown;
        MineDemo.UI.HuntReturnReport huntReport;
        MineDemo.Restaurant.RestaurantHUD restaurantHud;
        void Celebrations()
        {
            var game = MineDemo.Progression.GameSession.Instance;
            if (game != null)
            {
                int coins = game.CurrentCoins;
                if (!ReferenceEquals(game, coinSession)) { coinSession = game; seenCoins = -1; coinsQuietUntil = Time.unscaledTime + CoinsQuiet; }
                bool quiet = Time.unscaledTime < coinsQuietUntil || MineDemo.World.SceneTransition.IsLoading
                             || SceneManager.GetActiveScene().name == "MainMenuScene";
                if (seenCoins >= 0 && coins > seenCoins && !quiet) Play("Ui/Coins");
                seenCoins = coins;
            }
            bool hunt = huntReport != null && huntReport.Showing;
            if (hunt && !huntReportShown) Play("Ui/Celebrate");
            huntReportShown = hunt;
            bool shift = restaurantHud != null && restaurantHud.SummaryOpen;
            if (shift && !shiftReportShown) Play("Ui/Celebrate");
            shiftReportShown = shift;
            int openings = restaurantHud != null ? restaurantHud.OpeningsPlayed : 0;
            if (openings > seenOpenings) Play("Ui/RestaurantOpen");
            seenOpenings = openings;
        }

        static void AttachObservers()
        {
            foreach (var m in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
                if (!m.TryGetComponent<PlayerSounds>(out _)) m.gameObject.AddComponent<PlayerSounds>();
            foreach (var a in FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None))
                if (!a.TryGetComponent<AnimalSounds>(out _)) a.gameObject.AddComponent<AnimalSounds>();
        }

        public static void AttachNow() { if (Ensure() != null) AttachObservers(); }
    }
}
