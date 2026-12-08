using System.Linq;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class MonsterSchedule : MonoBehaviour
    {
        public HuntableAnimal[] monsters = System.Array.Empty<HuntableAnimal>();
        [Range(0, 24)] public float appearHour = 15;
        [Range(0, 24)] public float leaveHour = 5.5f;
        [Min(0)] public float leaveDistance = 12;
        [Tooltip("Wolves out all day: one per 100 m stretch that has wolves (the rest only from appearHour).")]
        public bool oneWolfPerStretchByDay = true;
        [Min(.01f)] public float unitsPerMeter = .28f;
        private readonly System.Collections.Generic.HashSet<HuntableAnimal> daytime = new System.Collections.Generic.HashSet<HuntableAnimal>();
        public bool RoamsByDay(HuntableAnimal m) => m != null && (daytime.Contains(m) || StayOut != null && StayOut(m));
        public static System.Func<HuntableAnimal, bool> StayOut;
        public int DaytimeCount => daytime.Count;

        private HubTimeOfDay clock;
        private Transform player;
        private float nextCheck;

        public bool MonsterTime { get; private set; }
        public int Out { get; private set; }
        public static bool IsMonsterHour(float hour, float appear = 15, float leave = 5.5f) => hour >= appear || hour < leave;

        private void Start()
        {
            if (oneWolfPerStretchByDay)
                foreach (var stretch in monsters.Where(m => m != null && m.name.StartsWith("Wolf"))
                             .GroupBy(m => Mathf.FloorToInt(-m.transform.position.x / unitsPerMeter / 100)))
                    daytime.Add(stretch.OrderBy(m => m.name, System.StringComparer.Ordinal).First());
            Apply(true);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .5f;
            Apply(false);
        }

        public void Apply(bool immediate)
        {
            if (clock == null) clock = FindAnyObjectByType<HubTimeOfDay>();
            if (player == null) { var p = FindAnyObjectByType<MineDemo.Player.PlayerMovement>(); if (p != null) player = p.transform; }
            float hour = clock != null ? clock.Hour : 12;
            MonsterTime = IsMonsterHour(hour, appearHour, leaveHour);
            Out = 0;
            foreach (var m in monsters)
            {
                if (m == null) continue;
                bool active = m.gameObject.activeSelf, roams = MonsterTime || RoamsByDay(m);
                if (roams && !active)
                {
                    m.gameObject.SetActive(true);
                    if (!immediate) HuntingVfx.Play(v => v.deathPuff, m.transform.position, HuntingVfx.OrderAt(m.transform.position, 3));
                }
                else if (!roams && active && !m.IsDead &&
                         (immediate || player == null || Vector2.Distance(player.position, m.transform.position) > leaveDistance))
                    m.gameObject.SetActive(false);
                if (m.gameObject.activeSelf && !m.IsDead) Out++;
            }
        }
    }
}
