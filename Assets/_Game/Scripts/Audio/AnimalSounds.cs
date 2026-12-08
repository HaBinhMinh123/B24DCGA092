using System.Globalization;
using MineDemo.Hunting;
using UnityEngine;

namespace MineDemo.Audio
{
    [DisallowMultipleComponent]
    public sealed class AnimalSounds : MonoBehaviour
    {
        const float HearIdleWithin = 13, AlertEvery = 3;

        HuntableAnimal animal;
        float lastHealth, nextIdle, nextAlert;
        bool wasDead;
        HuntableAnimal.State lastState;

        public string Species { get; private set; }
        public int Hurts { get; private set; }
        public int Deaths { get; private set; }
        public int Idles { get; private set; }
        public int Alerts { get; private set; }
        public int Attacks { get; private set; }
        public int Casts { get; private set; }

        public static string SpeciesOf(string displayName)
        {
            if (string.IsNullOrEmpty(displayName)) return null;
            var name = displayName.Normalize(System.Text.NormalizationForm.FormC);
            var cmp = CultureInfo.InvariantCulture.CompareInfo;
            bool Has(string word) => cmp.IndexOf(name, word.Normalize(System.Text.NormalizationForm.FormC), CompareOptions.IgnoreCase) >= 0;
            if (Has("Thỏ") || Has("Rabbit")) return "Rabbit";
            if (Has("Gà") || Has("Chicken")) return "Chicken";
            if (Has("Chim") || Has("Bird")) return "Bird";
            if (Has("Hươu đực") || Has("Stag")) return "Stag";
            if (Has("Hươu") || Has("Deer") || Has("Fawn")) return "Deer";
            if (Has("Sói") || Has("Wolf")) return "Wolf";
            if (Has("Lợn") || Has("Heo") || Has("Boar")) return "Boar";
            if (Has("Gấu") || Has("Bear")) return "Bear";
            if (Has("xương") || Has("Skeleton") || Has("Bone")) return "Skeleton";
            return null;
        }

        void Start()
        {
            animal = GetComponent<HuntableAnimal>();
            Species = animal != null ? SpeciesOf(animal.DisplayName) : null;
            lastHealth = animal != null ? animal.Health : 0;
            wasDead = animal != null && animal.IsDead;
            lastState = animal != null ? animal.Current : HuntableAnimal.State.Idle;
            ScheduleIdle(true);
        }

        void ScheduleIdle(bool first)
        {
            bool big = Species == "Wolf" || Species == "Bear" || Species == "Stag";
            float min = Species == "Bird" ? 2.5f : big ? 6 : 4f, max = Species == "Bird" ? 7f : big ? 14 : 10f;
            nextIdle = Time.time + Random.Range(first ? 0 : min, max);
        }

        public void PlayIdle() { if (Say("Idle")) Idles++; }

        bool Say(string what)
        {
            if (Species == null) return false;
            string path = $"Animals/{Species}/{what}";
            return GameAudio.Has(path) && GameAudio.Play(path, transform.position);
        }

        void Update()
        {
            if (animal == null) return;
            float health = animal.Health;
            bool dead = animal.IsDead;
            if (dead && !wasDead)
            {
                GameAudio.Play("Player/HitFlesh", transform.position);
                Say("Death");
                Deaths++;
            }
            else if (!dead && health < lastHealth - .001f)
            {
                GameAudio.Play("Player/HitFlesh", transform.position);
                Say("Hurt");
                Hurts++;
            }
            lastHealth = health; wasDead = dead;

            var s = animal.Current;
            if (!dead && s != lastState)
            {
                if ((s == HuntableAnimal.State.Alert || s == HuntableAnimal.State.Flee) && Time.time >= nextAlert)
                { if (Say("Alert")) { Alerts++; nextAlert = Time.time + AlertEvery; } }
                else if (s == HuntableAnimal.State.Charge) { if (Say("Attack")) Attacks++; }
                else if (s == HuntableAnimal.State.Cast) { if (Say("Cast")) Casts++; }
            }
            lastState = s;

            if (Species == null || dead || Time.time < nextIdle) return;
            ScheduleIdle(false);
            bool calm = s == HuntableAnimal.State.Idle || s == HuntableAnimal.State.Graze || s == HuntableAnimal.State.Wander;
            if (calm && ((Vector2)(transform.position - GameAudio.ListenerPosition)).sqrMagnitude < HearIdleWithin * HearIdleWithin) PlayIdle();
        }
    }
}
