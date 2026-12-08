using System;
using UnityEngine;

namespace MineDemo.Progression
{
    [Serializable]
    public sealed class CreatureBalance
    {
        public string id;
        public float hp, damage, walk, run, detect, warning, recover;
        public int xp, cutXp;
        public int tier;
        public int[] yield;
    }
    public static class EarlyGameBalance
    {
        [Serializable] private sealed class Catalog { public CreatureBalance[] creatures; }
        private static Catalog catalog;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => catalog = null;
        public static CreatureBalance Creature(string objectName)
        {
            if (catalog == null)
            {
                var source = Resources.Load<TextAsset>("EarlyGameBalance");
                catalog = source != null ? JsonUtility.FromJson<Catalog>(source.text) : new Catalog();
            }
            if (catalog?.creatures == null || string.IsNullOrEmpty(objectName)) return null;
            foreach (var c in catalog.creatures)
                if (objectName == c.id || objectName.StartsWith(c.id + "(", StringComparison.Ordinal) ||
                    objectName.StartsWith(c.id + " ", StringComparison.Ordinal) || objectName.StartsWith(c.id + "_", StringComparison.Ordinal)) return c;
            return null;
        }
    }
}
