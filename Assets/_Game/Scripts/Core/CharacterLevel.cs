using System;
using UnityEngine;

namespace MineDemo.Progression
{

    public sealed class CharacterLevel
    {
        public enum Attribute { Vitality, Endurance, Strength, Defense, Capacity }
        public const int MaxLevel = 99;
        public const float HealthPerVitality = 10, EnergyPerEndurance = 10, DamagePerStrength = .08f, DefensePerPoint = .03f, CarryPerCapacity = 4;
        public static readonly string[] Names = { "Thể chất (VIT)", "Thể lực (END)", "Sức mạnh (STR)", "Phòng thủ (DEF)", "Sức mang (CAP)" };
        public const int XpButcher = 5, XpHarvest = 3, XpForage = 2, XpServe = 8;
        public static int XpForKill(float maxHealth) => 10 + Mathf.RoundToInt(maxHealth * .5f);

        private readonly int[] points = new int[5];
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int UnspentPoints { get; private set; }
        public int XpToNext => EarlyGameRules.XpToNext(Level);
        public int Points(Attribute a) => points[(int)a];
        public event Action Changed;
        public event Action<int> LeveledUp;

        public float HealthBonus => Points(Attribute.Vitality) * HealthPerVitality;
        public float EnergyBonus => Points(Attribute.Endurance) * EnergyPerEndurance;
        public float DamageMultiplier => 1 + Points(Attribute.Strength) * DamagePerStrength;
        public float DefenseReduction => Mathf.Min(.6f, Points(Attribute.Defense) * DefensePerPoint);
        public float CarryBonus => Points(Attribute.Capacity) * CarryPerCapacity;

        internal int[] ExportPoints() => (int[])points.Clone();
        internal void Restore(int level, int xp, int unspent, int[] saved)
        {
            Level = Mathf.Clamp(level, 1, MaxLevel); Xp = Mathf.Max(0, xp); UnspentPoints = Mathf.Max(0, unspent);
            for (int i = 0; i < points.Length; i++) points[i] = saved != null && i < saved.Length ? Mathf.Max(0, saved[i]) : 0;
            Changed?.Invoke();
        }

        public int AddXp(int amount)
        {
            if (amount <= 0 || Level >= MaxLevel) return 0;
            Xp += amount; int gained = 0;
            while (Level < MaxLevel && Xp >= XpToNext) { Xp -= XpToNext; Level++; UnspentPoints++; gained++; }
            if (Level >= MaxLevel) Xp = 0;
            Changed?.Invoke();
            if (gained > 0) LeveledUp?.Invoke(Level);
            return gained;
        }

        public bool Spend(Attribute attribute)
        {
            if (UnspentPoints <= 0) return false;
            UnspentPoints--; points[(int)attribute]++;
            Changed?.Invoke();
            return true;
        }

        public static void Award(int amount) { var game = GameSession.Instance; if (game != null) game.Level.AddXp(amount); }
    }
}
