using System.Collections.Generic;
using MineDemo.Player;
using UnityEngine;

namespace MineDemo.Mining
{
    public sealed class MiningResultSnapshot
    {
        public sealed class Entry
        {
            public string Id { get; }
            public string DisplayName { get; }
            public Sprite Icon { get; }
            public int Quantity { get; }

            internal Entry(ResourceDefinition resource, int quantity)
            {
                Id = resource.Id;
                DisplayName = resource.DisplayName;
                Icon = resource.Sprite;
                Quantity = quantity;
            }
        }

        public IReadOnlyList<Entry> Items { get; }
        public int TotalResources { get; }

        public MiningResultSnapshot(PlayerInventory inventory)
        {
            var entries = new List<Entry>();
            foreach (var stack in inventory.MiningItems)
            {
                if (stack.Item == null || stack.Quantity <= 0) continue;
                entries.Add(new Entry(stack.Item, stack.Quantity));
                TotalResources += stack.Quantity;
            }
            Items = entries.AsReadOnly();
        }
    }
}
