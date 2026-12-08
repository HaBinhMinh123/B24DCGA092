using System;
using System.Collections.Generic;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Progression
{
    public sealed class WeaponWear
    {
        public const float CoinsPerPoint = .5f;
        private readonly Dictionary<string, int> used = new Dictionary<string, int>(StringComparer.Ordinal);
        public event Action Changed;

        public static bool Wears(ResourceDefinition weapon) => weapon != null && weapon.IsTool && weapon.MaxDurability > 0;
        public int Max(ResourceDefinition weapon)
        {
            if (!Wears(weapon)) return 0;
            var game = GameSession.Instance;
            var kind = weapon.Tool == HandTool.Bow ? UpgradeKind.Bow : weapon.Tool == HandTool.Knife ? UpgradeKind.Knife : UpgradeKind.Sword;
            int tier = game != null ? game.Upgrades.GetLevel(kind) : 1;
            return MaxAtTier(weapon, tier);
        }
        public static int MaxAtTier(ResourceDefinition weapon, int tier)
        {
            if (!Wears(weapon)) return 0;
            double scale = tier <= 1 ? 1 : tier == 2 ? 1.15 : tier == 3 ? 1.35 : tier == 4 ? 1.6 : 1.8;
            return (int)Math.Ceiling(weapon.MaxDurability * scale - .0001);
        }
        public int Current(ResourceDefinition weapon) => Wears(weapon) ? Mathf.Max(0, Max(weapon) - (used.TryGetValue(weapon.Id, out int n) ? n : 0)) : 0;
        public bool IsBroken(ResourceDefinition weapon) => Wears(weapon) && Current(weapon) <= 0;
        public float Fraction(ResourceDefinition weapon) => Wears(weapon) ? (float)Current(weapon) / Max(weapon) : 1;

        public bool Use(ResourceDefinition weapon, int points = 1)
        {
            if (!Wears(weapon)) return true;
            if (IsBroken(weapon)) return false;
            used[weapon.Id] = Mathf.Min(Max(weapon), (used.TryGetValue(weapon.Id, out int n) ? n : 0) + Mathf.Max(1, points));
            Changed?.Invoke();
            return true;
        }

        internal IReadOnlyDictionary<string, int> ExportUsed() => new Dictionary<string, int>(used);
        internal void RestoreUsed(IEnumerable<KeyValuePair<string, int>> saved)
        {
            used.Clear(); if (saved != null) foreach (var kv in saved) if (kv.Value > 0) used[kv.Key] = kv.Value;
            Changed?.Invoke();
        }

        public int RepairCost(ResourceDefinition weapon) => Mathf.CeilToInt((Max(weapon) - Current(weapon)) * CoinsPerPoint);

        public void Restore(ResourceDefinition weapon)
        {
            if (weapon == null || !used.Remove(weapon.Id)) return;
            Changed?.Invoke();
        }

        public void SetCurrent(ResourceDefinition weapon, int points)
        {
            if (!Wears(weapon)) return;
            used[weapon.Id] = Mathf.Clamp(Max(weapon) - points, 0, Max(weapon));
            Changed?.Invoke();
        }
    }

    public static class GearStats
    {
        static IEnumerable<ResourceDefinition> Worn(CarriedInventory inventory)
        {
            if (inventory == null) yield break;
            for (int i = 0; i < CarriedInventory.EquipmentSlotCount; i++)
            {
                var r = inventory.GetEquipmentSlot(i)?.Resource;
                if (r != null && r.IsWearable) yield return r;
            }
        }

        public static float DamageReduction(CarriedInventory inventory)
        {
            float keep = 1;
            foreach (var r in Worn(inventory)) keep *= 1 - r.DamageReduction;
            var game = GameSession.Instance; if (game != null && game.Level != null) keep *= 1 - game.Level.DefenseReduction;
            return Mathf.Min(.75f, 1 - keep);
        }

        public static float CarryBonus(CarriedInventory inventory) { float s = 0; foreach (var r in Worn(inventory)) s += r.CarryBonus; return s; }
        public static float SpeedBonus(CarriedInventory inventory) { float s = 0; foreach (var r in Worn(inventory)) s += r.SpeedBonus; return Mathf.Min(.5f, s); }
    }
}
