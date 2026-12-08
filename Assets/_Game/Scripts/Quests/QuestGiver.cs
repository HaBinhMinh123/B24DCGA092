using System.Linq;
using MineDemo.Dialogue;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.Quests
{
    [DisallowMultipleComponent]
    public sealed class QuestGiver : MonoBehaviour, IInteractable
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string[] lines = { "Chào cháu!" };
        [SerializeField] private DialogueUI dialogue;
        [Tooltip("Above the head while one of the Player's quests can be handed in here.")]
        [SerializeField] private GameObject readyMarker;

        public string Id => id;
        public string DisplayName => displayName;
        public string LastLine { get; private set; }
        static GameSession Game => GameSession.EnsureInstance();

        public QuestDefinition ActiveQuest
        {
            get
            {
                QuestDefinition first = null;
                foreach (var q in QuestBoard.All)
                {
                    if (q.GiverId != id || !Game.ActiveQuests.Contains(q.Id)) continue;
                    if (Have(q) >= q.Amount) return q;
                    if (first == null) first = q;
                }
                return first;
            }
        }
        public bool CanHandIn => ActiveQuest is QuestDefinition q && Have(q) >= q.Amount;
        static int Have(QuestDefinition q) => q.Item != null ? Game.Inventory.GetQuantity(q.Item.Id) : 0;

        public string InteractionPrompt => CanHandIn ? $"[F] Giao đồ cho {displayName}" : $"[F] Nói chuyện — {displayName}";

        public static readonly System.Collections.Generic.List<QuestGiver> Live = new System.Collections.Generic.List<QuestGiver>();
        void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        void OnDisable() => Live.Remove(this);

        void Update() { if (readyMarker != null && readyMarker.activeSelf != CanHandIn) readyMarker.SetActive(CanHandIn); }

        public void Interact(GameObject interactor)
        {
            if (dialogue == null) dialogue = FindAnyObjectByType<DialogueUI>(FindObjectsInactive.Include);
            var quest = ActiveQuest;
            string[] say;
            if (quest != null && Have(quest) >= quest.Amount) say = new[] { HandIn(quest) };
            else if (quest != null)
                say = new[] { $"Cháu nhớ mang giúp ta {quest.Amount} {quest.Item?.DisplayName} nhé. Cháu đang có {Have(quest)} / {quest.Amount}." };
            else
            {
                var posted = QuestBoard.All.FirstOrDefault(q => q.GiverId == id && QuestBoard.IsAvailable(q));
                say = posted != null ? lines.Append($"À, ta có nhờ một việc trên bảng nhiệm vụ ở quảng trường: \"{posted.Title}\".").ToArray() : lines;
            }
            LastLine = say.LastOrDefault();
            if (dialogue != null) dialogue.TryShow(displayName, DialogueDefinition.Of(say), Portrait);
        }

        Sprite portrait;
        public Sprite Portrait
        {
            get
            {
                if (portrait != null) return portrait;
                var look = GetComponentInChildren<SpriteRenderer>();
                var s = look != null ? look.sprite : null;
                if (s == null) return null;
                return portrait = s.rect.width < 150 ? s : Sprite.Create(s.texture, new Rect(s.rect.x + 65, s.rect.y + 74, 28, 28), new Vector2(.5f, .5f), s.pixelsPerUnit);
            }
        }

        public string HandIn(QuestDefinition quest)
        {
            var game = Game;
            if (quest == null || !game.ActiveQuests.Contains(quest.Id) || Have(quest) < quest.Amount) return null;
            game.Inventory.TryRemove(quest.Item, quest.Amount);
            if (quest.RewardCoins > 0) { game.CreditCoins(quest.RewardCoins); game.NotifyCoinsChanged(); }
            if (quest.RewardXp > 0) game.Level.AddXp(quest.RewardXp);
            game.ActiveQuests.Remove(quest.Id);
            if (!game.CompletedQuests.Contains(quest.Id)) game.CompletedQuests.Add(quest.Id);
            game.NotifyQuestsChanged();
            return $"{quest.Thanks} (+{quest.RewardCoins} vàng, +{quest.RewardXp} XP)";
        }

#if UNITY_EDITOR
        public void Configure(string giverId, string name, string[] talk, DialogueUI ui, GameObject marker)
        { id = giverId; displayName = name; lines = talk; dialogue = ui; readyMarker = marker; }
#endif
    }
}
