using System.Collections.Generic;
using System.Linq;
using MineDemo.Hunting;
using MineDemo.Player;
using MineDemo.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class ChapterOneForest : MonoBehaviour
    {
        public static ChapterOneForest Instance { get; private set; }
        public static event System.Action<string> Found;
        public static void Tell(string line) => Found?.Invoke(line);

        static readonly Vector2 TreeSpot = new Vector2(-188, 3.5f), HouseSpot = new Vector2(-221, -29), ReturnSpot = new Vector2(-166, -7.7f),
            EndSpot = new Vector2(-281.5f, 4.2f), WolfStretch = new Vector2(-216, -17);
        public static readonly Vector2 DogSpot = new Vector2(-180, -13);
        public StoryMark RouteMark { get; private set; }
        public StoryMark Cookbook { get; private set; }
        public StoryMark Rubbing { get; private set; }
        public HuntableAnimal Guard { get; private set; }
        public HuntableAnimal[] DogWolves { get; private set; } = new HuntableAnimal[0];
        public WhiteDog Dog { get; private set; }
        public Vector2 ReturnPoint { get; private set; }
        public Vector2 Yard { get; private set; }
        string[] wolfKeys = new string[0];
        bool wolvesPlaced;
        MonsterSchedule schedule;
        Transform player;
        float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "HuntScene" || Instance != null) return;
            var go = new GameObject("Chapter One Forest");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<ChapterOneForest>();
        }

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            MonsterSchedule.StayOut = null;
        }

        void Start()
        {
            var named = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Vector2 Spot(string name, Vector2 fallback)
            {
                var t = named.Where(x => x.name == name && ((Vector2)x.position).sqrMagnitude > 1).OrderBy(x => Vector2.Distance(x.position, fallback)).FirstOrDefault();
                return t != null ? (Vector2)t.position : fallback;
            }
            ReturnPoint = Spot("Return 600 m Portal", ReturnSpot);
            Vector2 tree = Spot("Ancient Tree", TreeSpot);
            Yard = Spot("Abandoned House", HouseSpot) + new Vector2(.6f, -4.2f);
            Vector2 end = Spot("Shrine", EndSpot);
            var move = FindAnyObjectByType<PlayerMovement>();
            player = move != null ? move.transform : null;
            var body = move != null ? move.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault() : null;
            RouteMark = StoryMark.Make(StoryMark.Kind.RouteMark, tree + new Vector2(0, -1.8f), transform, body);
            Cookbook = StoryMark.Make(StoryMark.Kind.Cookbook, Yard + new Vector2(-1.4f, .5f), transform, body);
            Rubbing = StoryMark.Make(StoryMark.Kind.Rubbing, end + new Vector2(3.2f, -2.6f), transform, body);
            schedule = FindAnyObjectByType<MonsterSchedule>();
            var monsters = schedule != null ? schedule.monsters.Where(m => m != null).ToArray() : new HuntableAnimal[0];
            Guard = monsters.Where(m => m.name.StartsWith("SkeletonWarrior") && Vector2.Distance(m.transform.position, Yard) < 14)
                .OrderBy(m => Vector2.Distance(m.transform.position, Yard)).FirstOrDefault();
            DogWolves = monsters.Where(m => m.name.StartsWith("Wolf")).OrderBy(m => Vector2.Distance(m.transform.position, WolfStretch)).Take(2).ToArray();
            wolfKeys = DogWolves.Select(w => w.SpawnKey).ToArray();
            MonsterSchedule.StayOut = m => m != null && (m == Guard && GuardWanted || WolvesWanted && DogWolves.Contains(m));
            Dogs();
            if ((GuardWanted || WolvesWanted) && schedule != null) schedule.Apply(true);
        }

        static GameSession Game => GameSession.Instance;
        public static bool GuardWanted => Game != null && Game.StoryMilestone == 8 && !Game.HasStoryFlag(ChapterOne.M8Guard);
        public static bool WolvesWanted => ChapterOne.DogOpen && !Game.HasStoryFlag(ChapterOne.DogWolves);

        void Dogs()
        {
            if (!ChapterOne.DogOpen) return;
            if (Dog == null) Dog = WhiteDog.Make(WhiteDog.Mode.Wounded, DogSpot, transform);
            if (wolvesPlaced || !WolvesWanted) return;
            wolvesPlaced = true;
            var round = new[] { new Vector2(-2.2f, 1f), new Vector2(2.3f, -.6f) };
            for (int i = 0; i < DogWolves.Length; i++)
                if (DogWolves[i] != null && !DogWolves[i].IsDead && !Game.HasStoryFlag(ChapterOne.DogWolfDown(wolfKeys[i]))) DogWolves[i].Relocate(DogSpot + round[i]);
            if (schedule != null) schedule.Apply(true);
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .25f;
            var g = Game;
            if (g == null) return;
            if (player == null) { var move = FindAnyObjectByType<PlayerMovement>(); if (move != null) player = move.transform; }
            if (player != null && g.StoryMilestone >= 5 && g.StoryMilestone <= 6 && !g.HasStoryFlag(ChapterOne.M6Return) &&
                Vector2.Distance(player.position, ReturnPoint) < 3.2f && ChapterOne.ReturnFound())
                Tell("Đã tìm thấy điểm về 600 m · lần sau có thể về làng ngay từ đây");
            if (GuardWanted && (Guard == null || Guard.IsDead) && ChapterOne.GuardDown())
                Tell("Con xương canh cửa đã gục · vào sân lấy cuốn sổ cũ");
            if (!ChapterOne.DogOpen) return;
            if (Dog == null || !wolvesPlaced) Dogs();
            if (player != null && !g.HasStoryFlag(ChapterOne.DogFound) && Vector2.Distance(player.position, DogSpot) < 8f && ChapterOne.DogSeen())
                Tell("Có tiếng kêu... Hai con sói đang vây một con chó! (tùy chọn: hạ cả hai để cứu nó)");
            if (WolvesWanted)
            {
                bool changed = false;
                for (int i = 0; i < wolfKeys.Length; i++)
                    if ((DogWolves[i] == null || DogWolves[i].IsDead) && g.SetStoryFlag(ChapterOne.DogWolfDown(wolfKeys[i]))) changed = true;
                if (changed) SaveGame.Save();
                if (wolfKeys.All(k => g.HasStoryFlag(ChapterOne.DogWolfDown(k))) && ChapterOne.DogWolvesDown())
                    Tell("Hai con sói đã gục · lại gần băng chân cho chó [F]");
            }
        }
    }
}
