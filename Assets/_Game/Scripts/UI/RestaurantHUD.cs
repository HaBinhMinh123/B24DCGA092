using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.Restaurant
{
    [DisallowMultipleComponent]
    public sealed class RestaurantHUD : MonoBehaviour
    {
        [SerializeField] private RestaurantService service;
        [SerializeField] private Sprite coinIcon;
        [Tooltip("The HUD coin counter (HubMapUI keeps it in the village; its map is off indoors).")]
        [SerializeField] private TMP_Text villageCoins;
        [Header("Codex UI (2026-11-04): kitchen ledger for the menu, closing report for the end of service")]
        [SerializeField] private GameObject ledgerPrefab;
        [SerializeField] private GameObject closeReportPrefab;
        [Tooltip("Codex opening sign (Visual_RestaurantOpening): plays over the dining room when the restaurant opens.")]
        [SerializeField] private GameObject openingPrefab;
        private MineDemo.VFX.RestaurantOpeningDisplay opening;
        public bool OpeningPlaying => opening != null && opening.IsPlaying;
        public int OpeningsPlayed { get; private set; }
        private MineDemo.VFX.TavernLedger ledger;
        private MineDemo.VFX.FieldReport closeReport;
        private static readonly Color Panel = new Color(.17f, .11f, .08f, .94f), Border = new Color(.78f, .58f, .3f), Cream = new Color(1, .93f, .8f),
            Dim = new Color(.75f, .66f, .55f), Green = new Color(.45f, .9f, .45f), Red = new Color(1, .42f, .36f), Gold = new Color(1, .84f, .35f);
        [Tooltip("Codex shift HUD (Visual_RestaurantShift): replaces the old Service Sign at the top centre.")]
        [SerializeField] private GameObject shiftPrefab;
        [SerializeField, Min(.1f)] private float discardSeconds = .7f;
        private MineDemo.VFX.RestaurantShiftDisplay shift;
        public const float ShiftScale = .75f;
        public const float PourScale = .75f;
        public MineDemo.VFX.RestaurantShiftDisplay Shift => shift;
        private (ServiceState state, int seconds, int served, int income, int guests) shiftShown = (ServiceState.Closed, -1, -1, -1, -2);
        private RectTransform root, tickets, carryPanel, menuPanel, summaryPanel, toastPanel;
        private TextMeshProUGUI signTitle, signStats, toastText, summaryText, openLabel, carryName;
        private Image timerFill, openButtonImage, carryIcon, discardFill;
        private float discardHeld;
        private Button openButton;
        private readonly List<(RecipeDefinition recipe, TextMeshProUGUI ingredients, TextMeshProUGUI portions, TextMeshProUGUI toggle, Image toggleImage)> rows =
            new List<(RecipeDefinition, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, Image)>();
        private float toastUntil;

        public bool MenuOpen => (menuPanel != null && menuPanel.gameObject.activeSelf) || (ledger != null && ledger.gameObject.activeSelf);
        public bool SummaryOpen => (summaryPanel != null && summaryPanel.gameObject.activeSelf) || (closeReport != null && closeReport.gameObject.activeSelf);
        public bool UsesLedger => ledger != null;
        public bool UsesCloseReport => closeReport != null;
        public MineDemo.VFX.TavernLedger Ledger => ledger;
        public MineDemo.VFX.FieldReport CloseReport => closeReport;
        public int TicketCount => tickets != null ? tickets.childCount : 0;
        public string SignText => shift != null ? shift.stateTitle.text : signTitle != null ? signTitle.text : null;
        public bool UsesShiftHud => shift != null;
        public bool CarryPanelShown => carryPanel != null && carryPanel.gameObject.activeSelf;
        public string LastToast => toastText != null ? toastText.text : null;

        private void Start()
        {
            var player = service.Player;
            Build();
            service.Changed += Refresh;
            service.Message += Toast;
            service.MenuRequested += OpenMenu;
            service.PourStarted += OpenPour;
            var game = Progression.GameSession.EnsureInstance(); game.CoinsChanged += RefreshCoins; RefreshCoins();
            Refresh();
        }

        private void OnDestroy()
        {
            if (service == null) return;
            service.Changed -= Refresh; service.Message -= Toast; service.MenuRequested -= OpenMenu; service.PourStarted -= OpenPour;
            if (Progression.GameSession.Instance != null) Progression.GameSession.Instance.CoinsChanged -= RefreshCoins;
        }

        private void RefreshCoins() { if (villageCoins != null && Progression.GameSession.Instance != null) villageCoins.text = Progression.GameSession.Instance.CurrentCoins.ToString("N0") + " vàng"; }

        private RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool border = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = color;
            if (border) { var o = go.AddComponent<Outline>(); o.effectColor = Border; o.effectDistance = new Vector2(2, -2); }
            return rt;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 position, Vector2 box, bool bold = false)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = box;
            var t = go.AddComponent<TextMeshProUGUI>();
            if (service.Font != null) t.font = service.Font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        private Image Icon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = new Vector2(size, size);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        private Button ButtonBox(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action, out TextMeshProUGUI label)
        {
            var rt = Box(parent, "Button " + text, anchor, position, size, color);
            var button = rt.gameObject.AddComponent<Button>(); button.onClick.AddListener(action);
            label = Label(rt, text, 18, Cream, TextAlignmentOptions.Center, new Vector2(.5f, .5f), Vector2.zero, size, true);
            return button;
        }

        private void Build()
        {
            var canvasGo = new GameObject("Restaurant HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            root = (RectTransform)canvasGo.transform;
            var top = new Vector2(.5f, 1);

            var sign = Box(root, "Service Sign", top, new Vector2(0, -12), new Vector2(380, 74), Panel);
            signTitle = Label(sign, "", 24, Green, TextAlignmentOptions.Center, top, new Vector2(0, -6), new Vector2(370, 30), true);
            var track = Box(sign, "Timer", top, new Vector2(0, -38), new Vector2(330, 9), new Color(.32f, .24f, .17f), false);
            timerFill = Box(track, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(330, 9), Gold, false).GetComponent<Image>();
            signStats = Label(sign, "", 15, Cream, TextAlignmentOptions.Center, top, new Vector2(0, -50), new Vector2(370, 22));
            if (coinIcon != null) Icon(sign, coinIcon, new Vector2(0, 1), new Vector2(10, -48), 20);
            if (shiftPrefab != null)
            {
                var go = Instantiate(shiftPrefab, root, false); go.name = "Restaurant Shift";
                shift = go.GetComponentInChildren<MineDemo.VFX.RestaurantShiftDisplay>(true);
                var shiftRect = (RectTransform)go.transform; shiftRect.localScale = Vector3.one * ShiftScale; shiftRect.anchoredPosition = new Vector2(0, -12);
                if (shift != null) sign.gameObject.SetActive(false); else Destroy(go);
                if (shift != null) foreach (var stat in new TMP_Text[] { shift.servedValue, shift.incomeValue })
                    if (stat != null && stat.transform.parent != null && stat.transform.parent != shift.transform) stat.transform.parent.gameObject.SetActive(false);
                if (shift != null) RoomForPixelText(shift);
            }

            tickets = new GameObject("Tickets", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            tickets.SetParent(root, false); tickets.anchorMin = tickets.anchorMax = tickets.pivot = top; tickets.anchoredPosition = new Vector2(0, shift != null ? -12 - 164 * ShiftScale - 12 : -94); tickets.sizeDelta = new Vector2(620, 86);
            var layout = tickets.GetComponent<HorizontalLayoutGroup>(); layout.spacing = 6; layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            if (ordersPrefab != null)
            {
                var go = Instantiate(ordersPrefab, root, false); go.name = "Restaurant Orders";
                orders = go.GetComponentInChildren<MineDemo.VFX.RestaurantOrdersDisplay>(true);
                if (orders != null) tickets.gameObject.SetActive(false); else Destroy(go);
                if (orders != null && go.transform is RectTransform holder)
                {
                    holder.anchorMin = holder.anchorMax = holder.pivot = Vector2.one;
                    holder.anchoredPosition = new Vector2(-16, -112);
                }
            }

            carryPanel = Box(root, "Carried", new Vector2(1, 0), new Vector2(-14, 14), new Vector2(214, 64), Panel);
            carryIcon = Icon(carryPanel, null, new Vector2(0, .5f), new Vector2(8, 0), 48);
            carryName = Label(carryPanel, "", 15, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(62, -6), new Vector2(146, 22), true);
            carryName.enableAutoSizing = true; carryName.fontSizeMin = 10; carryName.fontSizeMax = 15;
            Label(carryPanel, "Giữ [G] để bỏ", 13, Dim, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(62, -28), new Vector2(146, 18));
            var dropTrack = Box(carryPanel, "Drop", new Vector2(0, 0), new Vector2(62, 8), new Vector2(140, 7), new Color(.32f, .24f, .17f), false);
            discardFill = Box(dropTrack, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(0, 7), Red, false).GetComponent<Image>();
            carryPanel.gameObject.SetActive(false);

            toastPanel = Box(root, "Message", new Vector2(.5f, 0), new Vector2(0, 96), new Vector2(520, 34), new Color(.1f, .07f, .05f, .85f), false);
            toastText = Label(toastPanel, "", 17, Cream, TextAlignmentOptions.Center, new Vector2(.5f, .5f), Vector2.zero, new Vector2(510, 30));
            toastPanel.gameObject.SetActive(false);

            BuildMenu();
            BuildSummary();
            BuildPour();
            BuildCodexPanels();
        }

        private static void RoomForPixelText(MineDemo.VFX.RestaurantShiftDisplay view)
        {
            if (view.units != null) view.units.gameObject.SetActive(false);
            var description = view.stateDescription;
            var card = description != null ? description.transform.parent as RectTransform : null;
            if (card == null || card == view.transform) return;
            const float more = 44;
            card.sizeDelta += new Vector2(0, more); card.anchoredPosition -= new Vector2(0, more / 2);
            foreach (Transform child in card)
            {
                if (!(child is RectTransform r) || child == description.transform) continue;
                if (child.name == "Shadow" || child.name == "Brass outline" || child.name == "Walnut" || child.name == "Leather") r.sizeDelta += new Vector2(0, more);
                else if (!child.name.StartsWith("End pin")) r.anchoredPosition += new Vector2(0, more / 2);
            }
            var d = description.rectTransform; d.sizeDelta += new Vector2(0, more - 8);
            d.anchoredPosition -= new Vector2(0, 8);
        }

        private void BuildMenu()
        {
            var center = new Vector2(.5f, .5f);
            menuPanel = Box(root, "Menu Panel", center, new Vector2(0, 0), new Vector2(700, 40 + 78 + 64 * service.Recipes.Count + 66), Panel);
            Label(menuPanel, "THỰC ĐƠN HÔM NAY", 28, Gold, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(600, 36), true);
            Label(menuPanel, "Chọn món để bán. Nguyên liệu lấy từ túi đồ, rồi kho thực phẩm của nhà hàng.", 15, Dim, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -46), new Vector2(640, 22));
            ButtonBox(menuPanel, "X", new Vector2(1, 1), new Vector2(-10, -10), new Vector2(36, 36), new Color(.45f, .2f, .15f), CloseMenu, out _);
            float y = -78;
            foreach (var r in service.Recipes)
            {
                var row = Box(menuPanel, "Row " + r.Id, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(660, 62), new Color(.26f, .18f, .12f), false);
                Icon(row, r.Dish, new Vector2(0, .5f), new Vector2(8, 0), 52);
                Label(row, r.DisplayName, 19, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(70, -4), new Vector2(300, 24), true);
                var ingredients = Label(row, "", 14, Dim, TextAlignmentOptions.Left, new Vector2(0, 0), new Vector2(70, 4), new Vector2(380, 30));
                ingredients.textWrappingMode = TextWrappingModes.Normal;
                Label(row, r.IsDrink ? $"{r.Price} vàng / ly" : $"{r.CookSeconds:0} giây · {r.Price} vàng", 15, Gold, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(330, -6), new Vector2(150, 22));
                var portions = Label(row, "", 15, Cream, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-140, -6), new Vector2(100, 22));
                var recipe = r;
                var toggle = ButtonBox(row, "", new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(124, 40), new Color(.25f, .45f, .22f), () => service.SetOnMenu(recipe, !service.OnMenu(recipe)), out var toggleLabel);
                rows.Add((r, ingredients, portions, toggleLabel, toggle.GetComponent<Image>()));
                y -= 64;
            }
            openButton = ButtonBox(menuPanel, "MỞ CỬA", new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(300, 46), new Color(.25f, .5f, .22f), OpenRestaurant, out openLabel);
            openButtonImage = openButton.GetComponent<Image>();
            menuPanel.gameObject.SetActive(false);
        }

        private void BuildCodexPanels()
        {
            if (ledgerPrefab != null)
            {
                var go = Instantiate(ledgerPrefab, transform); go.name = "Tavern Ledger"; go.SetActive(false);
                ledger = go.GetComponentInChildren<MineDemo.VFX.TavernLedger>(true);
                if (ledger != null)
                {
                    ledger.recipes = LedgerRecipes();
                    ledger.Accepted += OnLedgerAccepted;
                    ledger.Closed += () => Block(SummaryOpen || PourOpen);
                }
            }
            if (closeReportPrefab != null)
            {
                var go = Instantiate(closeReportPrefab, transform); go.name = "Closing Report"; go.SetActive(false);
                closeReport = go.GetComponentInChildren<MineDemo.VFX.FieldReport>(true);
                if (closeReport != null) closeReport.Closed += () => { service.CloseSummary(); Block(MenuOpen || PourOpen); };
            }
        }

        private Dictionary<string, int> PantryCounts()
        {
            var counts = new Dictionary<string, int>();
            foreach (var r in service.Recipes)
                foreach (var i in r.Ingredients)
                    if (i.resource != null) counts[i.resource.Id] = service.PracticeOnly?99:RestaurantService.Have(i.resource);
            return counts;
        }

        public void AcceptPlan(IReadOnlyDictionary<string, int> portions) => OnLedgerAccepted(portions);
        private void OnLedgerAccepted(IReadOnlyDictionary<string, int> portions)
        {
            if (ledger != null) ledger.gameObject.SetActive(false);
            if (service.TooEarly) { Toast(RestaurantService.TooEarlyText); Block(false); return; }
            if(!service.SetPlan(portions))
            {
                if (ledger != null && service.State == ServiceState.Closed) { ledger.Open(PantryCounts(), portions); Block(true); }
                else Block(false);
                return;
            }
            if (!service.Open()) { Toast(service.OpenFailureReason); Block(false); return; }
            PlayOpening();
            Block(SummaryOpen || PourOpen);
        }

        private void PlayOpening()
        {
            if (openingPrefab == null) return;
            if (opening == null)
            {
                var go = Instantiate(openingPrefab, transform); go.name = "Restaurant Opening";
                opening = go.GetComponentInChildren<MineDemo.VFX.RestaurantOpeningDisplay>(true);
                if (opening == null) return;
            }
            opening.gameObject.SetActive(true);
            opening.transform.SetAsLastSibling();
            opening.Play("MỞ CỬA", "Bếp đã ấm • Mời khách vào quán");
            OpeningsPlayed++;
        }
        private void ShowCloseReport()
        {
            var best = service.Recipes.Where(r => service.Sold(r) > 0).OrderByDescending(service.Sold).FirstOrDefault();
            var days = RestaurantService.History.Select(h => new MineDemo.VFX.FieldReport.Day { label = "N" + h.day, income = h.income, expense = h.expense }).ToArray();
            int day = RestaurantService.History.Count > 0 ? RestaurantService.History[RestaurantService.History.Count - 1].day : 1;
            closeReport.ShowService($"Ngày {day} · {MineDemo.UI.HudController.Weekday(day)}", service.Served, service.Lost, service.Wasted, service.Income, service.Tips,
                service.Expenses, best != null ? best.DisplayName : null, best != null ? best.Dish : null, best != null ? service.Sold(best) : 0, days);
            closeReport.transform.SetAsLastSibling();
        }

        private void BuildSummary()
        {
            summaryPanel = Box(root, "Summary Panel", new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(440, 300), Panel);
            Label(summaryPanel, "KẾT THÚC CA", 28, Gold, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(400, 36), true);
            summaryText = Label(summaryPanel, "", 19, Cream, TextAlignmentOptions.Left, new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(360, 170));
            summaryText.textWrappingMode = TextWrappingModes.Normal;
            ButtonBox(summaryPanel, "ĐÓNG", new Vector2(.5f, 0), new Vector2(0, 16), new Vector2(200, 44), new Color(.45f, .3f, .15f), () => { service.CloseSummary(); }, out _);
            summaryPanel.gameObject.SetActive(false);
        }

        private RectTransform pourPanel, beerFill, foamFill;
        private TextMeshProUGUI pourResult, pourShare;
        private float pourCloseAt = -1;
        private const float GlassHeight = 230, GlassWidth = 112;
        private MineDemo.VFX.BeerPourDisplay beerDisplay;
        public bool UsesCodexPour => beerDisplay != null;
        public bool PourOpen => pourPanel != null && pourPanel.gameObject.activeSelf;
        public string PourResultText => pourResult != null ? pourResult.text : null;
        public System.Func<bool> HoldSource { get; set; }

        private void BuildPour()
        {
            var codexPour = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.beerPour : null;
            if (codexPour != null)
            {
                pourPanel = new GameObject("Beer Pour", typeof(RectTransform)).GetComponent<RectTransform>();
                pourPanel.SetParent(root, false); pourPanel.anchorMin = pourPanel.anchorMax = new Vector2(1, 1); pourPanel.pivot = new Vector2(.5f, 1);
                pourPanel.anchoredPosition = new Vector2(-360, -146); pourPanel.sizeDelta = new Vector2(400, 440);
                beerDisplay = Instantiate(codexPour, pourPanel, false).GetComponent<MineDemo.VFX.BeerPourDisplay>();
                var shown = (RectTransform)beerDisplay.transform;
                shown.anchorMin = shown.anchorMax = shown.pivot = new Vector2(.5f, 1); shown.anchoredPosition = Vector2.zero; shown.localScale = Vector3.one * PourScale;
                var hint = Box(pourPanel, "Pour Help", new Vector2(.5f, 1), new Vector2(0, -shown.rect.height * PourScale - 8), new Vector2(390, 34), new Color(.1f, .07f, .05f, .9f), false);
                Label(hint, "Giữ [Space] / chuột trái để rót · thả để bọt lắng · [Esc] bỏ ly", 13, Cream, TextAlignmentOptions.Center, new Vector2(.5f, .5f), Vector2.zero, new Vector2(384, 30));
                pourResult = Label(pourPanel, "", 1, Color.clear, TextAlignmentOptions.Center, new Vector2(.5f, 0), Vector2.zero, new Vector2(10, 10));
                pourPanel.gameObject.SetActive(false);
                return;
            }
            pourPanel = Box(root, "Beer Pour", new Vector2(1, .5f), new Vector2(-160, 20), new Vector2(300, 420), Panel);
            Label(pourPanel, "RÓT BIA", 26, Gold, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(280, 34), true);
            var glass = Box(pourPanel, "Glass", new Vector2(.5f, 1), new Vector2(-40, -54), new Vector2(GlassWidth, GlassHeight), new Color(.12f, .14f, .16f, .9f));
            beerFill = Box(glass, "Beer", new Vector2(.5f, 0), Vector2.zero, new Vector2(GlassWidth - 8, 0), new Color(.93f, .62f, .16f), false);
            foamFill = Box(glass, "Foam", new Vector2(.5f, 0), Vector2.zero, new Vector2(GlassWidth - 8, 0), new Color(1, .97f, .88f), false);
            Box(glass, "Line 80", new Vector2(.5f, 0), new Vector2(0, GlassHeight * .8f), new Vector2(GlassWidth + 16, 3), Gold, false);
            Label(pourPanel, "— 80% bia", 14, Gold, TextAlignmentOptions.Left, new Vector2(.5f, 1), new Vector2(70, -54 - GlassHeight * .2f + 9), new Vector2(110, 18));
            Label(pourPanel, "  20% bọt", 14, Cream, TextAlignmentOptions.Left, new Vector2(.5f, 1), new Vector2(70, -54 - GlassHeight * .1f + 9), new Vector2(110, 18));
            pourShare = Label(pourPanel, "", 15, Cream, TextAlignmentOptions.Left, new Vector2(.5f, 1), new Vector2(70, -170), new Vector2(110, 60));
            pourShare.textWrappingMode = TextWrappingModes.Normal;
            var help = Label(pourPanel, "Giữ [Space] / chuột trái để rót.\nGiữ càng lâu bọt dâng càng nhanh;\nthả ra để bọt lắng xuống.\n[Esc] bỏ ly.", 14, Dim, TextAlignmentOptions.Center,
                new Vector2(.5f, 0), new Vector2(0, 50), new Vector2(280, 80));
            help.textWrappingMode = TextWrappingModes.Normal;
            pourResult = Label(pourPanel, "", 24, Green, TextAlignmentOptions.Center, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(280, 32), true);
            pourPanel.gameObject.SetActive(false);
        }

        private void OpenPour()
        {
            pourPanel.gameObject.SetActive(true); pourResult.text = ""; pourCloseAt = -1;
            if (beerDisplay != null) beerDisplay.Show();
            Block(true);
            DrawPour(service.ActivePour);
        }

        private void ClosePour() { pourPanel.gameObject.SetActive(false); pourCloseAt = -1; Block(MenuOpen || SummaryOpen); }

        private void UpdatePour()
        {
            if (!PourOpen) return;
            if (pourCloseAt >= 0) { if (Time.unscaledTime >= pourCloseAt) ClosePour(); return; }
            var pour = service.ActivePour;
            if (pour == null) { ClosePour(); return; }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { service.CancelPour(); ClosePour(); return; }
            bool held = HoldSource != null ? HoldSource() :
                (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) || (Mouse.current != null && Mouse.current.leftButton.isPressed);
            pour.Tick(Time.deltaTime, held);
            DrawPour(pour);
            if (beerDisplay != null) beerDisplay.SetFill(pour.Beer, pour.Foam, held && !pour.Full);
            if (!pour.Full) return;
            service.CompletePour();
            var grade = service.LastPourGrade;
            pourResult.text = BeerPour.Label(grade);
            pourResult.color = grade == PourGrade.Perfect ? Gold : grade == PourGrade.Good ? Green : Red;
            if (beerDisplay != null) beerDisplay.ShowResult(BeerPour.Label(grade));
            pourCloseAt = Time.unscaledTime + (beerDisplay != null ? 1.6f : 1.2f);
        }

        private void DrawPour(BeerPour pour)
        {
            if (pour == null || beerFill == null) return;
            beerFill.sizeDelta = new Vector2(GlassWidth - 8, GlassHeight * pour.Beer);
            foamFill.anchoredPosition = new Vector2(0, GlassHeight * pour.Beer);
            foamFill.sizeDelta = new Vector2(GlassWidth - 8, GlassHeight * pour.Foam);
            pourShare.text = $"Bia {pour.Beer * 100:0}%\nBọt {pour.Foam * 100:0}%";
        }

        private RecipeDefinition[] LedgerRecipes() => service.Recipes
            .OrderByDescending(r => r.IsDrink || r.Ingredients.All(i => i.resource != null && RestaurantService.Have(i.resource) >= i.amount))
            .ThenBy(r => r.Price).ToArray();

        public void OpenMenu()
        {
            if (service.State != ServiceState.Closed) return;
            if(ledger!=null){ledger.recipes=LedgerRecipes();ledger.serviceNote=service.DailyBrief+(string.IsNullOrEmpty(MineDemo.World.ChapterOne.MenuHint)?"":"\n"+MineDemo.World.ChapterOne.MenuHint);}
            if (ledger != null) ledger.Open(PantryCounts(), service.PlanById);
            else menuPanel.gameObject.SetActive(true);
            Block(true);
            Refresh();
        }

        public void CloseMenu()
        {
            menuPanel.gameObject.SetActive(false);
            if (ledger != null) ledger.gameObject.SetActive(false);
            Block(SummaryOpen);
        }

        public void OpenRestaurant()
        {
            if (service.TooEarly) { Toast(RestaurantService.TooEarlyText); return; }
            if (!service.Open()) { Toast("Chưa đủ nguyên liệu cho món nào trong thực đơn."); return; }
            PlayOpening();
            CloseMenu();
        }

        private void Block(bool blocked)
        {
            var player = service.Player;
            if (player != null) player.SetGameplayBlocked(this, blocked);
        }

        private void Toast(string text)
        {
            toastText.text = text; toastPanel.gameObject.SetActive(true); toastUntil = Time.unscaledTime + 2.6f;
        }

        private void Update()
        {
            if (toastPanel != null && toastPanel.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastPanel.gameObject.SetActive(false);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && MenuOpen) CloseMenu();
            UpdatePour();
            if (service == null) return;
            UpdateDiscard();
            UpdateShift();
            if (orders != null) { orders.SetPourOpen(PourOpen); orders.SetCookingProgress(service.Cook01); }
            timerFill.rectTransform.sizeDelta = new Vector2(330 * (service.State == ServiceState.Open ? Mathf.Clamp01(service.TimeLeft / service.ServiceSeconds) : 0), 9);
            if (service.State == ServiceState.Open) signStats.text = StatsLine();
            if (service.Cooking != null && tickets.childCount > 0)
            {
                var bar = tickets.GetChild(0).Find("Bar/Fill") as RectTransform;
                if (bar != null) bar.sizeDelta = new Vector2(52 * service.Cook01, bar.sizeDelta.y);
            }
        }

        private void UpdateShift()
        {
            if (shift == null) return;
            var s = service.State;
            int seconds = s == ServiceState.Open ? Mathf.CeilToInt(Mathf.Max(0, service.TimeLeft)) : 0;
            int guests = s == ServiceState.Closing ? service.Customers.Count : -1;
            var now = (s, seconds, service.Served, service.Income, guests);
            if (now == shiftShown) return;
            shiftShown = now;
            var phase = s == ServiceState.Open ? MineDemo.VFX.RestaurantShiftDisplay.Phase.Open : s == ServiceState.Closing ? MineDemo.VFX.RestaurantShiftDisplay.Phase.Closing :
                        s == ServiceState.Summary ? MineDemo.VFX.RestaurantShiftDisplay.Phase.Summary : MineDemo.VFX.RestaurantShiftDisplay.Phase.Closed;
            shift.SetSnapshot(phase, service.TimeLeft, service.ServiceSeconds, service.Served, service.Income, guests);
        }

        private string StatsLine()
        {
            int m = Mathf.CeilToInt(service.TimeLeft);
            string time = service.State == ServiceState.Open ? $"{m / 60}:{m % 60:00} · " : "";
            return $"{time}Đã phục vụ {service.Served} · +{service.Income} vàng";
        }

        private void Refresh()
        {
            if (root == null) return;
            switch (service.State)
            {
                case ServiceState.Closed: signTitle.text = "ĐÓNG CỬA"; signTitle.color = Red; signStats.text = "Ra quầy ra món, bấm [F] để chọn thực đơn"; break;
                case ServiceState.Open: signTitle.text = "● ĐANG MỞ CỬA"; signTitle.color = Green; signStats.text = StatsLine(); break;
                case ServiceState.Closing: signTitle.text = "HẾT GIỜ · PHỤC VỤ NỐT KHÁCH"; signTitle.color = Gold; signStats.text = StatsLine(); break;
                case ServiceState.Summary: signTitle.text = "KẾT THÚC CA"; signTitle.color = Gold; signStats.text = StatsLine(); break;
            }
            RefreshTickets();
            if(service.State==ServiceState.Closed)signStats.text=service.DailyBrief;
            RefreshCarried();
            UpdateShift();
            foreach (var (recipe, ingredients, portions, toggle, toggleImage) in rows)
            {
                ingredients.text = recipe.IsDrink ? "Rót ở vòi bia (quầy nước)" : string.Join("  +  ", recipe.Ingredients.Select(i =>
                {
                    int have = RestaurantService.Have(i.resource);
                    string colour = have >= i.amount ? "#E8D9BF" : "#FF7A6A";
                    return $"<color={colour}>{i.amount}× {i.resource.DisplayName} (có {have})</color>";
                }));
                int n = service.Portions(recipe);
                portions.text = recipe.IsDrink ? "Luôn có" : n > 0 ? $"Đủ {n} phần" : "Thiếu đồ";
                portions.color = n > 0 ? Green : Red;
                bool on = service.OnMenu(recipe);
                toggle.text = on ? "ĐANG BÁN" : "KHÔNG BÁN";
                toggleImage.color = on ? new Color(.25f, .45f, .22f) : new Color(.35f, .27f, .22f);
            }
            if (openButton != null)
            {
                bool can = service.CanOpen;
                openButton.interactable = can;
                openButtonImage.color = can ? new Color(.25f, .5f, .22f) : new Color(.3f, .25f, .22f);
                int seconds = Mathf.RoundToInt(service.ServiceSeconds);
                openLabel.text = can ? $"MỞ CỬA ({seconds / 60} phút {seconds % 60:00})" : service.TooEarly ? "MỞ CỬA TỪ 19:00" : "THIẾU NGUYÊN LIỆU";
            }
            bool summary = service.State == ServiceState.Summary;
            if (summary && !SummaryOpen && closeReport != null) { ShowCloseReport(); Block(true); }
            else if (summary && !SummaryOpen)
            {
                summaryText.text = $"Khách đã phục vụ: <b>{service.Served}</b>\nKhách bỏ về: <b>{service.Lost}</b>\nThu nhập: <color=#FFD659><b>+{service.Income} vàng</b></color>\n   (trong đó tiền tip {service.Tips})" +
                                   (service.Wasted > 0 ? $"\nMón bỏ đi: {service.Wasted}" : "");
                summaryPanel.gameObject.SetActive(true);
                summaryText.text+=$"\nChi phí phục vụ: {service.Expenses}\nThực nhận: +{service.NetIncome} vàng\nChuỗi nhanh tốt nhất: {service.BestStreak}";
                Block(true);
            }
            else if (!summary && SummaryOpen) { summaryPanel.gameObject.SetActive(false); if (closeReport != null) closeReport.gameObject.SetActive(false); Block(MenuOpen); }
        }

        [Tooltip("Codex Visual_RestaurantOrders: the pending orders board, in place of the ticket row.")]
        [SerializeField] private GameObject ordersPrefab;
        private MineDemo.VFX.RestaurantOrdersDisplay orders;
        private readonly List<MineDemo.VFX.RestaurantOrdersDisplay.Order> orderRows = new List<MineDemo.VFX.RestaurantOrdersDisplay.Order>();
        public MineDemo.VFX.RestaurantOrdersDisplay Orders => orders;
        public IReadOnlyList<MineDemo.VFX.RestaurantOrdersDisplay.Order> OrderRows => orderRows;
        public bool OrdersShown => orders != null && orders.board != null && orders.board.activeInHierarchy;

        private void RefreshOrders()
        {
            orderRows.Clear();
            if (orders == null) return;
            var stages = new[] { MineDemo.VFX.RestaurantOrdersDisplay.Stage.Carrying, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Ready, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Pour,
                                 MineDemo.VFX.RestaurantOrdersDisplay.Stage.Cooking, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Waiting };
            var counts = new Dictionary<(RecipeDefinition, MineDemo.VFX.RestaurantOrdersDisplay.Stage), int>();
            void Add(RecipeDefinition r, MineDemo.VFX.RestaurantOrdersDisplay.Stage s, int n) { if (n > 0) counts[(r, s)] = (counts.TryGetValue((r, s), out int c) ? c : 0) + n; }
            foreach (var group in service.Customers.Where(c => c != null && c.WaitingForFood).GroupBy(c => c.Order))
            {
                var r = group.Key; int need = group.Count();
                int Take(int available) { int t = Mathf.Min(need, available); need -= t; return t; }
                Add(r, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Carrying, Take(service.Carrying(r) ? 1 : 0));
                if (r.IsDrink) { Add(r, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Pour, need); continue; }
                Add(r, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Ready, Take(service.Ready.Count(x => x == r)));
                Add(r, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Cooking, Take(service.Cooking == r ? 1 : 0));
                Add(r, MineDemo.VFX.RestaurantOrdersDisplay.Stage.Waiting, need);
            }
            foreach (var stage in stages)
                foreach (var kv in counts.Where(kv => kv.Key.Item2 == stage))
                    orderRows.Add(new MineDemo.VFX.RestaurantOrdersDisplay.Order
                    { recipeId = kv.Key.Item1.Id, name = kv.Key.Item1.DisplayName, icon = kv.Key.Item1.Dish, quantity = kv.Value, drink = kv.Key.Item1.IsDrink, stage = stage });
            orders.SetOrders(service.State == ServiceState.Open || service.State == ServiceState.Closing, orderRows);
            orders.SetCookingProgress(service.Cook01);
        }

        private void RefreshTickets()
        {
            RefreshOrders();
            for (int i = tickets.childCount - 1; i >= 0; i--) Destroy(tickets.GetChild(i).gameObject);
            tickets.DetachChildren();
            if (service.Cooking != null) Ticket(service.Cooking, "Đang nấu", new Color(.55f, .33f, .14f), true);
            foreach (var r in service.Queue) Ticket(r, "Chờ nấu", new Color(.3f, .22f, .16f), false);
            foreach (var r in service.Ready) Ticket(r, "Ở quầy", new Color(.22f, .42f, .2f), false);
            var drink = service.Drink;
            if (drink != null) for (int i = service.Carrying(drink) ? 1 : 0; i < service.DrinksWanted; i++) Ticket(drink, "Cần rót", new Color(.2f, .3f, .45f), false);
        }

        private void Ticket(RecipeDefinition r, string status, Color color, bool cooking)
        {
            if (tickets.childCount >= 9) return;
            var card = Box(tickets, "Ticket " + r.Id, new Vector2(.5f, 1), Vector2.zero, new Vector2(62, 84), color);
            Icon(card, r.Dish, new Vector2(.5f, 1), new Vector2(0, -4), 44);
            Label(card, status, 12, Cream, TextAlignmentOptions.Center, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(60, 16));
            if (!cooking) return;
            var bar = Box(card, "Bar", new Vector2(.5f, 0), new Vector2(0, 5), new Vector2(52, 7), new Color(.2f, .14f, .1f), false);
            Box(bar, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(52 * service.Cook01, 7), Gold, false);
        }

        private void RefreshCarried()
        {
            var r = service.Carried;
            carryPanel.gameObject.SetActive(r != null);
            if (r == null) return;
            carryIcon.sprite = r.Dish; carryIcon.enabled = r.Dish != null;
            carryName.text = (r.IsDrink ? "Đang cầm " : "Đang bưng ") + r.DisplayName.ToLowerInvariant();
        }

        public System.Func<bool> DiscardHoldSource;
        public float DiscardHold01 => Mathf.Clamp01(discardHeld / discardSeconds);
        private bool DiscardHeld()
        {
            if (DiscardHoldSource != null) return DiscardHoldSource();
            return (Keyboard.current != null && Keyboard.current.gKey.isPressed) || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
        }

        private void UpdateDiscard()
        {
            bool free = service.Carried != null && !MenuOpen && !SummaryOpen && !PourOpen && (service.Player == null || !service.Player.GameplayBlocked);
            if (free && DiscardHeld()) discardHeld += Time.deltaTime; else discardHeld = 0;
            if (discardHeld >= discardSeconds) { discardHeld = 0; service.Discard(); }
            if (discardFill != null) discardFill.rectTransform.sizeDelta = new Vector2(140 * DiscardHold01, 7);
        }
    }
}
