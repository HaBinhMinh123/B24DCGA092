using UnityEngine;

namespace MineDemo.Mining
{
    public enum HandTool { None, Bow, Knife, Sword }

    public enum WearSlot { None, Clothes, Jewelry, Head, Legs, Feet }

    [CreateAssetMenu(menuName = "Mine Demo/Resource Definition")]
    public sealed class ResourceDefinition : ScriptableObject
    {
        [Tooltip("Weapon held in the hand; tools do not stack (one per slot).")]
        [SerializeField] private HandTool tool;
        public HandTool Tool => tool;
        public bool IsTool => tool != HandTool.None;
        public int MaxStack => IsTool || IsWearable ? 1 : stackSize > 0 ? stackSize : 10;
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;
        [Tooltip("World pickup material. UI icons keep their normal UI material.")]
        [SerializeField] private Material worldMaterial;
        [SerializeField, Min(0)] private int sellingPrice;
        [Tooltip("Carried weight of one unit in kg (carry limit: GameSessionConfiguration.MaxCarryWeight).")]
        [SerializeField, Min(0)] private float weight = .5f;
        [Tooltip("Meat and forage: kept in the restaurant pantry, not in the home chest.")]
        [SerializeField] private bool food;
        public bool IsFood => food;
        [Header("Trade, wear and durability (placeholders until the balance tables)")]
        [Tooltip("Price at the blacksmith or the travelling merchant; 0 = not sold there.")]
        [SerializeField, Min(0)] private int buyPrice;
        [Tooltip("Worn in an armour slot (head, body armour, legs, feet or magic jewellery) instead of carried.")]
        [SerializeField] private WearSlot wear;
        [SerializeField, Range(0, .9f)] private float damageReduction;
        [SerializeField, Min(0)] private float carryBonus;
        [SerializeField, Range(0, 1)] private float speedBonus;
        [Tooltip("Weapons: uses (shots or swings) before it breaks; 0 = never breaks.")]
        [SerializeField, Min(0)] private int maxDurability;
        public int BuyPrice => buyPrice;
        [Header("Early game progression")]
        [SerializeField, Min(1)] private int minimumCharacterLevel = 1;
        [SerializeField, Min(1)] private int merchantFromDay = 3;
        [SerializeField, Min(0)] private int gatherXp = 3;
        [Tooltip("Units per bag slot; 0 = the usual 10 (weapons and clothes always take one slot each). Arrows stack higher.")]
        [SerializeField, Min(0)] private int stackSize;
        public int MinimumCharacterLevel => Mathf.Max(1, minimumCharacterLevel);
        public int MerchantFromDay => Mathf.Max(3, merchantFromDay);
        public int GatherXp => Mathf.Max(0, gatherXp);
        public WearSlot Wear => wear;
        public bool IsWearable => wear != WearSlot.None;
        public float DamageReduction => damageReduction;
        public float CarryBonus => carryBonus;
        public float SpeedBonus => speedBonus;
        public int MaxDurability => maxDurability;
        public int SellingPrice => Mathf.Max(0, sellingPrice);
        public float Weight => Mathf.Max(0, weight);
        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public Material WorldMaterial => worldMaterial;
    }
}
