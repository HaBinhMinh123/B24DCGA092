using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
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
        const float AmbienceFade = 1.6f;

        static GameAudio instance;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static readonly Dictionary<string, EventDescription> events = new Dictionary<string, EventDescription>();
        GameAudioLibrary library;
        EventInstance ambience;
        readonly List<EventInstance> fadingOut = new List<EventInstance>();
        readonly List<float> fadingVolume = new List<float>();
        float ambienceStarted, nextScan, masterVolume = -1;
        AudioListener listener;

        public static GameAudioLibrary Library => Ensure() != null ? instance.library : null;
        public static string Ambience { get; private set; }
        public static bool AmbiencePlaying => instance != null && IsPlaying(instance.ambience);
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
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            gameObject.AddComponent<WaterSound>();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Stop(ambience);
            foreach (var e in fadingOut) Stop(e);
            instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            listener = null; nextScan = 0;
            coinsQuietUntil = Time.unscaledTime + CoinsQuiet;
            SetAmbience(AmbienceFor(scene.name));
        }

        public static string AmbienceFor(string scene) =>
            scene == "MainMenuScene" ? "Ambience/MainMenu" : scene == "HubScene" ? "Ambience/Hub" : scene == "HuntScene" ? "Ambience/Hunt" : scene == "RestaurantScene" ? "Ambience/Restaurant" : scene == "HomeScene" ? "Ambience/Home" : null;

        public static Vector3 ListenerPosition
        {
            get
            {
                if (instance == null) return Vector3.zero;
                if (instance.listener == null) instance.listener = FindAnyObjectByType<AudioListener>();
                return instance.listener != null ? instance.listener.transform.position : Vector3.zero;
            }
        }

        public static bool Find(string path, out EventDescription description)
        {
            description = default;
            if (string.IsNullOrEmpty(path) || !Application.isPlaying) return false;
            if (events.TryGetValue(path, out description) && description.isValid()) return true;
            if (RuntimeManager.StudioSystem.getEvent("event:/" + path, out description) != FMOD.RESULT.OK) return false;
            events[path] = description;
            return true;
        }

        public static bool Has(string path) => Ensure() != null && Find(path, out _);

        public static bool IsPlaying(EventInstance e)
        {
            if (!e.isValid()) return false;
            e.getPlaybackState(out PLAYBACK_STATE state);
            return state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING;
        }

        public static void Stop(EventInstance e)
        {
            if (!e.isValid()) return;
            e.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            e.release();
        }

        public static void PlaceAt(EventInstance e, Vector3 position)
        {
            position.z = ListenerPosition.z;
            e.set3DAttributes(position.To3DAttributes());
        }

        public static bool Play(string path, Vector3? at = null, int surface = -1, float volumeScale = 1)
        {
            if (Ensure() == null) return false;
            if (!Find(path, out var description)) { Debug.LogWarning("[Audio] no event " + path); return false; }
            description.createInstance(out EventInstance e);
            if (surface >= 0) e.setParameterByName("Surface", surface);
            if (volumeScale != 1) e.setVolume(Mathf.Clamp01(volumeScale));
            description.is3D(out bool spatial);
            if (spatial) PlaceAt(e, at ?? ListenerPosition);
            e.start();
            e.release();
            counts[path] = PlayCount(path) + 1; LastPlayed = path; if (surface >= 0) LastSurface = surface;
            return true;
        }

        public static void SetAmbience(string path, bool fromStart = false)
        {
            var self = Ensure();
            if (self == null || path == Ambience) return;
            Ambience = path;
            if (self.ambience.isValid()) { self.fadingOut.Add(self.ambience); self.fadingVolume.Add(1); }
            self.ambience = default;
            if (!Find(path, out var description)) return;
            description.createInstance(out self.ambience);
            self.ambience.setVolume(0);
            if (!fromStart && description.getLength(out int length) == FMOD.RESULT.OK && length > 0)
                self.ambience.setTimelinePosition(Random.Range(0, (int)(length * .8f)));
            self.ambience.start();
            self.ambienceStarted = Time.unscaledTime;
        }

        void Update()
        {
            if (ambience.isValid()) ambience.setVolume(Mathf.Clamp01((Time.unscaledTime - ambienceStarted) / AmbienceFade));
            for (int i = fadingOut.Count - 1; i >= 0; i--)
            {
                fadingVolume[i] -= Time.unscaledDeltaTime / AmbienceFade * .5f;
                if (fadingVolume[i] <= 0 || !fadingOut[i].isValid()) { Stop(fadingOut[i]); fadingOut.RemoveAt(i); fadingVolume.RemoveAt(i); }
                else fadingOut[i].setVolume(fadingVolume[i]);
            }
            if (!Mathf.Approximately(masterVolume, AudioListener.volume))
            {
                masterVolume = AudioListener.volume;
                RuntimeManager.GetBus("bus:/").setVolume(masterVolume);
            }
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 1;
                AttachListener();
                AttachObservers();
                if (huntReport == null) huntReport = FindAnyObjectByType<MineDemo.UI.HuntReturnReport>(FindObjectsInactive.Include);
                if (restaurantHud == null) restaurantHud = FindAnyObjectByType<MineDemo.Restaurant.RestaurantHUD>();
            }
            Celebrations();
        }

        void AttachListener()
        {
            if (listener == null) listener = FindAnyObjectByType<AudioListener>();
            if (listener != null && !listener.TryGetComponent<StudioListener>(out _)) listener.gameObject.AddComponent<StudioListener>();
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
