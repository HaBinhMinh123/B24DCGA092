using System;
using System.Collections.Generic;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Progression
{
    [CreateAssetMenu(menuName = "Mine Demo/Demo Data Configuration")]
    public sealed class DemoDataConfig : ScriptableObject
    {
        [Serializable]
        public sealed class InitialResource
        {
            [SerializeField] private ResourceDefinition resource;
            [SerializeField, Min(0)] private int quantity;
            public ResourceDefinition Resource => resource;
            public int Quantity => quantity;
        }

        [Tooltip("Applies only when a new GameSession creates its storage. Changing this never reseeds an existing session.")]
        [SerializeField] private bool enableDemoData = true;
        [SerializeField, Min(0)] private int initialCoins = 100;
        [SerializeField] private InitialResource[] initialResources = Array.Empty<InitialResource>();
        public bool EnableDemoData => enableDemoData;
        public int StartingCoins => enableDemoData ? Mathf.Max(0, initialCoins) : 0;
        public IReadOnlyList<InitialResource> InitialResources => initialResources;

        internal IEnumerable<KeyValuePair<string, int>> GetInitialStock(IEnumerable<ResourceDefinition> catalog)
        {
            if (!enableDemoData) yield break;
            if (initialResources == null) throw new InvalidOperationException("Assign the demo starting resources.");
            var definitions = new HashSet<ResourceDefinition>(catalog);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in initialResources)
            {
                if (entry == null || entry.Resource == null || !definitions.Contains(entry.Resource) || entry.Quantity < 0 || !ids.Add(entry.Resource.Id))
                    throw new InvalidOperationException("Demo resources must reference unique catalog definitions and have non-negative quantities.");
                yield return new KeyValuePair<string, int>(entry.Resource.Id, entry.Quantity);
            }
        }
    }
}
