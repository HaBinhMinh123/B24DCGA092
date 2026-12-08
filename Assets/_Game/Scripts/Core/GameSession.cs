using System;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Mining;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.Progression
{
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private GameSessionConfiguration configuration;
        [SerializeField, Min(0)] private int currentCoins;
        public int CurrentCoins => currentCoins;
        public event Action CoinsChanged;
        internal bool CanCreditCoins(int amount) => amount >= 0 && currentCoins <= int.MaxValue - amount;
        internal void CreditCoins(int amount, bool notify = true)
        {
            if (!CanCreditCoins(amount)) throw new ArgumentOutOfRangeException(nameof(amount));
            currentCoins += amount;
            if (notify) NotifyCoinsChanged();
        }
        internal void NotifyCoinsChanged() => CoinsChanged?.Invoke();
        private readonly HashSet<string> processedRuns = new HashSet<string>(StringComparer.Ordinal);
        public static GameSession Instance { get; private set; }
        public GameSessionConfiguration Configuration => configuration;
        public ResourceStock Storage { get; private set; }
        public UpgradeProgress Upgrades { get; private set; }
        public CarriedInventory Inventory { get; private set; }
        public CharacterStatus Character { get; private set; }
        public WeaponWear Wear { get; private set; }
        public CharacterLevel Level { get; private set; }
        public MineDemo.Restaurant.RestaurantProgress Restaurant { get; } = new MineDemo.Restaurant.RestaurantProgress();
        public ResourceStock HomeChest { get; private set; }
        public ResourceStock Pantry { get; private set; }
        public bool HasSlept { get; private set; }
        public enum IslandLesson
        {
            None, Arrival, Movement, FollowGuide, HomeIntroduction, TakeSupplies, EquipGear, GoToHunt,
            ShootBow, Butcher, PickBerries, WeightAndTime, ReturnVillage,
            FollowToRestaurant, AddMenu, ServeDish, DiscardItem, PourBeer, FinishShift, StorePantry,
            GoHomeToSleep, Sleep, Complete
        }
        public bool TutorialIntroDone { get; set; }
        public bool TutorialMorningGreeting { get; set; }
        public bool TutorialFinishedFully { get; set; }
        public bool LevelLessonDone { get; set; }
        public bool MerchantGreeted { get; set; }
        public enum QuestLesson { None, Lead, OpenBoard, Accept, Done }
        public QuestLesson QuestLessonStep { get; set; }
        public List<string> ActiveQuests { get; } = new List<string>();
        public List<string> CompletedQuests { get; } = new List<string>();
        public event Action QuestsChanged;
        public void NotifyQuestsChanged() => QuestsChanged?.Invoke();
        public bool TutorialBlacksmithDone { get; set; }
        public List<Vector2Int> HuntExplored { get; } = new List<Vector2Int>();
        public Dictionary<string, int> HuntGone { get; } = new Dictionary<string, int>();
        public List<string> StoryItems { get; } = new List<string>();
        public List<string> StoryItemsSeen { get; } = new List<string>();
        public event Action StoryItemsChanged;
        public bool AddStoryItem(string id) { if (string.IsNullOrEmpty(id) || StoryItems.Contains(id)) return false; StoryItems.Add(id); StoryItemsChanged?.Invoke(); return true; }
        public void MarkStoryItemSeen(string id) { if (!StoryItems.Contains(id) || StoryItemsSeen.Contains(id)) return; StoryItemsSeen.Add(id); StoryItemsChanged?.Invoke(); }
        public static readonly string[] StarterRecipes = { "grilled_rabbit", "rabbit_skewer", "roast_chicken", "rabbit_mushroom_stew", "boar_steak" };
        public HashSet<string> KnownRecipes { get; } = new HashSet<string>(StarterRecipes, StringComparer.Ordinal);
        public event Action<string> RecipeLearned;
        public bool KnowsRecipe(string id) => !string.IsNullOrEmpty(id) && KnownRecipes.Contains(id);
        public bool LearnRecipe(string id) { if (string.IsNullOrEmpty(id) || !KnownRecipes.Add(id)) return false; RecipeLearned?.Invoke(id); return true; }
        public int StoryMilestone { get; set; } = 1;
        public HashSet<string> StoryFlags { get; } = new HashSet<string>(StringComparer.Ordinal);
        public Dictionary<string, int> StoryCounters { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public event Action StoryChanged;
        public bool HasStoryFlag(string flag) => !string.IsNullOrEmpty(flag) && StoryFlags.Contains(flag);
        public bool SetStoryFlag(string flag) { if (string.IsNullOrEmpty(flag) || !StoryFlags.Add(flag)) return false; StoryChanged?.Invoke(); return true; }
        public int StoryCount(string key) => key != null && StoryCounters.TryGetValue(key, out int n) ? n : 0;
        public void AddStoryCount(string key, int amount = 1) { if (string.IsNullOrEmpty(key) || amount == 0) return; StoryCounters[key] = StoryCount(key) + amount; StoryChanged?.Invoke(); }
        public void NotifyStoryChanged() => StoryChanged?.Invoke();
        public bool BoarDodgeDone { get; set; }
        public bool TutorialActive => TutorialStep != IslandLesson.None && TutorialStep != IslandLesson.Complete;
        private IslandLesson tutorialStep;
        public IslandLesson TutorialStep
        {
            get => tutorialStep;
            set
            {
                if (tutorialStep == value) return;
                tutorialStep = value;
                HubGuideChanged?.Invoke();
            }
        }
        public bool TutorialSuppliesSeeded { get; set; }
        public void RequestIslandTutorial()
        {
            if (TutorialStep != IslandLesson.None) return;
            TutorialStep = IslandLesson.Arrival;
            if (!TutorialSuppliesSeeded) { Inventory.StowWeapons(HomeChest); HomeChest.Add(ArrowItemId, TutorialArrows); TutorialSuppliesSeeded = true; }
            ArrowsGiven = true;
        }
        public const string ArrowItemId = "hunting_arrow";
        public const int TutorialArrows = 10;
        public bool ArrowsGiven { get; set; }
        internal void GiveArrowsToOldSave()
        {
            if (ArrowsGiven) return;
            ArrowsGiven = true;
            var arrow = configuration.FindResource(ArrowItemId); if (arrow == null) return;
            int put = Inventory.Add(arrow, TutorialArrows);
            if (put < TutorialArrows) HomeChest.Add(ArrowItemId, TutorialArrows - put);
        }
        public void MarkSlept() { if (HasSlept) return; HasSlept = true; HubGuideChanged?.Invoke(); }
        public bool HasVillageConversation { get; private set; }
        public bool HasReturnedFromShop { get; private set; }
        public event Action HubGuideChanged;
        public void MarkVillageConversation()
        {if(HasVillageConversation)return;HasVillageConversation=true;HubGuideChanged?.Invoke();}
        public int ProcessedRunCount => processedRuns.Count;
        public double HubElapsedSeconds { get; private set; }
        internal bool SetHubTimeForTesting(double seconds)
        {
            if(double.IsNaN(seconds)||double.IsInfinity(seconds))return false;
            HubElapsedSeconds=seconds;return true;
        }
        internal void AdvanceHubTime(double seconds)
        {
            if (seconds > 0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds)) HubElapsedSeconds += seconds;
        }
        public HubEntryMode HubEntry { get; private set; } = HubEntryMode.Default;

        public void SetHubEntry(HubEntryMode mode) => HubEntry = mode;
        public HubEntryMode ConsumeHubEntry()
        {
            var mode = HubEntry;
            HubEntry = HubEntryMode.Default;
            if(mode==HubEntryMode.FromShop&&!HasReturnedFromShop){HasReturnedFromShop=true;HubGuideChanged?.Invoke();}
            return mode;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureInstance();
        public static GameSession EnsureInstance()
        {
            if (Instance == null) new GameObject("GameSession").AddComponent<GameSession>();
            return Instance;
        }
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            if (configuration == null) configuration = Resources.Load<GameSessionConfiguration>("GameSessionConfiguration");
            if (configuration == null) throw new InvalidOperationException("Assign a GameSessionConfiguration or place it in a Resources folder.");
            configuration.Validate();
            Storage = new ResourceStock(configuration.Resources);
            Upgrades = new UpgradeProgress(this);
            Inventory = new CarriedInventory(this);
            Character = new CharacterStatus(configuration.CharacterName,configuration.MaxHealth,configuration.MaxStamina);
            Wear = new WeaponWear();
            Level = new CharacterLevel();
            Level.Changed += () => Character.SetMaxima(configuration.MaxHealth + Level.HealthBonus, configuration.MaxStamina + Level.EnergyBonus);
            HomeChest = new ResourceStock(configuration.Resources);
            Pantry = new ResourceStock(configuration.Resources);
            if (configuration.DemoData != null)
            {
                Storage.AddBatch(configuration.DemoData.GetInitialStock(configuration.Resources), notify: false);
                currentCoins = configuration.DemoData.StartingCoins;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        public bool TransferMineResult(string runId, MiningResultSnapshot snapshot)
        {
            if (string.IsNullOrEmpty(runId) || snapshot == null) return false;
            if (processedRuns.Contains(runId)) return true;
            if (!Inventory.CanCompleteMiningRun(runId,snapshot)) return false;
            Storage.AddBatch(snapshot.Items.Select(e => new KeyValuePair<string, int>(e.Id, e.Quantity)), notify: false);
            Inventory.CompleteMiningRun(snapshot);
            processedRuns.Add(runId);
            Storage.NotifyChanged();
            Inventory.NotifyChanged();
            HubGuideChanged?.Invoke();
            return true;
        }
        internal void RestoreProgress(int coins, bool slept, bool talked, bool returnedFromShop)
        {
            currentCoins = Math.Max(0, coins);
            HasSlept = slept; HasVillageConversation = talked; HasReturnedFromShop = returnedFromShop;
            NotifyCoinsChanged(); HubGuideChanged?.Invoke();
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
        public static void StartOver() { var old = Instance; if (old == null) return; Instance = null; Destroy(old.gameObject); }
        internal void SpendCoins(int amount)
        {
            if (amount < 0 || amount > currentCoins) throw new ArgumentOutOfRangeException(nameof(amount));
            currentCoins -= amount;
        }
    }
}
