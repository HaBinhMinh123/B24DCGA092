using System;
using MineDemo.Player;
using MineDemo.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class CharacterStatsUI : MonoBehaviour
    {
        static readonly Color Wood = new(.16f, .11f, .08f, .96f), Rim = new(.55f, .38f, .2f, 1), Inner = new(.24f, .17f, .11f, 1),
            Gold = new(1f, .84f, .42f, 1), Cream = new(.96f, .91f, .8f, 1), Dim = new(.72f, .64f, .52f, 1), XpColor = new(.45f, .78f, .38f, 1);
        static readonly string[] Effects = { "+{0:0} máu tối đa", "+{0:0} năng lượng tối đa", "+{0:0}% sát thương vũ khí", "-{0:0}% sát thương nhận vào", "+{0:0} kg sức mang" };

        private GameSession game;
        private PlayerInputController input;
        private Font font;
        private GameObject window;
        private Text levelText, xpText, pointsText, badge, banner;
        private Image xpFill, badgeBack;
        private readonly Text[] values = new Text[5], effects = new Text[5];
        private readonly Button[] plus = new Button[5];
        private float bannerUntil;

        public bool IsOpen => window != null && window.activeSelf;
        public static bool UsesCharacterBurst => FindAnyObjectByType<MineDemo.VFX.HuntingHUDRewardFeedback>() != null;
        public string BannerText => banner != null && banner.enabled ? banner.text : null;
        public string BadgeText => badge != null ? badge.text : null;

        public void Build(Font hudFont, RectTransform portraitWell)
        {
            font = hudFont != null ? hudFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = (RectTransform)transform;

            if (portraitWell != null)
            {
                badgeBack = Box("LevelBadge", portraitWell, Wood, new Vector2(1, 0), new Vector2(-6, 6), new Vector2(54, 22));
                Outline(badgeBack.gameObject);
                badge = Label("Value", badgeBack.rectTransform, "Lv 1", 14, Gold, TextAnchor.MiddleCenter);
                Stretch(badge.rectTransform);
                badgeBack.raycastTarget = false;
                if (portraitWell.parent != null) { badgeBack.rectTransform.SetParent(portraitWell.parent, true); badgeBack.rectTransform.SetAsLastSibling(); }
            }

            banner = Label("LevelUpBanner", root, "", 30, Gold, TextAnchor.MiddleCenter);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(.5f, 1); banner.rectTransform.pivot = new Vector2(.5f, 1);
            banner.rectTransform.anchoredPosition = new Vector2(0, -150); banner.rectTransform.sizeDelta = new Vector2(700, 50);
            Outline(banner.gameObject); banner.enabled = false; banner.raycastTarget = false;

            var frame = Box("CharacterStatsWindow", root, Rim, new Vector2(.5f, .5f), Vector2.zero, new Vector2(560, 430));
            window = frame.gameObject;
            var body = Box("Body", frame.rectTransform, Wood, new Vector2(.5f, .5f), Vector2.zero, new Vector2(552, 422));
            var rt = body.rectTransform;
            var title = Label("Title", rt, "CHỈ SỐ NHÂN VẬT", 24, Gold, TextAnchor.MiddleLeft); Place(title.rectTransform, 24, 16, 360, 34);
            var close = Box("Close", rt, Inner, new Vector2(1, 1), new Vector2(-14, -14), new Vector2(34, 34)); close.rectTransform.pivot = Vector2.one;
            Outline(close.gameObject);
            var x = Label("X", close.rectTransform, "X", 20, Cream, TextAnchor.MiddleCenter); Stretch(x.rectTransform);
            Clicks(close, () => SetOpen(false));

            levelText = Label("Level", rt, "", 20, Cream, TextAnchor.MiddleLeft); Place(levelText.rectTransform, 24, 58, 200, 28);
            var track = Box("XpTrack", rt, Inner, new Vector2(0, 1), Vector2.zero, new Vector2(300, 18)); Place(track.rectTransform, 160, 63, 300, 18);
            Outline(track.gameObject);
            xpFill = Box("XpFill", track.rectTransform, XpColor, new Vector2(0, .5f), Vector2.zero, new Vector2(300, 18));
            xpFill.rectTransform.pivot = new Vector2(0, .5f); xpFill.rectTransform.anchorMin = new Vector2(0, 0); xpFill.rectTransform.anchorMax = new Vector2(0, 1);
            xpText = Label("Xp", rt, "", 14, Dim, TextAnchor.MiddleLeft); Place(xpText.rectTransform, 160, 84, 340, 20);
            pointsText = Label("Points", rt, "", 18, Gold, TextAnchor.MiddleLeft); Place(pointsText.rectTransform, 24, 108, 500, 26);

            for (int i = 0; i < 5; i++)
            {
                float y = 146 + i * 50;
                var row = Box("Row" + i, rt, Inner, new Vector2(0, 1), Vector2.zero, Vector2.zero); Place(row.rectTransform, 20, y, 512, 44);
                var name = Label("Name", row.rectTransform, CharacterLevel.Names[i], 18, Cream, TextAnchor.MiddleLeft); Place(name.rectTransform, 14, 0, 190, 44);
                values[i] = Label("Value", row.rectTransform, "0", 20, Gold, TextAnchor.MiddleCenter); Place(values[i].rectTransform, 200, 0, 50, 44);
                effects[i] = Label("Effect", row.rectTransform, "", 14, Dim, TextAnchor.MiddleLeft); Place(effects[i].rectTransform, 258, 0, 200, 44);
                var p = Box("Plus", row.rectTransform, Rim, new Vector2(0, 1), Vector2.zero, Vector2.zero); Place(p.rectTransform, 466, 6, 34, 32);
                Outline(p.gameObject);
                var pl = Label("Label", p.rectTransform, "+", 24, Cream, TextAnchor.MiddleCenter); Stretch(pl.rectTransform);
                var attribute = (CharacterLevel.Attribute)i;
                plus[i] = Clicks(p, () => Spend(attribute));
            }
            var help = Label("Help", rt, "Lên cấp nhận 1 điểm · săn bắn, xẻ thịt, hái lượm và phục vụ khách để có kinh nghiệm   ·   C / Esc: đóng", 12, Dim, TextAnchor.MiddleCenter);
            Place(help.rectTransform, 16, 398, 520, 18);
            window.SetActive(false);
        }

        private void OnEnable()
        {
            game = GameSession.EnsureInstance();
            input = FindAnyObjectByType<PlayerInputController>();
            if (game.Level != null) game.Level.LeveledUp += OnLeveledUp;
        }

        private void OnDisable()
        {
            if (game != null && game.Level != null) game.Level.LeveledUp -= OnLeveledUp;
            if (IsOpen) SetOpen(false);
        }

        private void OnLeveledUp(int level)
        {
            if (banner == null || UsesCharacterBurst) return;
            banner.text = $"LÊN CẤP {level}!  +1 điểm chỉ số (phím C)";
            banner.color = Gold; banner.enabled = true; bannerUntil = Time.unscaledTime + 3f;
        }

        static JournalMenu Journal()
        {
            if (JournalMenu.Active != null) return JournalMenu.Active;
            foreach (var s in FindObjectsByType<SlotInventoryUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s.backpack != null && s.EnsureJournal() != null) return s.Journal;
            return null;
        }
        public bool ShowingStats => IsOpen || JournalMenu.Active != null && JournalMenu.Active.OnStats;

        public void Toggle() { var j = Journal(); if (j != null) j.ToggleStats(); else SetOpen(!IsOpen); }

        public void SetOpen(bool open)
        {
            var journal = Journal();
            if (journal != null) { if (open) journal.OpenPage(MineDemo.VFX.HunterJournalDisplay.Page.Attributes); else if (journal.OnStats) journal.Backpack.Close(); return; }
            if (window == null || open == IsOpen) return;
            if (open && input != null && input.GameplayBlocked) return;
            window.SetActive(open);
            if (input != null) input.SetGameplayBlocked(this, open);
            if (open) { window.transform.SetAsLastSibling(); Refresh(); }
        }

        public bool Spend(CharacterLevel.Attribute attribute)
        {
            bool spent = game != null && game.Level.Spend(attribute);
            Refresh();
            return spent;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (IsOpen && (keys.escapeKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame)) SetOpen(false);
                else if (!IsOpen && keys.cKey.wasPressedThisFrame && Journal() != null) Toggle();
                else if (!IsOpen && keys.cKey.wasPressedThisFrame) SetOpen(true);
            }
            if (banner != null && banner.enabled)
            {
                float left = bannerUntil - Time.unscaledTime;
                if (left <= 0) banner.enabled = false;
                else { var c = banner.color; c.a = Mathf.Clamp01(left / .6f); banner.color = c; }
            }
        }

        private void LateUpdate()
        {
            if (game == null || game.Level == null) return;
            var lv = game.Level;
            if (badge != null)
            {
                badge.text = lv.UnspentPoints > 0 ? $"Lv {lv.Level} +" : $"Lv {lv.Level}";
                badgeBack.color = lv.UnspentPoints > 0 ? new Color(.45f, .3f, .08f, .96f) : Wood;
            }
            if (IsOpen) Refresh();
        }

        private void Refresh()
        {
            if (game == null || game.Level == null || levelText == null) return;
            var lv = game.Level;
            levelText.text = $"Cấp {lv.Level}";
            bool max = lv.Level >= CharacterLevel.MaxLevel;
            float share = max ? 1 : Mathf.Clamp01((float)lv.Xp / lv.XpToNext);
            xpFill.rectTransform.sizeDelta = new Vector2(300 * share, 0);
            xpText.text = max ? "Cấp tối đa" : $"Kinh nghiệm {lv.Xp} / {lv.XpToNext}";
            pointsText.text = lv.UnspentPoints > 0 ? $"Điểm chưa dùng: {lv.UnspentPoints}" : "Điểm chưa dùng: 0  (lên cấp để nhận thêm)";
            float[] amounts = { lv.HealthBonus, lv.EnergyBonus, (lv.DamageMultiplier - 1) * 100, lv.DefenseReduction * 100, lv.CarryBonus };
            for (int i = 0; i < 5; i++)
            {
                values[i].text = lv.Points((CharacterLevel.Attribute)i).ToString();
                effects[i].text = string.Format(Effects[i], amounts[i]);
                plus[i].interactable = lv.UnspentPoints > 0;
                plus[i].targetGraphic.color = lv.UnspentPoints > 0 ? Rim : new Color(.3f, .25f, .2f, 1);
            }
        }

        private static Image Box(string name, RectTransform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.anchoredPosition = position; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = color;
            return img;
        }

        private Text Label(string name, RectTransform parent, string text, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            ((RectTransform)go.transform).SetParent(parent, false);
            var t = go.GetComponent<Text>(); t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        private static void Outline(GameObject go)
        {
            var o = go.AddComponent<UnityEngine.UI.Outline>(); o.effectColor = new Color(0, 0, 0, .85f); o.effectDistance = new Vector2(2, -2);
        }

        private static Button Clicks(Image image, Action action)
        {
            image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>(); b.targetGraphic = image; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => action());
            return b;
        }
    }
}
