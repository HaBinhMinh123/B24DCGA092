using System.Collections.Generic;
using System.Linq;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class QuestBoardUI : MonoBehaviour
    {
        static QuestBoardUI instance;
        public static QuestBoardUI Instance => instance;
        public static bool IsOpen => instance != null && (instance.view != null ? instance.viewOpen : instance.root != null && instance.root.gameObject.activeSelf);

        static readonly Color Wood = new Color(.17f, .11f, .08f, .97f), Card = new Color(.27f, .19f, .13f), CardTaken = new Color(.2f, .24f, .16f),
            Edge = new Color(.78f, .58f, .3f), Cream = new Color(1, .93f, .8f), Dim = new Color(.78f, .69f, .58f), Gold = new Color(1, .84f, .35f),
            Green = new Color(.55f, .85f, .45f), Red = new Color(1, .5f, .42f), Button = new Color(.42f, .55f, .26f);

        RectTransform root, list;
        TMP_Text status, toast;
        TMP_FontAsset font;
        PlayerInputController input;
        float toastUntil;
        public string LastMessage { get; private set; }
        public readonly List<(QuestDefinition quest, Button accept)> Cards = new List<(QuestDefinition, Button)>();

        MineDemo.VFX.QuestBoardDisplay view;
        bool viewOpen;
        int revision;
        public MineDemo.VFX.QuestBoardDisplay View => view;

        public static void Open(QuestBoard board)
        {
            if (IsOpen) return;
            var player = FindAnyObjectByType<PlayerInputController>();
            if (player != null && player.GameplayBlocked) return;
            if (instance == null) instance = new GameObject("Quest Board UI").AddComponent<QuestBoardUI>();
            instance.font = board != null ? board.Font : null;
            instance.input = player;
            if (board != null && board.Prefab != null) instance.OpenStyled(board.Prefab);
            else { instance.Build(); instance.root.gameObject.SetActive(true); instance.Refresh(); }
            if (player != null) player.SetGameplayBlocked(instance, true);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            if (instance.view != null) { instance.view.CloseBoard(); return; }
            instance.root.gameObject.SetActive(false);
            if (instance.input != null) instance.input.SetGameplayBlocked(instance, false);
        }

        void OpenStyled(GameObject prefab)
        {
            if (view == null)
            {
                Canvas();
                var go = Instantiate(prefab, transform, false); go.name = "Quest Board";
                var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                view = go.GetComponentInChildren<MineDemo.VFX.QuestBoardDisplay>(true);
                view.AcceptRequested += OnAccept;
                view.CloseRequested += () => { viewOpen = false; if (input != null) input.SetGameplayBlocked(this, false); };
                ButtonOrder.ConfirmRight(view.accept, view.back);
            }
            viewOpen = true;
            view.SetSnapshot(Snapshot(), GameSession.EnsureInstance().ActiveQuests.Count, QuestBoard.MaxActive, GameSession.EnsureInstance().CompletedQuests.Count);
            view.Show();
        }

        MineDemo.VFX.QuestBoardDisplay.Quest[] Snapshot()
        {
            var game = GameSession.EnsureInstance();
            revision++;
            MineDemo.VFX.QuestBoardDisplay.Quest Dto(QuestDefinition q, bool taken)
            {
                int have = q.Item != null ? game.Inventory.GetQuantity(q.Item.Id) : 0;
                string giver = QuestBoard.GiverName(q);
                return new MineDemo.VFX.QuestBoardDisplay.Quest
                {
                    id = q.Id, revision = revision, title = q.Title, giver = giver, description = q.Description,
                    deliveryHint = $"Mang đủ vật phẩm đến {giver} trong làng để giao việc và nhận thưởng.",
                    coins = q.RewardCoins, xp = q.RewardXp,
                    status = !taken ? MineDemo.VFX.QuestBoardDisplay.Status.Available : have >= q.Amount ? MineDemo.VFX.QuestBoardDisplay.Status.Ready : MineDemo.VFX.QuestBoardDisplay.Status.Accepted,
                    canAccept = !taken && game.ActiveQuests.Count < QuestBoard.MaxActive,
                    reason = game.ActiveQuests.Count >= QuestBoard.MaxActive ? $"Đã nhận đủ {QuestBoard.MaxActive} việc. Hoàn thành bớt rồi quay lại nhé." : "",
                    objectives = new[] { new MineDemo.VFX.QuestBoardDisplay.Objective { name = q.Item != null ? q.Item.DisplayName : "", icon = q.Item != null ? q.Item.Sprite : null, have = have, need = q.Amount } },
                };
            }
            return QuestBoard.Posted.Select(q => Dto(q, false)).Concat(QuestBoard.Accepted.Select(q => Dto(q, true))).ToArray();
        }

        void OnAccept(MineDemo.VFX.QuestBoardDisplay.Request request)
        {
            var q = QuestBoard.Find(request.questId);
            string reason = "Việc này không còn trên bảng.";
            bool ok = q != null && QuestBoard.Accept(q, out reason);
            string message = ok ? $"Mang đủ đồ đến {QuestBoard.GiverName(q)} để nhận thưởng." : reason;
            LastMessage = ok ? $"Đã nhận: {q.Title}. {message}" : message;
            var game = GameSession.EnsureInstance();
            view.SetSnapshot(Snapshot(), game.ActiveQuests.Count, QuestBoard.MaxActive, game.CompletedQuests.Count);
            view.Resolve(request.token, ok, message);
        }

        void Canvas()
        {
            if (GetComponent<Canvas>() != null) return;
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 31500; canvas.pixelPerfect = true;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
        }

        void OnDestroy() { if (input != null) input.SetGameplayBlocked(this, false); if (instance == this) instance = null; }

        void Update()
        {
            if (!IsOpen || view != null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (toast != null && toast.gameObject.activeSelf && Time.unscaledTime > toastUntil) toast.gameObject.SetActive(false);
        }

        RectTransform Box(Transform parent, string name, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.GetComponent<Image>().color = color; return rt;
        }
        TMP_Text Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(parent, false);
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }
        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        { rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax; }

        void Build()
        {
            if (root != null) return;
            Canvas();

            root = new GameObject("Board", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(transform, false);
            Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var shade = Box(root, "Shade", new Color(0, 0, 0, .45f)); Place(shade, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var panel = Box(root, "Panel", Edge); panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f); panel.sizeDelta = new Vector2(820, 560);
            var inner = Box(panel, "Wood", Wood); Place(inner, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            var title = Text(inner, "Title", "BẢNG NHIỆM VỤ", 30, Gold, TextAlignmentOptions.Center); Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -58), new Vector2(-60, -12));
            title.fontStyle = FontStyles.Bold;
            var sub = Text(inner, "Subtitle", "Việc người trong làng nhờ. Nhận việc, rồi mang đồ đến tận nhà người nhờ.", 15, Dim, TextAlignmentOptions.Center);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -84), new Vector2(-30, -58));

            var close = Box(inner, "Close", new Color(.45f, .2f, .15f)); close.anchorMin = close.anchorMax = close.pivot = new Vector2(1, 1);
            close.anchoredPosition = new Vector2(-12, -12); close.sizeDelta = new Vector2(38, 38);
            close.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            var x = Text(close, "X", "×", 26, Cream, TextAlignmentOptions.Center); Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var view = Box(inner, "Viewport", new Color(0, 0, 0, .18f)); Place(view, new Vector2(0, 0), new Vector2(1, 1), new Vector2(22, 56), new Vector2(-22, -94));
            view.gameObject.AddComponent<RectMask2D>();
            list = new GameObject("Cards", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            list.SetParent(view, false); list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(.5f, 1);
            list.offsetMin = list.offsetMax = Vector2.zero;
            var layout = list.GetComponent<VerticalLayoutGroup>(); layout.spacing = 8; layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>(); scroll.viewport = view; scroll.content = list; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;

            status = Text(inner, "Status", "", 16, Dim, TextAlignmentOptions.Left); Place(status.rectTransform, new Vector2(0, 0), new Vector2(.45f, 0), new Vector2(28, 14), new Vector2(0, 48));
            toast = Text(inner, "Toast", "", 16, Gold, TextAlignmentOptions.Right); Place(toast.rectTransform, new Vector2(.45f, 0), new Vector2(1, 0), new Vector2(8, 14), new Vector2(-28, 48));
            toast.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            foreach (Transform child in list) Destroy(child.gameObject);
            Cards.Clear();
            var game = GameSession.EnsureInstance();
            var posted = QuestBoard.Posted.ToList(); var taken = QuestBoard.Accepted.ToList();
            foreach (var q in posted) AddCard(q, false);
            foreach (var q in taken) AddCard(q, true);
            if (posted.Count == 0 && taken.Count == 0)
            {
                var none = Text(list, "Empty", "Hôm nay bảng chưa có việc mới. Ghé lại vào ngày khác nhé.", 18, Dim, TextAlignmentOptions.Center);
                none.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
            }
            status.text = $"Đang nhận {game.ActiveQuests.Count} / {QuestBoard.MaxActive} việc   ·   Hoàn thành {game.CompletedQuests.Count}";
        }

        void AddCard(QuestDefinition q, bool taken)
        {
            var game = GameSession.EnsureInstance();
            var card = Box(list, "Quest " + q.Id, taken ? CardTaken : Card);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 116;
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.rectTransform.SetParent(card, false); icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f); icon.rectTransform.pivot = new Vector2(0, .5f);
            icon.rectTransform.anchoredPosition = new Vector2(14, 0); icon.rectTransform.sizeDelta = new Vector2(64, 64);
            icon.sprite = q.Item != null ? q.Item.Sprite : null; icon.enabled = icon.sprite != null; icon.preserveAspect = true; icon.raycastTarget = false;

            var head = Text(card, "Title", q.Title, 21, Gold); Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(92, -36), new Vector2(-190, -8));
            head.fontStyle = FontStyles.Bold;
            var who = Text(card, "Giver", "Người nhờ: " + QuestBoard.GiverName(q), 15, Dim); Place(who.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(92, -56), new Vector2(-190, -34));
            var body = Text(card, "Description", q.Description, 15, Cream); Place(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(92, 30), new Vector2(-190, -56));
            int have = q.Item != null ? game.Inventory.GetQuantity(q.Item.Id) : 0;
            var need = Text(card, "Need", $"Cần: {q.Amount} {q.Item?.DisplayName}  (đang có {have})", 15, have >= q.Amount ? Green : Red);
            Place(need.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(92, 6), new Vector2(-190, 30));
            var reward = Text(card, "Reward", $"+{q.RewardCoins} vàng\n+{q.RewardXp} XP", 17, Gold, TextAlignmentOptions.Right);
            Place(reward.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-180, -58), new Vector2(-14, -10));

            Button accept = null;
            if (taken)
            {
                var label = Text(card, "Taken", have >= q.Amount ? "ĐỦ ĐỒ · ĐEM ĐẾN\n" + QuestBoard.GiverName(q).ToUpperInvariant() : "ĐANG LÀM", 15, have >= q.Amount ? Green : Dim, TextAlignmentOptions.Center);
                Place(label.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-180, 10), new Vector2(-14, 52));
            }
            else
            {
                var b = Box(card, "Accept", Button); b.anchorMin = b.anchorMax = b.pivot = new Vector2(1, 0); b.anchoredPosition = new Vector2(-14, 12); b.sizeDelta = new Vector2(150, 40);
                accept = b.gameObject.AddComponent<Button>();
                var quest = q;
                accept.onClick.AddListener(() => AcceptQuest(quest));
                var t = Text(b, "Label", "NHẬN VIỆC", 17, Cream, TextAlignmentOptions.Center); Place(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                t.fontStyle = FontStyles.Bold;
            }
            Cards.Add((q, accept));
        }

        public bool AcceptQuest(QuestDefinition q)
        {
            bool ok = QuestBoard.Accept(q, out var reason);
            LastMessage = ok ? $"Đã nhận: {q.Title}. Mang đồ đến {QuestBoard.GiverName(q)}." : reason;
            toast.text = LastMessage; toast.color = ok ? Green : Red; toast.gameObject.SetActive(true); toastUntil = Time.unscaledTime + 3;
            Refresh();
            return ok;
        }
    }
}
