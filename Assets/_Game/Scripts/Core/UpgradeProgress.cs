using System;
using System.Collections.Generic;
using UnityEngine;

namespace MineDemo.Progression
{
    public sealed class UpgradeProgress
    {
        private readonly Dictionary<UpgradeKind, int> levels = new Dictionary<UpgradeKind, int>();
        private readonly Dictionary<UpgradeKind, UpgradeDefinition> definitions = new Dictionary<UpgradeKind, UpgradeDefinition>();
        private readonly GameSession game;
        private bool committing;
        public event Action Changed;
        internal UpgradeProgress(GameSession game)
        {
            this.game = game;
            foreach (var definition in game.Configuration.Upgrades) { levels.Add(definition.Kind, 1); definitions.Add(definition.Kind, definition); }
        }
        public int GetLevel(UpgradeKind kind) => levels[kind];
        internal IReadOnlyDictionary<UpgradeKind, int> ExportLevels() => new Dictionary<UpgradeKind, int>(levels);
        internal void RestoreLevel(UpgradeKind kind, int level) { if (definitions.TryGetValue(kind, out var d)) levels[kind] = Mathf.Clamp(level, 1, d.MaxLevel); }
        internal void NotifyRestored() => Changed?.Invoke();
        public int GetValue(UpgradeKind kind) => definitions[kind].ValueAtLevel(levels[kind]);
        public bool IsMaxLevel(UpgradeKind kind) => levels[kind] >= definitions[kind].MaxLevel;
        public UpgradeDefinition GetDefinition(UpgradeKind kind) => definitions[kind];
        public float MiningSpeedMultiplier => definitions[UpgradeKind.Pickaxe].MiningSpeedAtLevel(GetLevel(UpgradeKind.Pickaxe));
        public float DamageMultiplier(UpgradeKind kind) => definitions.TryGetValue(kind, out var d) && d.IsWeapon ? d.DamageAtLevel(levels[kind]) : 1f;
        public bool CanPurchase(UpgradeKind kind, int expectedLevel, out string reason)
        {
            reason = "Upgrade unavailable.";
            if (game == null || GameSession.Instance != game || committing || !Enum.IsDefined(typeof(UpgradeKind), kind)) return false;
            if (GetLevel(kind) != expectedLevel) { reason = "Level changed. Review the new cost."; return false; }
            if (IsMaxLevel(kind)) { reason = "MAX LEVEL"; return false; }
            if ((kind == UpgradeKind.Bow || kind == UpgradeKind.Sword || kind == UpgradeKind.Knife) &&
                game.Level.Level < EarlyGameRules.RequiredUpgradeLevel(expectedLevel + 1))
            { reason = $"Cần nhân vật cấp {EarlyGameRules.RequiredUpgradeLevel(expectedLevel + 1)}."; return false; }
            var cost = GetDefinition(kind).CostToLevel(expectedLevel + 1);
            if (cost == null || cost.Coins < 0 || cost.Resources == null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in cost.Resources)
                if (entry == null || entry.Resource == null || game.Configuration.FindResource(entry.Resource.Id) != entry.Resource || entry.Quantity <= 0 || !ids.Add(entry.Resource.Id)) return false;
            if (game.CurrentCoins < cost.Coins) { reason = "Not Enough Coins"; return false; }
            foreach (var entry in cost.Resources)
                if (Owned(entry.Resource.Id) < entry.Quantity) { reason = "Not Enough Resources"; return false; }
            reason = ""; return true;
        }
        public int Owned(string id) => game.Storage.GetQuantity(id) + (game.HomeChest?.GetQuantity(id) ?? 0) + (game.Inventory?.GetQuantity(id) ?? 0);
        private void Take(string id, int amount)
        {
            int n = Math.Min(amount, game.Storage.GetQuantity(id)); if (n > 0) { game.Storage.TryRemove(id, n, false); amount -= n; }
            if (amount > 0 && game.HomeChest != null) { n = Math.Min(amount, game.HomeChest.GetQuantity(id)); if (n > 0) { game.HomeChest.TryRemove(id, n); amount -= n; } }
            if (amount > 0 && game.Inventory != null) { var r = game.Configuration.FindResource(id); if (r != null) game.Inventory.TryRemove(r, amount); }
        }
        public bool TryPurchase(UpgradeKind kind, int expectedLevel, out string reason)
        {
            if (!CanPurchase(kind, expectedLevel, out reason)) return false;
            committing = true;
            try
            {
                var cost = GetDefinition(kind).CostToLevel(expectedLevel + 1);
                foreach (var entry in cost.Resources) Take(entry.Resource.Id, entry.Quantity);
                game.SpendCoins(cost.Coins); levels[kind]++;
                game.NotifyCoinsChanged(); game.Storage.NotifyChanged(); Changed?.Invoke();
                return true;
            }
            finally { committing = false; }
        }
    }
}
