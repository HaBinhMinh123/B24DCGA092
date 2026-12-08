using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MineDemo.Player;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.Progression
{
    public static class SaveGame
    {
        public const int Version = 1;
        static readonly string[] Playable = { "HubScene", "HomeScene", "HuntScene", "RestaurantScene" };

        [Serializable] public sealed class Amount { public string id; public int n; }
        [Serializable] public sealed class Slot { public int area, index, kind, quantity; public string id; }
        [Serializable] public sealed class Upgrade { public int kind, level; }
        [Serializable]
        public sealed class Data
        {
            public int version = Version;
            public string savedAt;
            public string scene;
            public float x, y;
            public int day;
            public int coins;
            public int restaurantLastDay;
            public double hubSeconds;
            public List<Amount> storage = new List<Amount>(), homeChest = new List<Amount>(), pantry = new List<Amount>(), wear = new List<Amount>();
            public List<Slot> slots = new List<Slot>();
            public int held;
            public List<Upgrade> upgrades = new List<Upgrade>();
            public float health, stamina;
            public int level, xp, unspent;
            public int[] points;
            public int tutorialStep;
            public bool introDone, suppliesSeeded, slept, talked, returnedFromShop;
            public bool levelLesson, merchantGreeted, blacksmithDone;
            public List<Vector2Int> explored = new List<Vector2Int>();
            public int questLesson;
            public List<string> activeQuests = new List<string>(), completedQuests = new List<string>();
            public List<string> storyItems = new List<string>(), storyItemsSeen = new List<string>();
            public List<Amount> huntGone = new List<Amount>();
            public List<string> knownRecipes = new List<string>(), storyFlags = new List<string>();
            public int storyMilestone;
            public List<Amount> storyCounters = new List<Amount>();
            public bool boarDodgeDone;
            public bool arrowsGiven;
        }

        public static bool Enabled
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                return args.Any(a => a.StartsWith("--save-path=")) || !args.Any(a => a.StartsWith("--") && a.EndsWith("-check"));
            }
        }

        public static string FilePath
        {
            get
            {
                var custom = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--save-path="));
                return custom != null ? custom.Substring(12).Trim('"') : Path.Combine(Application.persistentDataPath, "save1.json");
            }
        }

        public static bool IsPlayable(string scene) => Playable.Contains(scene);
        public static event Action Saved;

        public static Data Capture()
        {
            var game = GameSession.Instance;
            if (game == null) return null;
            var scene = SceneManager.GetActiveScene().name;
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            var clock = UnityEngine.Object.FindAnyObjectByType<HubTimeOfDay>();
            var data = new Data
            {
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                scene = scene,
                x = player != null ? player.transform.position.x : 0, y = player != null ? player.transform.position.y : 0,
                day = clock != null ? clock.Day : UnityEngine.Object.FindAnyObjectByType<HomeBed>() is HomeBed bed ? bed.Day : last != null ? last.day : 1,
                coins = game.CurrentCoins,
                restaurantLastDay = game.Restaurant.lastStartedDay,
                hubSeconds = game.HubElapsedSeconds,
                held = game.Inventory.HeldSlot,
                health = game.Character.Health, stamina = game.Character.Stamina,
                level = game.Level.Level, xp = game.Level.Xp, unspent = game.Level.UnspentPoints, points = game.Level.ExportPoints(),
                tutorialStep = (int)game.TutorialStep, introDone = game.TutorialIntroDone, suppliesSeeded = game.TutorialSuppliesSeeded,
                slept = game.HasSlept, talked = game.HasVillageConversation, returnedFromShop = game.HasReturnedFromShop,
                levelLesson = game.LevelLessonDone, merchantGreeted = game.MerchantGreeted, blacksmithDone = game.TutorialBlacksmithDone,
                arrowsGiven = game.ArrowsGiven,
                explored = new List<Vector2Int>(game.HuntExplored),
                questLesson = (int)game.QuestLessonStep, activeQuests = new List<string>(game.ActiveQuests), completedQuests = new List<string>(game.CompletedQuests),
                storyItems = new List<string>(game.StoryItems), storyItemsSeen = new List<string>(game.StoryItemsSeen),
            };
            List<Amount> Stock(ResourceStock s) => s.Snapshot().Where(kv => kv.Value > 0).Select(kv => new Amount { id = kv.Key, n = kv.Value }).ToList();
            data.storage = Stock(game.Storage); data.homeChest = Stock(game.HomeChest); data.pantry = Stock(game.Pantry);
            data.wear = game.Wear.ExportUsed().Select(kv => new Amount { id = kv.Key, n = kv.Value }).ToList();
            data.slots = game.Inventory.ExportSlots().Select(s => new Slot { area = (int)s.area, index = s.index, id = s.id, kind = s.kind, quantity = s.quantity }).ToList();
            data.huntGone = game.HuntGone.Select(kv => new Amount { id = kv.Key, n = kv.Value }).ToList();
            data.knownRecipes = game.KnownRecipes.OrderBy(id => id, StringComparer.Ordinal).ToList();
            data.storyFlags = game.StoryFlags.OrderBy(id => id, StringComparer.Ordinal).ToList();
            data.storyMilestone = game.StoryMilestone;
            data.storyCounters = game.StoryCounters.Select(kv => new Amount { id = kv.Key, n = kv.Value }).ToList();
            data.boarDodgeDone = game.BoarDodgeDone;
            data.upgrades = game.Upgrades.ExportLevels().Select(kv => new Upgrade { kind = (int)kv.Key, level = kv.Value }).ToList();
            return data;
        }

        static Data last;
        public static bool Save()
        {
            if (!Enabled || !IsPlayable(SceneManager.GetActiveScene().name) || SceneTransition.IsLoading) return false;
            var data = Capture();
            if (data == null) return false;
            try
            {
                string path = FilePath, temp = path + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                last = data;
                Saved?.Invoke();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); return false; }
        }

        public static bool TryRead(out Data data)
        {
            data = null;
            if (!Enabled) return false;
            try
            {
                if (!File.Exists(FilePath)) return false;
                data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (data == null || data.version != Version || !IsPlayable(data.scene)) { data = null; return false; }
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Save unreadable: " + e.Message); data = null; return false; }
        }

        public static string Summary(Data data)
        {
            string place = data.scene == "HomeScene" ? "Nhà" : data.scene == "HuntScene" ? "Bìa rừng" : data.scene == "RestaurantScene" ? "Nhà hàng" : "Làng";
            return $"Ngày {Mathf.Max(1, data.day)} · {place} · {data.coins:N0} vàng";
        }

        public static void Delete() { try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { } }

        public static void Apply(Data data)
        {
            var game = GameSession.EnsureInstance();
            void Fill(ResourceStock stock, List<Amount> saved)
            {
                stock.Clear();
                var valid = (saved ?? new List<Amount>()).Where(a => a.n > 0 && game.Configuration.FindResource(a.id) != null).Select(a => new KeyValuePair<string, int>(a.id, a.n)).ToList();
                if (valid.Count > 0) stock.AddBatch(valid, notify: false);
                stock.NotifyChanged();
            }
            Fill(game.Storage, data.storage); Fill(game.HomeChest, data.homeChest); Fill(game.Pantry, data.pantry);
            foreach (var u in data.upgrades ?? new List<Upgrade>()) game.Upgrades.RestoreLevel((UpgradeKind)u.kind, u.level);
            game.Upgrades.NotifyRestored();
            game.Inventory.RestoreSlots((data.slots ?? new List<Slot>()).Select(s => new CarriedInventory.SavedSlot { area = (SlotArea)s.area, index = s.index, id = s.id, kind = s.kind, quantity = s.quantity }), data.held);
            game.Wear.RestoreUsed((data.wear ?? new List<Amount>()).Select(a => new KeyValuePair<string, int>(a.id, a.n)));
            game.Level.Restore(data.level, data.xp, data.unspent, data.points);
            game.Character.SetHealth(data.health); game.Character.SetStamina(data.stamina);
            game.SetHubTimeForTesting(data.hubSeconds);
            game.TutorialSuppliesSeeded = data.suppliesSeeded || data.tutorialStep != 0;
            game.TutorialIntroDone = data.introDone;
            game.LevelLessonDone = data.levelLesson; game.MerchantGreeted = data.merchantGreeted; game.TutorialBlacksmithDone = data.blacksmithDone;
            game.HuntExplored.Clear(); if (data.explored != null) game.HuntExplored.AddRange(data.explored);
            game.HuntGone.Clear(); foreach (var g in data.huntGone ?? new List<Amount>()) if (!string.IsNullOrEmpty(g.id)) game.HuntGone[g.id] = g.n;
            game.KnownRecipes.Clear(); game.KnownRecipes.UnionWith(GameSession.StarterRecipes);
            if (data.knownRecipes != null) game.KnownRecipes.UnionWith(data.knownRecipes.Where(id => !string.IsNullOrEmpty(id)));
            game.StoryFlags.Clear(); if (data.storyFlags != null) game.StoryFlags.UnionWith(data.storyFlags.Where(f => !string.IsNullOrEmpty(f)));
            game.StoryMilestone = Math.Max(1, data.storyMilestone);
            game.StoryCounters.Clear(); foreach (var c in data.storyCounters ?? new List<Amount>()) if (!string.IsNullOrEmpty(c.id)) game.StoryCounters[c.id] = c.n;
            game.BoarDodgeDone = data.boarDodgeDone;
            game.QuestLessonStep = (GameSession.QuestLesson)data.questLesson;
            game.ActiveQuests.Clear(); if (data.activeQuests != null) game.ActiveQuests.AddRange(data.activeQuests);
            game.CompletedQuests.Clear(); if (data.completedQuests != null) game.CompletedQuests.AddRange(data.completedQuests);
            game.StoryItems.Clear(); if (data.storyItems != null) game.StoryItems.AddRange(data.storyItems);
            game.StoryItemsSeen.Clear(); if (data.storyItemsSeen != null) game.StoryItemsSeen.AddRange(data.storyItemsSeen);
            game.TutorialStep = (GameSession.IslandLesson)data.tutorialStep;
            game.RestoreProgress(data.coins, data.slept, data.talked, data.returnedFromShop);
            game.Restaurant.lastStartedDay = Math.Max(0,Math.Min(data.restaurantLastDay,Math.Max(1,data.day)));
            game.ArrowsGiven = data.arrowsGiven;
            if (data.tutorialStep != 0) game.GiveArrowsToOldSave();
            last = data;
        }

        public static bool Continue(Data data, Action<bool> finished = null)
        {
            if (data == null) return false;
            Apply(data);
            Runner.Instance.PlaceAfterLoad(data.scene, new Vector2(data.x, data.y));
            if (SceneTransition.TryLoad(data.scene, finished)) return true;
            Runner.Instance.CancelPlacement();
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Enabled) Runner.Ensure(); }

        public sealed class Runner : MonoBehaviour
        {
            public static Runner Instance => Ensure();
            static Runner instance;
            public static Runner Ensure()
            {
                if (instance == null) { var go = new GameObject("Save Game"); DontDestroyOnLoad(go); instance = go.AddComponent<Runner>(); }
                return instance;
            }
            string placeScene; Vector2 placeAt; bool placing;
            string previousScene;

            void OnEnable() => SceneManager.sceneLoaded += OnLoaded;
            void OnDisable() => SceneManager.sceneLoaded -= OnLoaded;

            internal void PlaceAfterLoad(string scene, Vector2 at) { placeScene = scene; placeAt = at; placing = true; }
            internal void CancelPlacement() => placing = false;

            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                bool fromHunt = previousScene == "HuntScene" && scene.name == "HubScene";
                previousScene = scene.name;
                if (!IsPlayable(scene.name)) return;
                StartCoroutine(AfterLoad(scene.name, fromHunt));
            }

            IEnumerator AfterLoad(string scene, bool fromHunt)
            {
                while (SceneTransition.IsLoading) yield return null;
                yield return null; yield return null;
                if (placing && scene == placeScene)
                {
                    placing = false;
                    var player = FindAnyObjectByType<PlayerMovement>();
                    if (player != null)
                    {
                        player.transform.position = placeAt;
                        var body = player.GetComponent<Rigidbody2D>();
                        if (body != null) { body.position = placeAt; body.linearVelocity = Vector2.zero; }
                        foreach (var cam in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) cam.Snap();
                    }
                    Continued = true;
                }
                if (fromHunt) Save();
            }

            public static bool Continued { get; private set; }
        }
    }
}
