using System;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Interaction;
using MineDemo.Progression;
using MineDemo.World;
using TMPro;
using UnityEngine;

namespace MineDemo.Quests
{
    [DisallowMultipleComponent]
    public sealed class QuestBoard : MonoBehaviour, IInteractable
    {
        public const int MaxActive = 3;
        [SerializeField] private QuestDefinition[] quests = Array.Empty<QuestDefinition>();
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("Codex Visual_QuestBoard: the paper board and the quest sheet.")]
        [SerializeField] private GameObject boardPrefab;
        public GameObject Prefab => boardPrefab;

        static readonly List<QuestDefinition> own = new List<QuestDefinition>();
        static List<QuestDefinition> all = new List<QuestDefinition>();
        static int ownVersion, builtVersion = -1, builtDay = -1, builtActive;
        public static IReadOnlyList<QuestDefinition> All
        {
            get
            {
                var game = Game; int day = Today, active = 17;
                foreach (var id in game.ActiveQuests) active = active * 31 + id.GetHashCode();
                if (builtVersion == ownVersion && builtDay == day && builtActive == active) return all;
                builtVersion = ownVersion; builtDay = day; builtActive = active;
                var list = new List<QuestDefinition>(own);
                foreach (var q in DailyQuests.ForDay(day)) if (!list.Contains(q)) list.Add(q);
                foreach (var id in game.ActiveQuests) if (DailyQuests.Find(id) is QuestDefinition q && !list.Contains(q)) list.Add(q);
                return all = list;
            }
        }
        public static QuestBoard Current { get; private set; }
        public TMP_FontAsset Font => font;
        public string InteractionPrompt => "[F] Xem bảng nhiệm vụ";

        void OnEnable()
        {
            Current = this;
            own.Clear(); own.AddRange(quests.Where(q => q != null)); ownVersion++;
        }
        void OnDisable() { if (Current == this) Current = null; }

        static GameSession Game => GameSession.EnsureInstance();
        static HubTimeOfDay clock;
        public static int Today
        {
            get
            {
                if (clock == null) clock = FindAnyObjectByType<HubTimeOfDay>();
                return clock != null ? clock.Day : 1;
            }
        }
        public static bool IsAvailable(QuestDefinition q) =>
            q != null && !Game.ActiveQuests.Contains(q.Id) && !Game.CompletedQuests.Contains(q.Id) && Today >= q.FromDay && (q.ToDay <= 0 || Today <= q.ToDay);
        public static IEnumerable<QuestDefinition> Posted => All.Where(IsAvailable);
        public static IEnumerable<QuestDefinition> Accepted => All.Where(q => Game.ActiveQuests.Contains(q.Id));
        public static QuestDefinition Find(string id) => All.FirstOrDefault(q => q.Id == id) ?? DailyQuests.Find(id);
        public static QuestGiver GiverOf(QuestDefinition q) => q == null ? null :
            FindObjectsByType<QuestGiver>(FindObjectsSortMode.None).FirstOrDefault(g => g.Id == q.GiverId);
        public static string GiverName(QuestDefinition q) => GiverOf(q)?.DisplayName ?? q?.GiverId ?? "";

        public static bool Accept(QuestDefinition q, out string reason)
        {
            reason = "";
            if (!IsAvailable(q)) { reason = "Việc này không còn trên bảng."; return false; }
            if (Game.ActiveQuests.Count >= MaxActive) { reason = $"Cháu đang nhận đủ {MaxActive} việc rồi, làm xong bớt đã."; return false; }
            Game.ActiveQuests.Add(q.Id);
            Game.NotifyQuestsChanged();
            return true;
        }

        public void Interact(GameObject interactor) => MineDemo.UI.QuestBoardUI.Open(this);

#if UNITY_EDITOR
        public void Configure(QuestDefinition[] list, TMP_FontAsset textFont, GameObject prefab) { quests = list; font = textFont; boardPrefab = prefab; }
#endif
    }
}
