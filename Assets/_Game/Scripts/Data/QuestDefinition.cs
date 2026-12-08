using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.Quests
{
    [CreateAssetMenu(menuName = "Game/Quest", fileName = "Quest_")]
    public sealed class QuestDefinition : ScriptableObject
    {
        public enum Kind { Deliver }

        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 4)] private string description;
        [Tooltip("The QuestGiver id of the villager who asks (and takes the items back).")]
        [SerializeField] private string giverId;
        [SerializeField] private Kind kind = Kind.Deliver;
        [Tooltip("Deliver: the item to bring and how many.")]
        [SerializeField] private ResourceDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField, Min(0)] private int rewardCoins = 50;
        [SerializeField, Min(0)] private int rewardXp = 20;
        [Tooltip("What the villager says when the Player brings everything.")]
        [SerializeField, TextArea(2, 4)] private string thanks = "Cảm ơn cháu nhiều lắm!";
        [Tooltip("The quest shows on the board from this day on.")]
        [SerializeField, Min(1)] private int fromDay = 1;
        [Tooltip("The quest comes off the board after this day if nobody took it (0 = stays until taken).")]
        [SerializeField, Min(0)] private int toDay;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string Title => title;
        public string Description => description;
        public string GiverId => giverId;
        public Kind Type => kind;
        public ResourceDefinition Item => item;
        public int Amount => amount;
        public int RewardCoins => rewardCoins;
        public int RewardXp => rewardXp;
        public string Thanks => thanks;
        public int FromDay => fromDay;
        public int ToDay => toDay;
        public bool Daily => Id.StartsWith(DailyQuests.Prefix);

        internal static QuestDefinition Make(string questId, string questTitle, string text, string giver, ResourceDefinition wanted, int count, int coins, int xp, string thankYou, int day, int lastDay)
        {
            var q = CreateInstance<QuestDefinition>();
            q.name = questId; q.hideFlags = HideFlags.DontSave;
            q.id = questId; q.title = questTitle; q.description = text; q.giverId = giver; q.kind = Kind.Deliver; q.item = wanted; q.amount = count;
            q.rewardCoins = coins; q.rewardXp = xp; q.thanks = thankYou; q.fromDay = day; q.toDay = lastDay;
            return q;
        }

#if UNITY_EDITOR
        public void Configure(string questId, string questTitle, string text, string giver, ResourceDefinition wanted, int count, int coins, int xp, string thankYou, int day = 1)
        {
            id = questId; title = questTitle; description = text; giverId = giver; kind = Kind.Deliver; item = wanted; amount = count;
            rewardCoins = coins; rewardXp = xp; thanks = thankYou; fromDay = day;
        }
#endif
    }
}
