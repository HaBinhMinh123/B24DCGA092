using MineDemo.Mining;
using MineDemo.Progression;
using MineDemo.VFX;
using UnityEngine;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class JournalMenu : MonoBehaviour
    {
        public static JournalMenu Active { get; private set; }
        public HunterJournalDisplay Journal { get; private set; }
        public BackpackUI Backpack { get; private set; }
        public bool IsOpen => Journal != null && Journal.IsOpen;
        public HunterJournalDisplay.Page Page => Journal != null ? Journal.CurrentPage : HunterJournalDisplay.Page.Backpack;
        public bool OnStats => IsOpen && !Closing && Page == HunterJournalDisplay.Page.Attributes;
        public bool Closing => Journal != null && Journal.motion != null && Journal.motion.IsClosing;
        public int Spent { get; private set; }

        private GameSession game;
        private HunterJournalDisplay.Page wanted = HunterJournalDisplay.Page.Backpack;
        private readonly CharacterUpgradeDisplay.AttributeSnapshot[] snapshot = new CharacterUpgradeDisplay.AttributeSnapshot[5];
        private float nextStats;
        private int toggledAt = -1;

        public void Setup(HunterJournalDisplay journal, BackpackUI backpack)
        {
            Journal = journal; Backpack = backpack; game = GameSession.EnsureInstance();
            journal.autoShow = false;
            journal.Closed += OnClosed;
            journal.SpendRequested += OnSpend;
            journal.StoryViewed += id => game?.MarkStoryItemSeen(id);
            Active = this;
        }

        private void OnEnable()
        {
            game = GameSession.EnsureInstance();
            game.Level.Changed += RefreshAll; game.Inventory.Changed += RefreshAll; game.StoryItemsChanged += RefreshStory;
        }
        private void OnDisable()
        {
            if (game != null) { game.Level.Changed -= RefreshAll; game.Inventory.Changed -= RefreshAll; game.StoryItemsChanged -= RefreshStory; }
        }
        private void OnDestroy() { if (Active == this) Active = null; }

        public void Want(HunterJournalDisplay.Page page) => wanted = page;

        public void Show()
        {
            if (Journal == null) return;
            RefreshAll(); RefreshStory();
            Journal.Show(wanted);
            wanted = HunterJournalDisplay.Page.Backpack;
        }

        public void ToggleStats() => Toggle(HunterJournalDisplay.Page.Attributes);
        public void ToggleBackpack() => Toggle(HunterJournalDisplay.Page.Backpack);
        public void OpenPage(HunterJournalDisplay.Page page)
        {
            if (Backpack == null || Journal == null) return;
            if (IsOpen) { if (!Closing) Journal.SelectPage(page); return; }
            Want(page); Backpack.SetOpen(true);
            if (!IsOpen) wanted = HunterJournalDisplay.Page.Backpack;
        }
        private void Toggle(HunterJournalDisplay.Page page)
        {
            if (Backpack == null || Journal == null || Closing || Time.frameCount == toggledAt) return;
            toggledAt = Time.frameCount;
            if (IsOpen && Page == page && !Journal.IsSwitching) Backpack.Close();
            else OpenPage(page);
        }

        public bool RequestClose()
        {
            if (Journal == null || !Journal.IsOpen) return false;
            Journal.RequestClose();
            return true;
        }
        private void OnClosed() { if (Backpack != null) Backpack.CompleteClose(); }

        private void OnSpend(CharacterUpgradeDisplay.Attribute attribute)
        {
            bool ok = game != null && game.Level.Spend((CharacterLevel.Attribute)attribute);
            if (ok) Spent++;
            RefreshAll();
            Journal.ResolveSpend(ok);
        }

        private void LateUpdate()
        {
            if (IsOpen && Time.unscaledTime >= nextStats) { nextStats = Time.unscaledTime + .25f; RefreshStats(); }
        }

        public void RefreshAll()
        {
            if (Journal == null || game == null || game.Level == null) return;
            var lv = game.Level;
            void Set(CharacterLevel.Attribute a, float current, float gain, float limit = float.PositiveInfinity) =>
                snapshot[(int)a] = new CharacterUpgradeDisplay.AttributeSnapshot { invested = lv.Points(a), current = current, next = Mathf.Min(current + gain, limit) };
            Set(CharacterLevel.Attribute.Vitality, lv.HealthBonus, CharacterLevel.HealthPerVitality);
            Set(CharacterLevel.Attribute.Endurance, lv.EnergyBonus, CharacterLevel.EnergyPerEndurance);
            Set(CharacterLevel.Attribute.Strength, (lv.DamageMultiplier - 1) * 100, CharacterLevel.DamagePerStrength * 100);
            Set(CharacterLevel.Attribute.Defense, lv.DefenseReduction * 100, CharacterLevel.DefensePerPoint * 100, 60);
            Set(CharacterLevel.Attribute.Capacity, lv.CarryBonus, CharacterLevel.CarryPerCapacity);
            Journal.SetProgression(lv.Level, lv.Xp, lv.XpToNext, lv.UnspentPoints, snapshot, lv.Level >= CharacterLevel.MaxLevel);
            RefreshStats();
        }

        public string[] Quotes { get; private set; } = new string[6];
        private void RefreshStats()
        {
            if (Journal == null || game == null) return;
            var c = game.Character; var inv = game.Inventory;
            var held = inv.HeldItem?.Resource; var tool = inv.HeldTool;
            float hit = MineDemo.Hunting.HuntingBow.HitNow;
            string attack = hit > 0 ? $"{hit:0.#}"
                : held != null && game.Wear.IsBroken(held) ? "0 · hỏng"
                : tool == HandTool.Knife ? "0 · dao xẻ thịt" : "0 · tay không";
            string weapon = "Tay không";
            if (held != null)
            {
                weapon = UiTheme.NameFor(held);
                if (tool == HandTool.Bow) weapon += $" Lv{game.Upgrades.GetLevel(UpgradeKind.Bow)}";
                else if (tool == HandTool.Sword) weapon += $" Lv{game.Upgrades.GetLevel(UpgradeKind.Sword)}";
                else if (tool == HandTool.Knife) weapon += $" Lv{game.Upgrades.GetLevel(UpgradeKind.Knife)}";
            }
            Quotes = new[]
            {
                $"{c.Health:0} / {c.MaxHealth:0}", $"{c.Stamina:0} / {c.MaxStamina:0}", attack,
                $"{GearStats.DamageReduction(inv) * 100:0}%", $"{inv.Weight:0.#} / {inv.MaxWeight:0.#} kg", weapon
            };
            Journal.SetCurrentStats(Quotes[0], Quotes[1], Quotes[2], Quotes[3], Quotes[4], Quotes[5]);
        }

        public void RefreshStory()
        {
            if (Journal == null || game == null) return;
            var list = new System.Collections.Generic.List<StoryItemCollectionDisplay.Entry>();
            foreach (var id in game.StoryItems)
            {
                var info = StoryItems.Get(id); if (info == null) continue;
                list.Add(new StoryItemCollectionDisplay.Entry
                {
                    id = id, title = info.title, origin = info.origin, description = info.description,
                    icon = StoryItems.Icon(id), isNew = !game.StoryItemsSeen.Contains(id)
                });
            }
            Journal.SetStoryItems(list.ToArray());
        }
    }
}
