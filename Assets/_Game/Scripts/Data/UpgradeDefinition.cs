using System;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Progression
{
    public enum UpgradeKind { Pickaxe, Backpack, Lamp, Knife, Bow, Sword }

    [Serializable]
    public sealed class EquipmentAppearance
    {
        [SerializeField, Min(1)] private int fromUpgradeLevel = 1;
        [SerializeField] private string tierName;
        [SerializeField] private Sprite icon;
        public int FromLevel => fromUpgradeLevel;
        public string Name => tierName;
        public Sprite Icon => icon;
    }

    [Serializable]
    public sealed class UpgradeResourceCost
    {
        [SerializeField] private ResourceDefinition resource;
        [SerializeField, Min(1)] private int quantity = 1;
        public ResourceDefinition Resource => resource;
        public int Quantity => quantity;
    }
    [Serializable]
    public sealed class UpgradeCost
    {
        [SerializeField, Min(0)] private int coins;
        [SerializeField] private UpgradeResourceCost[] resources = Array.Empty<UpgradeResourceCost>();
        public int Coins => coins;
        public System.Collections.Generic.IReadOnlyList<UpgradeResourceCost> Resources => resources;
    }

    [CreateAssetMenu(menuName = "Mine Demo/Upgrade Definition")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [SerializeField] private UpgradeKind kind;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [Tooltip("Visual milestones only. Does not change upgrade prices, stats or level unlocks.")]
        [SerializeField] private EquipmentAppearance[] appearances = Array.Empty<EquipmentAppearance>();
        [SerializeField] private int[] levelValues;
        [Tooltip("Pickaxe speed by level. Hits retain their original power; upgrades reduce hit cooldown.")]
        [SerializeField] private float[] miningSpeedMultipliers = { 1f, 1.15f, 1.30f, 1.50f, 1.75f };
        [Tooltip("Entry 0 purchases Lv2; entry 3 purchases Lv5.")]
        [SerializeField] private UpgradeCost[] costs = Array.Empty<UpgradeCost>();
        [Tooltip("Only used by the Lamp upgrade. Levels remain in UpgradeProgress.")]
        [SerializeField] private LampLightingConfig lampLighting;
        public UpgradeKind Kind => kind;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public EquipmentAppearance AppearanceAtLevel(int level)
        {
            EquipmentAppearance result = null;
            foreach (var appearance in appearances)
                if (appearance != null && appearance.FromLevel <= level && (result == null || appearance.FromLevel > result.FromLevel)) result = appearance;
            return result;
        }
        public Sprite IconAtLevel(int level) => AppearanceAtLevel(level)?.Icon ?? icon;
        public string NameAtLevel(int level) => AppearanceAtLevel(level)?.Name ?? displayName;
        public LampLightingConfig LampLighting => lampLighting;
        public int MaxLevel => levelValues == null ? 0 : levelValues.Length;
        public int ValueAtLevel(int level) => levelValues[Mathf.Clamp(level - 1, 0, MaxLevel - 1)];
        public float MiningSpeedAtLevel(int level) => miningSpeedMultipliers[Mathf.Clamp(level - 1, 0, miningSpeedMultipliers.Length - 1)];
        public float CuttingTimeAtLevel(int level) => ValueAtLevel(level) / 100f;
        public bool IsWeapon => kind == UpgradeKind.Bow || kind == UpgradeKind.Sword;
        public float DamageAtLevel(int level) => ValueAtLevel(level) / 100f;
        public UpgradeCost CostToLevel(int nextLevel) => nextLevel >= 2 && costs != null && nextLevel - 2 < costs.Length ? costs[nextLevel - 2] : null;
        public string StatAtLevel(int level) => kind == UpgradeKind.Pickaxe ? "Mining Speed: " + MiningSpeedAtLevel(level).ToString("0.00") + "x" :
            kind == UpgradeKind.Backpack ? "Capacity: " + ValueAtLevel(level) : kind == UpgradeKind.Knife ? "Cutting time: " + ValueAtLevel(level) + "%" : IsWeapon ? "Damage: " + ValueAtLevel(level) + "%" : "Light Radius: " + lampLighting.GetSettings(level).Radius.ToString("0.0");
        internal void Validate(System.Collections.Generic.IReadOnlyList<ResourceDefinition> catalog)
        {
            if (MaxLevel != 5) throw new InvalidOperationException("Configure five levels per equipment upgrade.");
            for (int level = 1; level <= MaxLevel; level++)
            {
                if (ValueAtLevel(level) < 1) throw new InvalidOperationException("Upgrade values must be positive.");
                if (kind == UpgradeKind.Pickaxe && (miningSpeedMultipliers == null || miningSpeedMultipliers.Length != MaxLevel ||
                    float.IsNaN(MiningSpeedAtLevel(level)) || float.IsInfinity(MiningSpeedAtLevel(level)) || MiningSpeedAtLevel(level) <= 0))
                    throw new InvalidOperationException("Configure positive Pickaxe speed for each level.");
                if (kind == UpgradeKind.Lamp && (lampLighting == null || lampLighting.LevelCount != MaxLevel)) throw new InvalidOperationException("Configure Lamp lighting for every level.");
                if (level == 1) continue;
                var cost = CostToLevel(level);
                if (cost == null || cost.Coins < 0 || cost.Resources == null) throw new InvalidOperationException("Configure each upgrade cost.");
                var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in cost.Resources)
                    if (entry == null || entry.Resource == null || !System.Linq.Enumerable.Contains(catalog, entry.Resource) || entry.Quantity <= 0 || !ids.Add(entry.Resource.Id))
                        throw new InvalidOperationException("Upgrade costs need unique catalog resources and positive quantities.");
            }
        }
    }
}
