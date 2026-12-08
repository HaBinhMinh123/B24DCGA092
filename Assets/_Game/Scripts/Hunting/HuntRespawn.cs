using System.Collections.Generic;
using System.Linq;
using MineDemo.Progression;
using MineDemo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.Hunting
{
    public static class HuntRespawn
    {
        public const string Scene = "HuntScene";
        static string previous;

        public static int DaysAway(HuntableAnimal animal) => animal != null && animal.IsBear ? 2 : 1;
        public static string Key(string name, Vector3 placed) => $"{name}@{Mathf.RoundToInt(placed.x * 10)},{Mathf.RoundToInt(placed.y * 10)}";
        public static int Today { get { var clock = Object.FindAnyObjectByType<HubTimeOfDay>(); return clock != null ? clock.Day : 1; } }
        public static bool Gone(string key, int day) { var game = GameSession.Instance; return game != null && key != null && game.HuntGone.TryGetValue(key, out int back) && back > day; }
        public static float LastSkipTo { get; private set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() { previous = null; LastSkipTo = -1; SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            bool fromHunt = previous == Scene && scene.name != Scene;
            previous = scene.name;
            if (scene.name == Scene) LeaveOutTheDead(scene);
            else if (fromHunt) SkipAfterHunt();
        }

        public static void Killed(HuntableAnimal animal)
        {
            var game = GameSession.Instance;
            if (game == null || animal == null || animal.gameObject.scene.name != Scene || string.IsNullOrEmpty(animal.SpawnKey)) return;
            game.HuntGone[animal.SpawnKey] = Today + DaysAway(animal);
        }

        public static int LeaveOutTheDead(Scene scene)
        {
            var game = GameSession.Instance;
            if (game == null) return 0;
            int today = Today;
            foreach (var key in game.HuntGone.Where(kv => kv.Value <= today).Select(kv => kv.Key).ToList()) game.HuntGone.Remove(key);
            if (game.HuntGone.Count == 0) return 0;
            var removed = new HashSet<HuntableAnimal>();
            foreach (var animal in Object.FindObjectsByType<HuntableAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (animal.gameObject.scene == scene && Gone(Key(animal.name, animal.transform.position), today))
                {
                    removed.Add(animal);
                    animal.gameObject.SetActive(false);
                    Object.Destroy(animal.gameObject);
                }
            if (removed.Count > 0)
                foreach (var schedule in Object.FindObjectsByType<MonsterSchedule>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    schedule.monsters = schedule.monsters.Where(m => m != null && !removed.Contains(m)).ToArray();
            return removed.Count;
        }

        static void SkipAfterHunt()
        {
            var clock = Object.FindAnyObjectByType<HubTimeOfDay>();
            if (clock == null) return;
            float stop = MineDemo.UI.TimeSkipUI.NextStop(clock.Hour);
            if (stop > 0 && MineDemo.UI.TimeSkipUI.MoveClockTo(stop)) LastSkipTo = stop;
        }
    }
}
