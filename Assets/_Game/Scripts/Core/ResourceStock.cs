using System;
using System.Collections.Generic;
using MineDemo.Mining;

namespace MineDemo.Progression
{
    public sealed class ResourceStock
    {
        private readonly Dictionary<string, int> quantities = new Dictionary<string, int>(StringComparer.Ordinal);
        public sealed class Slot
        {
            public string ResourceId { get; }
            public int Quantity { get; }
            internal Slot(string id, int quantity) { ResourceId = id; Quantity = quantity; }
        }
        private Slot[] slots;
        private readonly int stackLimit;
        public int SlotCount => slots?.Length ?? 0;
        public Slot GetSlot(int index) => slots != null && index >= 0 && index < slots.Length ? slots[index] : null;
        public event Action Changed;
        public ResourceStock(IEnumerable<ResourceDefinition> resources, int slotCount = 0, int stackLimit = 10)
        {
            foreach (var resource in resources) quantities.Add(resource.Id, 0);
            if (slotCount > 0) slots = new Slot[slotCount];
            this.stackLimit = Math.Max(1, stackLimit);
        }
        public int GetQuantity(string resourceId)
        {
            if (resourceId == null || !quantities.TryGetValue(resourceId, out int count)) return 0;
            if (slots == null) return count;
            int total = 0; foreach (var slot in slots) if (slot?.ResourceId == resourceId) total += slot.Quantity;
            return total;
        }
        public int TotalQuantity { get { int total = 0; foreach (var id in quantities.Keys) total = checked(total + GetQuantity(id)); return total; } }
        public IReadOnlyDictionary<string, int> Snapshot()
        { var snapshot = new Dictionary<string, int>(); foreach (var id in quantities.Keys) snapshot.Add(id, GetQuantity(id)); return snapshot; }
        public int SpaceFor(string id, int slotIndex = -1)
        {
            if (id == null || !quantities.ContainsKey(id)) return 0;
            if (slots == null) return slotIndex < 0 ? int.MaxValue - TotalQuantity : 0;
            if (slotIndex >= slots.Length) return 0;
            int space = 0;
            for (int i = 0; i < slots.Length; i++)
                if ((slotIndex < 0 || i == slotIndex) && (slots[i] == null || slots[i].ResourceId == id)) space += stackLimit - (slots[i]?.Quantity ?? 0);
            return space;
        }
        public void AddToSlot(string id, int amount, int index, bool notify = true)
        {
            if (index < 0) { Add(id, amount, notify); return; }
            if (amount <= 0 || SpaceFor(id, index) < amount) throw new ArgumentException("Counter slot is full or has another resource.");
            slots[index] = new Slot(id, (slots[index]?.Quantity ?? 0) + amount);
            if (notify) NotifyChanged();
        }
        public bool TryRemoveFromSlot(string id, int amount, int index, bool notify = true)
        {
            if (index < 0) return TryRemove(id, amount, notify);
            var slot = GetSlot(index);
            if (slot == null || slot.ResourceId != id || amount <= 0 || slot.Quantity < amount) return false;
            slots[index] = amount == slot.Quantity ? null : new Slot(id, slot.Quantity - amount);
            if (notify) NotifyChanged();
            return true;
        }
        public void Add(string resourceId, int amount, bool notify = true) => AddBatch(new[] { new KeyValuePair<string, int>(resourceId, amount) }, notify);
        public bool TryRemove(string resourceId, int amount, bool notify = true)
        {
            int current = GetQuantity(resourceId);
            if (resourceId == null || amount <= 0 || current < amount) return false;
            if (slots != null)
            {
                for (int i = 0; i < slots.Length && amount > 0; i++)
                    if (slots[i]?.ResourceId == resourceId)
                    { int take = Math.Min(amount, slots[i].Quantity); TryRemoveFromSlot(resourceId, take, i, false); amount -= take; }
                if (notify) NotifyChanged();
                return true;
            }
            quantities[resourceId] = current - amount;
            if (notify) NotifyChanged();
            return true;
        }
        public void AddBatch(IEnumerable<KeyValuePair<string, int>> additions, bool notify = true)
        {
            var next = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in additions)
            {
                if (entry.Key == null || !quantities.ContainsKey(entry.Key) || entry.Value < 0)
                    throw new ArgumentException("Stock needs a configured resource ID and non-negative amount.");
                if (entry.Value == 0) continue;
                int current = next.TryGetValue(entry.Key, out int accumulated) ? accumulated : GetQuantity(entry.Key);
                next[entry.Key] = checked(current + entry.Value);
            }
            if (slots != null)
            {
                var staged = (Slot[])slots.Clone();
                foreach (var entry in next)
                {
                    int left = entry.Value - GetQuantity(entry.Key);
                    for (int pass = 0; pass < 2 && left > 0; pass++)
                        for (int i = 0; i < staged.Length && left > 0; i++)
                            if (pass == 0 ? staged[i]?.ResourceId == entry.Key : staged[i] == null)
                            {
                                int before = staged[i]?.Quantity ?? 0, put = Math.Min(left, stackLimit - before);
                                staged[i] = new Slot(entry.Key, before + put); left -= put;
                            }
                    if (left > 0) throw new ArgumentException("Not enough counter slots.");
                }
                slots = staged;
            }
            else foreach (var entry in next) quantities[entry.Key] = entry.Value;
            if (next.Count > 0 && notify) NotifyChanged();
        }
        internal void NotifyChanged() => Changed?.Invoke();
        internal void Clear()
        {
            if (slots != null) { Array.Clear(slots, 0, slots.Length); return; }
            foreach (var id in new List<string>(quantities.Keys)) quantities[id] = 0;
        }
    }
}
