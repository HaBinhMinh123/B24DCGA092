using System;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Restaurant
{
    [CreateAssetMenu(menuName = "Mine Demo/Restaurant Recipe")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ResourceDefinition resource;
            [Min(1)] public int amount;
        }

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite dish;
        [SerializeField] private Ingredient[] ingredients = Array.Empty<Ingredient>();
        [SerializeField, Min(.1f)] private float cookSeconds = 3;
        [SerializeField, Min(0)] private int price = 25;
        [Tooltip("Poured by the Player at the beer tap (no kitchen, no ingredients) instead of cooked.")]
        [SerializeField] private bool drink;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Dish => dish;
        public Ingredient[] Ingredients => ingredients;
        public float CookSeconds => cookSeconds;
        public int Price => price;
        public bool IsDrink => drink;
        [SerializeField, Min(1)] private int minimumLevel = 1;
        [SerializeField, Min(0)] private int serveXp = 8;
        [SerializeField, Min(0)] private float servingWeight;
        public int ServeXp => Mathf.Max(0, serveXp);
        public float ServingWeight => Mathf.Max(0, servingWeight);
        public int MinimumLevel => Mathf.Max(1, minimumLevel);
        public bool Unlocked
        {
            get
            {
                if (drink) return true;
                var game = MineDemo.Progression.GameSession.Instance;
                return game == null || game.KnowsRecipe(id);
            }
        }
    }
}
