using System;
using System.Linq;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Progression
{
    [CreateAssetMenu(menuName = "Mine Demo/Game Session Configuration")]
    public sealed class GameSessionConfiguration : ScriptableObject
    {
        [SerializeField] private ResourceDefinition[] resources;
        [SerializeField] private UpgradeDefinition[] upgrades;
        [SerializeField] private DemoDataConfig demoData;
        [Header("Character profile")]
        [SerializeField] private string characterName="Thợ săn";
        [SerializeField, Min(1)] private float maxHealth=100;
        [SerializeField, Min(1)] private float maxStamina=100;
        [Tooltip("Carried weight (kg) above which the Player is slowed and loses stamina.")]
        [SerializeField, Min(1)] private float maxCarryWeight=30;
        public float MaxCarryWeight=>maxCarryWeight;
        public string CharacterName=>characterName;
        public float MaxHealth=>maxHealth;
        public float MaxStamina=>maxStamina;
        public DemoDataConfig DemoData => demoData;
        public System.Collections.Generic.IReadOnlyList<ResourceDefinition> Resources => resources;
        public System.Collections.Generic.IReadOnlyList<UpgradeDefinition> Upgrades => upgrades;
        public ResourceDefinition FindResource(string id)
        {
            if (id == null || resources == null) return null;
            foreach (var resource in resources) if (resource != null && resource.Id == id) return resource;
            return null;
        }
        public void Validate()
        {
            if (resources == null || resources.Length == 0 || resources.Any(r => r == null || string.IsNullOrWhiteSpace(r.Id)) ||
                resources.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() != resources.Length)
                throw new InvalidOperationException("GameSession resources must have unique, non-empty IDs.");
            if (upgrades == null || upgrades.Length != Enum.GetValues(typeof(UpgradeKind)).Length || upgrades.Any(u => u == null || u.MaxLevel < 1 || !Enum.IsDefined(typeof(UpgradeKind), u.Kind)) ||
                upgrades.Select(u => u.Kind).Distinct().Count() != upgrades.Length)
                throw new InvalidOperationException("Configure exactly one definition for each upgrade kind.");
            foreach (var upgrade in upgrades) upgrade.Validate(resources);
        }
    }
}
