using System.Collections.Generic;
using System.Linq;
using MineDemo.Mining;
using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Hunting
{
    public static class HuntTrip
    {
        public sealed class Report
        {
            public float seconds; public int metres, kills; public float kg;
            public string region, trophy; public Sprite trophyIcon;
            public List<(ResourceDefinition item, int count)> loot = new List<(ResourceDefinition, int)>();
        }

        private static bool running;
        private static float started, trophyHealth;
        private static readonly Dictionary<string, int> before = new Dictionary<string, int>();
        private static int kills, deepest;
        private static string region, trophy;
        private static Sprite trophyIcon;
        public static bool Running => running;
        public static Report Pending { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { running = false; Pending = null; before.Clear(); }

        public static void Begin()
        {
            var game = GameSession.EnsureInstance();
            running = true; started = Time.time; kills = 0; deepest = 0; region = null; trophy = null; trophyIcon = null; trophyHealth = 0; Pending = null;
            before.Clear();
            foreach (var r in game.Configuration.Resources) { int n = game.Inventory.GetQuantity(r.Id); if (n > 0) before[r.Id] = n; }
        }

        public static void Killed(HuntableAnimal animal, Sprite look)
        {
            if (!running || animal == null) return;
            kills++;
            if (animal.MaxHealth >= trophyHealth) { trophyHealth = animal.MaxHealth; trophy = animal.DisplayName; trophyIcon = look; }
        }

        public static void Reached(int metres, string stretch)
        {
            if (!running || metres <= deepest) return;
            deepest = metres; region = stretch;
        }

        public static void End()
        {
            if (!running) return;
            running = false;
            var game = GameSession.Instance;
            var report = new Report { seconds = Time.time - started, metres = deepest, kills = kills, region = string.IsNullOrEmpty(region) ? "Bìa rừng" : region, trophy = trophy, trophyIcon = trophyIcon };
            if (game != null)
                foreach (var r in game.Configuration.Resources)
                {
                    int gained = game.Inventory.GetQuantity(r.Id) - (before.TryGetValue(r.Id, out int n) ? n : 0);
                    if (gained <= 0) continue;
                    report.loot.Add((r, gained)); report.kg += gained * r.Weight;
                }
            report.loot = report.loot.OrderByDescending(l => l.count * Mathf.Max(.1f, l.item.Weight)).ToList();
            Pending = report;
        }

        public static Report Take() { var r = Pending; Pending = null; return r; }
    }
}
