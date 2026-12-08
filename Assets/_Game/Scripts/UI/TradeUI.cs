using System;
using System.Collections.Generic;
using System.Linq;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using MineDemo.VFX;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class TradeUI : MonoBehaviour
    {
        public sealed class Offer
        {
            public ResourceDefinition item;
            public string comingSoon;
        }

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite coinIcon;
        private static readonly Color Panel = new Color(.17f, .11f, .08f, .95f), Row = new Color(.26f, .18f, .12f), Border = new Color(.78f, .58f, .3f),
            Cream = new Color(1, .93f, .8f), Dim = new Color(.75f, .66f, .55f), Green = new Color(.45f, .9f, .45f), Red = new Color(1, .42f, .36f), Gold = new Color(1, .84f, .35f);
        private RectTransform root, choicePanel, shopPanel, repairDock, shopRows, repairRows;
        private TextMeshProUGUI choiceTitle, choiceText, shopTitle, shopText, shopCoins, shopMessage, repairMessage;
        private readonly List<Button> choiceButtons = new List<Button>();
        private IReadOnlyList<Offer> offers = Array.Empty<Offer>();
        private ShopPanelUI dockedTo;
        private PlayerInputController player;

        public bool ChoiceOpen => choicePanel != null && choicePanel.gameObject.activeSelf || SmithChoiceOpen;
        public bool SmithChoiceOpen => smithView != null && smithView.gameObject.activeInHierarchy;
        public MineDemo.VFX.BlacksmithChoiceDisplay SmithView => smithView;
        private MineDemo.VFX.BlacksmithChoiceDisplay smithView;
        private Action[] smithActions;
        public void ShowBlacksmith(GameObject prefab, string title, string text, params (string label, string detail, Action action, bool available)[] options)
        {
            Build(); CloseAll();
            if (smithView == null)
            {
                var go = Instantiate(prefab, root, false); go.name = "Blacksmith Choice";
                var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = Vector2.zero;
                smithView = go.GetComponentInChildren<MineDemo.VFX.BlacksmithChoiceDisplay>(true);
                smithView.Bind();
                smithView.ChoiceRequested += i => { var a = smithActions; CloseAll(); if (a != null && i >= 0 && i < a.Length) a[i]?.Invoke(); };
                smithView.CloseRequested += CloseAll;
            }
            smithView.combinedWorkshop = options.Length < 2 || string.IsNullOrEmpty(options[1].label);
            smithActions = new Action[3];
            for (int i = 0; i < 3; i++)
            {
                bool has = i < options.Length;
                smithActions[i] = has ? options[i].action : null;
                smithView.choices[i].gameObject.SetActive(has && !string.IsNullOrEmpty(options[i].label));
                smithView.SetChoice(i, has ? options[i].label : "", has ? options[i].detail : "", has && options[i].available);
            }
            smithView.gameObject.SetActive(true);
            if (smithView.combinedWorkshop && options.Length > 0) { smithView.choiceLabels[0].text = options[0].label; smithView.choiceDetails[0].text = options[0].detail; }
            StackSmithChoices();
            smithView.Show(title, text);
            Block(true);
        }
        public bool ShopOpen => (shopPanel != null && shopPanel.gameObject.activeSelf) || StyledShopOpen;
        public bool RepairOpen => repairDock != null && repairDock.gameObject.activeSelf;
        public string ShopTitle => shopTitle != null ? shopTitle.text : null;
        public string LastMessage { get; private set; }
        public IReadOnlyList<Offer> Offers => offers;

        private PlayerInputController Player => player != null ? player : player = FindAnyObjectByType<PlayerInputController>();
        private GameSession Game => GameSession.EnsureInstance();

        private RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool border = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            if (border) { var o = go.AddComponent<Outline>(); o.effectColor = Border; o.effectDistance = new Vector2(2, -2); }
            return rt;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 position, Vector2 box, bool bold = false)
        {
            var rt = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = box;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        private Image Icon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, float size)
        {
            var rt = (RectTransform)new GameObject("Icon", typeof(RectTransform), typeof(Image)).transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = position; rt.sizeDelta = new Vector2(size, size);
            var image = rt.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; image.enabled = sprite != null;
            return image;
        }

        private Button ButtonBox(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, Color color, Action action, float fontSize = 17)
        {
            var rt = Box(parent, "Button " + text, anchor, position, size, color);
            var button = rt.gameObject.AddComponent<Button>(); button.onClick.AddListener(() => action());
            Label(rt, text, fontSize, Cream, TextAlignmentOptions.Center, new Vector2(.5f, .5f), Vector2.zero, size, true);
            return button;
        }

        private void Build()
        {
            if (root != null) return;
            if (font == null) font = FindAnyObjectByType<CharacterHud>(FindObjectsInactive.Include)?.GetComponentInChildren<TMP_Text>(true)?.font;
            var canvasGo = new GameObject("Trade Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            root = (RectTransform)canvasGo.transform;
            var c = new Vector2(.5f, .5f);

            choicePanel = Box(root, "Choice", c, new Vector2(0, 20), new Vector2(460, 270), Panel);
            choiceTitle = Label(choicePanel, "", 28, Gold, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(420, 36), true);
            choiceText = Label(choicePanel, "", 16, Dim, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -52), new Vector2(420, 44));
            ButtonBox(choicePanel, "X", new Vector2(1, 1), new Vector2(-10, -10), new Vector2(36, 36), new Color(.45f, .2f, .15f), CloseAll);
            choicePanel.gameObject.SetActive(false);
            if (smithView != null && smithView.gameObject.activeSelf) smithView.gameObject.SetActive(false);

            shopPanel = Box(root, "Shop", c, new Vector2(0, 0), new Vector2(720, 540), Panel);
            shopTitle = Label(shopPanel, "", 28, Gold, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(22, -12), new Vector2(460, 36), true);
            shopText = Label(shopPanel, "", 15, Dim, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(22, -50), new Vector2(660, 40));
            if (coinIcon != null) Icon(shopPanel, coinIcon, new Vector2(1, 1), new Vector2(-170, -16), 26);
            shopCoins = Label(shopPanel, "", 20, Gold, TextAlignmentOptions.Left, new Vector2(1, 1), new Vector2(-62, -14), new Vector2(104, 30), true);
            ButtonBox(shopPanel, "X", new Vector2(1, 1), new Vector2(-10, -10), new Vector2(36, 36), new Color(.45f, .2f, .15f), CloseAll);
            shopRows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            shopRows.SetParent(shopPanel, false); shopRows.anchorMin = shopRows.anchorMax = shopRows.pivot = new Vector2(.5f, 1); shopRows.anchoredPosition = new Vector2(0, -104); shopRows.sizeDelta = new Vector2(680, 400);
            shopMessage = Label(shopPanel, "", 16, Cream, TextAlignmentOptions.Center, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(680, 24));
            shopPanel.gameObject.SetActive(false);

            repairDock = Box(root, "Repair", new Vector2(1, .5f), new Vector2(-8, -20), new Vector2(186, 340), Panel);
            Label(repairDock, "SỬA VŨ KHÍ", 19, Gold, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(170, 26), true);
            Label(repairDock, "Mỗi phát bắn, nhát chém tốn 1 độ bền.", 12, Dim, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(0, -34), new Vector2(170, 32));
            repairRows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            repairRows.SetParent(repairDock, false); repairRows.anchorMin = repairRows.anchorMax = repairRows.pivot = new Vector2(.5f, 1); repairRows.anchoredPosition = new Vector2(0, -70); repairRows.sizeDelta = new Vector2(176, 240);
            repairMessage = Label(repairDock, "", 12, Cream, TextAlignmentOptions.Center, new Vector2(.5f, 0), new Vector2(0, 6), new Vector2(176, 30));
            repairDock.gameObject.SetActive(false);
        }

        public void ShowChoice(string title, string text, params (string label, Action action)[] options)
        {
            Build(); CloseAll();
            choiceTitle.text = title; choiceText.text = text;
            foreach (var b in choiceButtons) Destroy(b.gameObject);
            choiceButtons.Clear();
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                choiceButtons.Add(ButtonBox(choicePanel, option.label, new Vector2(.5f, 1), new Vector2(0, -110 - 64 * i), new Vector2(360, 52), new Color(.36f, .25f, .14f), () => { CloseAll(); option.action(); }, 19));
            }
            choicePanel.gameObject.SetActive(true);
            Block(true);
        }

        public void ShowShop(string title, string text, IReadOnlyList<Offer> items)
        {
            Build(); CloseAll();
            shopTitle.text = title; shopText.text = text; offers = items; shopMessage.text = "";
            if (OpenStyledShop(title)) { Block(true); return; }
            shopPanel.gameObject.SetActive(true);
            Block(true);
            RefreshShop();
        }

        public static string Describe(ResourceDefinition r)
        {
            var parts = new List<string>();
            parts.Add($"{r.Weight:0.##} kg · cấp {r.MinimumCharacterLevel}");
            if (r.IsTool) parts.Add(r.MaxDurability > 0 ? $"Vũ khí cầm tay · độ bền {r.MaxDurability}" : "Vũ khí cầm tay");
            if (r.Wear == WearSlot.Clothes) parts.Add("Áo giáp");
            if (r.Wear == WearSlot.Head) parts.Add("Mũ");
            if (r.Wear == WearSlot.Legs) parts.Add("Quần");
            if (r.Wear == WearSlot.Feet) parts.Add("Giày");
            if (r.Wear == WearSlot.Jewelry) parts.Add("Trang sức ma pháp");
            if (r.DamageReduction > 0) parts.Add($"giảm {r.DamageReduction * 100:0}% sát thương nhận vào");
            if (r.CarryBonus > 0) parts.Add($"+{r.CarryBonus:0.#} kg mang vác");
            if (r.SpeedBonus > 0) parts.Add($"+{r.SpeedBonus * 100:0}% tốc chạy");
            return string.Join(" · ", parts);
        }

        public bool Owns(ResourceDefinition r) => Game.Inventory.Owns(r);

        public bool Buy(ResourceDefinition r)
        {
            var game = Game;
            if (r == null || r.BuyPrice <= 0) return false;
            if (!ShopOpen || !offers.Any(o => o.item == r)) return Say("Món này không có trong cửa hàng đang mở.");
            if (r.IsWearable && !FindObjectsByType<MineDemo.World.TravelingMerchant>(FindObjectsSortMode.None).Any(m => m.CanSell(r)))
                return Say("Trang phục và phụ kiện chỉ bán ở thương nhân vào ngày 3, 6, 9…");
            if (game.Level.Level < r.MinimumCharacterLevel) return Say($"Cần nhân vật cấp {r.MinimumCharacterLevel}.");
            if (Owns(r) && (r.IsTool || r.IsWearable)) return Say("Bạn đã có " + r.DisplayName + ".");
            if (game.CurrentCoins < r.BuyPrice) return Say("Không đủ vàng.");
            if (game.Inventory.Add(r, 1) != 1) return Say("Túi đầy, dọn bớt đồ rồi quay lại.");
            game.SpendCoins(r.BuyPrice); game.NotifyCoinsChanged();
            game.Wear.Restore(r);
            string worn = r.IsWearable && game.Inventory.TryWearFromBag(r, out _) ? " và mặc vào" : "";
            Say($"Đã mua {r.DisplayName}{worn} (−{r.BuyPrice} vàng).");
            RefreshShop();
            return true;
        }

        private bool Say(string text)
        {
            LastMessage = text;
            if (StyledShopOpen) styledView.statusText.text = text;
            if (shopMessage != null) shopMessage.text = text;
            if (repairMessage != null && RepairOpen) repairMessage.text = text;
            if (RepairWindowOpen) { var price = RepairChild<TMP_Text>("Price"); if (price != null && text.StartsWith("Không")) price.text = text; }
            return false;
        }

        private void RefreshShop()
        {
            if (StyledShopOpen) { RefreshStyled(); return; }
            if (!ShopOpen) return;
            shopCoins.text = Game.CurrentCoins.ToString("N0");
            for (int i = shopRows.childCount - 1; i >= 0; i--) Destroy(shopRows.GetChild(i).gameObject);
            shopRows.DetachChildren();
            float y = 0;
            foreach (var offer in offers)
            {
                var row = Box(shopRows, "Row", new Vector2(.5f, 1), new Vector2(0, -y), new Vector2(680, 62), Row, false);
                y += 68;
                if (offer.item == null)
                {
                    Label(row, offer.comingSoon, 19, Dim, TextAlignmentOptions.Left, new Vector2(0, .5f), new Vector2(70, 0), new Vector2(420, 26), true);
                    Label(row, "SẮP CÓ", 16, Dim, TextAlignmentOptions.Center, new Vector2(1, .5f), new Vector2(-20, 0), new Vector2(120, 26), true);
                    continue;
                }
                var r = offer.item;
                Icon(row, r.Sprite, new Vector2(0, .5f), new Vector2(8, 0), 50);
                Label(row, r.DisplayName, 19, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(70, -4), new Vector2(360, 24), true);
                Label(row, Describe(r), 13, Dim, TextAlignmentOptions.Left, new Vector2(0, 0), new Vector2(70, 4), new Vector2(420, 30));
                bool owned = Owns(r) && (r.IsTool || r.IsWearable);
                bool afford = Game.CurrentCoins >= r.BuyPrice;
                Label(row, r.BuyPrice + " vàng", 17, afford ? Gold : Red, TextAlignmentOptions.Right, new Vector2(1, .5f), new Vector2(-150, 0), new Vector2(100, 24), true);
                var button = ButtonBox(row, owned ? "ĐÃ CÓ" : "MUA", new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(124, 42),
                    owned ? new Color(.3f, .25f, .22f) : afford ? new Color(.25f, .5f, .22f) : new Color(.35f, .27f, .22f), () => Buy(r));
                button.interactable = !owned;
            }
        }

        private CommercePanelDisplay styledBuy, styledSell, styledView;
        private readonly List<ResourceDefinition> styledItems = new List<ResourceDefinition>();
        public bool StyledShopOpen => styledView != null && styledView.gameObject.activeInHierarchy;
        public bool Selling => StyledShopOpen && styledView.selling;
        public CommercePanelDisplay StyledView => StyledShopOpen ? styledView : null;
        private string styledTitle;

        private CommercePanelDisplay StyledPanel(bool sell)
        {
            if (sell ? styledSell != null : styledBuy != null) return sell ? styledSell : styledBuy;
            var lib = FeedbackUILibrary.Instance; var prefab = lib == null ? null : sell ? lib.sellShop : lib.buyShop;
            if (prefab == null) return null;
            var go = Instantiate(prefab, root, false); go.name = sell ? "Woodland Sell Shop" : "Woodland Buy Shop";
            var view = go.GetComponentInChildren<CommercePanelDisplay>(true);
            view.TransactionRequested += (index, quantity) => StyledTransaction(index, quantity);
            view.ModeRequested += selling => SwitchStyled(selling);
            view.CloseRequested += CloseAll;
            view.gameObject.SetActive(false);
            if (sell) styledSell = view; else styledBuy = view;
            return view;
        }

        private bool OpenStyledShop(string title)
        {
            styledTitle = title;
            var view = StyledPanel(false);
            if (view == null) return false;
            shopPanel.gameObject.SetActive(false);
            ShowStyled(view);
            return true;
        }

        private void SwitchStyled(bool sell)
        {
            var next = StyledPanel(sell); if (next == null || next == styledView) return;
            if (styledView != null) styledView.gameObject.SetActive(false);
            ShowStyled(next);
        }

        private void ShowStyled(CommercePanelDisplay view)
        {
            view.gameObject.SetActive(false);
            styledView = view;
            ShopMenu.Bind(view, StyledItems(view.selling));
            foreach (var t in view.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Title" && styledTitle != null) t.text = styledTitle;
            view.gameObject.SetActive(true);
            view.coinsText.text = Game.CurrentCoins.ToString("N0");
        }

        private CommercePanelDisplay.Item[] StyledItems(bool sell)
        {
            var list = new List<CommercePanelDisplay.Item>(); styledItems.Clear();
            var theme = UiTheme.Instance; var game = Game;
            Sprite IconOf(ResourceDefinition r) => theme != null ? theme.IconFor(r) : r.Sprite;
            if (!sell)
                foreach (var offer in offers)
                {
                    if (offer.item == null)
                    {
                        styledItems.Add(null);
                        list.Add(new CommercePanelDisplay.Item { name = offer.comingSoon, description = "Đang được chuẩn bị.", status = "Sắp có", available = false, quantityLimit = 0 });
                        continue;
                    }
                    var r = offer.item; bool owned = Owns(r) && (r.IsTool || r.IsWearable); bool afford = game.CurrentCoins >= r.BuyPrice;
                    styledItems.Add(r);
                    list.Add(new CommercePanelDisplay.Item
                    {
                        name = r.DisplayName, description = Describe(r), icon = IconOf(r), unitPrice = r.BuyPrice,
                        category = r.IsTool ? "Vũ khí" : r.IsWearable ? "Trang bị" : "Vật phẩm", attributes = Describe(r), weight = $"{r.Weight:0.##} kg",
                        available = !owned && afford, quantityLimit = owned ? 0 : r.MaxStack > 1 ? Mathf.Clamp(game.CurrentCoins / Mathf.Max(1, r.BuyPrice), 1, r.MaxStack) : 1,
                        status = owned ? "Đã có" : !afford ? "Không đủ vàng" : r.MaxStack > 1 ? $"Còn hàng · có {game.Inventory.GetQuantity(r.Id)}" : "Còn hàng"
                    });
                }
            else
            {
                var seen = new HashSet<ResourceDefinition>();
                for (int i = 0; i < game.Inventory.Capacity; i++)
                {
                    var r = game.Inventory.GetSlot(i)?.Resource;
                    if (r == null || r.SellingPrice <= 0 || r.IsTool || !seen.Add(r)) continue;
                    int have = game.Inventory.GetQuantity(r.Id);
                    styledItems.Add(r);
                    list.Add(new CommercePanelDisplay.Item
                    {
                        name = r.DisplayName, description = Describe(r).Length > 0 ? Describe(r) : "Lái buôn mua lại món này.", icon = IconOf(r), unitPrice = r.SellingPrice,
                        category = "Trong balo", attributes = "", weight = $"{r.Weight:0.##} kg", available = have > 0, quantityLimit = have, status = "Có " + have
                    });
                }
            }
            return list.ToArray();
        }

        private void StyledTransaction(int index, int quantity)
        {
            if (styledView == null || index < 0 || index >= styledItems.Count || styledItems[index] == null) return;
            var r = styledItems[index];
            if (!styledView.selling) { for (int i = 0; i < Mathf.Max(1, quantity); i++) if (!Buy(r)) break; }
            else Sell(r, quantity);
            RefreshStyled();
        }

        public bool Sell(ResourceDefinition r, int quantity)
        {
            var game = Game;
            if (r == null || r.SellingPrice <= 0 || r.IsTool) return Say("Lái buôn không mua món này.");
            quantity = Mathf.Min(quantity, game.Inventory.GetQuantity(r.Id));
            if (quantity <= 0) return Say("Balo không còn " + r.DisplayName + ".");
            int earned = r.SellingPrice * quantity;
            if (!game.CanCreditCoins(earned) || !game.Inventory.TryRemove(r, quantity)) return Say("Không bán được lúc này.");
            game.CreditCoins(earned);
            Say("Đã bán " + quantity + " " + r.DisplayName + " (+" + earned + " vàng).");
            return true;
        }

        private void RefreshStyled()
        {
            if (!StyledShopOpen) return;
            string message = LastMessage; int keep = styledView.SelectedIndex;
            var items = StyledItems(styledView.selling);
            bool grows = items.Length > styledView.itemButtons.Length;
            if (grows) styledView.gameObject.SetActive(false);
            ShopMenu.Bind(styledView, items);
            if (grows) styledView.gameObject.SetActive(true);
            styledView.Select(Mathf.Clamp(keep, 0, Mathf.Max(0, styledView.items.Length - 1)));
            styledView.coinsText.text = Game.CurrentCoins.ToString("N0");
            if (!string.IsNullOrEmpty(message)) styledView.statusText.text = message;
        }

        private void CloseStyled()
        {
            if (styledBuy != null) styledBuy.gameObject.SetActive(false);
            if (styledSell != null) styledSell.gameObject.SetActive(false);
            styledView = null;
        }

        private GameObject repairWindow;
        private ResourceDefinition repairing;
        private float durabilityWidth;
        public bool StyledRepairAvailable => FeedbackUILibrary.Instance != null && FeedbackUILibrary.Instance.bowRepair != null;
        public bool RepairWindowOpen => repairWindow != null && repairWindow.activeInHierarchy;
        public ResourceDefinition RepairingWeapon => RepairWindowOpen ? repairing : null;

        private T RepairChild<T>(string name) where T : Component
        {
            foreach (var t in repairWindow.GetComponentsInChildren<T>(true)) if (t.name == name) return t;
            return null;
        }

        public bool ShowRepairWindow()
        {
            if (!StyledRepairAvailable) return false;
            Build(); CloseAll();
            if (repairWindow == null)
            {
                repairWindow = Instantiate(FeedbackUILibrary.Instance.bowRepair, root, false); repairWindow.name = "Woodland Bow Repair";
                RepairChild<Button>("Repair").onClick.AddListener(() => { if (repairing != null) Repair(repairing); });
                RepairChild<Button>("Close").onClick.AddListener(() => WindowMotion.CloseView(repairWindow, CloseAll));
                var well = RepairChild<Image>("Bow well");
                if (well != null) { well.raycastTarget = true; var cycle = well.gameObject.AddComponent<Button>(); cycle.onClick.AddListener(NextRepairWeapon); }
                var fill = RepairChild<Image>("Durability fill"); durabilityWidth = fill != null ? fill.rectTransform.sizeDelta.x : 0;
            }
            var wear = Game.Wear;
            repairing = OwnedWeapons.OrderBy(w => wear.Fraction(w)).FirstOrDefault();
            repairWindow.SetActive(true);
            Block(true);
            RefreshRepairWindow();
            return true;
        }

        public void NextRepairWeapon()
        {
            var list = OwnedWeapons.ToList(); if (list.Count == 0) return;
            repairing = list[(list.IndexOf(repairing) + 1) % list.Count];
            RefreshRepairWindow();
        }

        private void RefreshRepairWindow()
        {
            if (repairWindow == null) return;
            var wear = Game.Wear; var w = repairing;
            void Text(string name, string value) { var t = RepairChild<TMP_Text>(name); if (t != null) t.text = value; }
            var icon = RepairChild<Image>("Item icon"); var fill = RepairChild<Image>("Durability fill"); var button = RepairChild<Button>("Repair");
            if (w == null)
            {
                Text("Weapon", "Chưa có vũ khí"); Text("Durability label", "—"); Text("Durability", ""); Text("Price", "Không có gì để sửa");
                if (icon != null) icon.enabled = false; if (fill != null) fill.rectTransform.sizeDelta = new Vector2(0, fill.rectTransform.sizeDelta.y);
                if (button != null) button.interactable = false;
                return;
            }
            int cost = wear.RepairCost(w); float fraction = wear.Fraction(w);
            Text("Title", "SỬA VŨ KHÍ");
            Text("Weapon", w.DisplayName + (OwnedWeapons.Count() > 1 ? "   ‹ đổi ›" : ""));
            Text("Durability label", wear.IsBroken(w) ? "HỎNG · cần sửa" : "Độ bền");
            Text("Durability", wear.Current(w) + " / " + wear.Max(w));
            Text("Price", cost > 0 ? "Chi phí sửa: " + cost + " vàng" : "Còn nguyên, chưa cần sửa");
            if (icon != null) { var theme = UiTheme.Instance; icon.sprite = theme != null ? theme.IconFor(w) : w.Sprite; icon.enabled = icon.sprite != null; icon.preserveAspect = true; }
            if (fill != null)
            {
                if (fill.type == Image.Type.Filled) fill.fillAmount = fraction;
                else fill.rectTransform.sizeDelta = new Vector2(durabilityWidth * fraction, fill.rectTransform.sizeDelta.y);
                fill.color = fraction > .3f ? new Color(.6f, .82f, .45f) : new Color(.92f, .45f, .33f);
            }
            if (button != null) button.interactable = cost > 0 && Game.CurrentCoins >= cost;
        }

        public void ShowRepair(ShopPanelUI workshop)
        {
            Build();
            dockedTo = workshop;
            repairMessage.text = "";
            repairDock.gameObject.SetActive(true);
            RefreshRepair();
        }

        public IEnumerable<ResourceDefinition> OwnedWeapons => Game.Configuration.Resources.Where(r => WeaponWear.Wears(r) && Owns(r));

        public bool Repair(ResourceDefinition weapon)
        {
            var game = Game;
            int cost = game.Wear.RepairCost(weapon);
            if (cost <= 0) return Say(weapon.DisplayName + " còn nguyên.");
            if (game.CurrentCoins < cost) return Say("Không đủ vàng để sửa.");
            game.SpendCoins(cost); game.NotifyCoinsChanged();
            game.Wear.Restore(weapon);
            Say($"Đã sửa {weapon.DisplayName} (−{cost} vàng).");
            RefreshRepair();
            if (RepairWindowOpen) { var worn = OwnedWeapons.Where(o => Game.Wear.RepairCost(o) > 0).OrderBy(o => Game.Wear.Fraction(o)).FirstOrDefault(); if (worn != null) repairing = worn; RefreshRepairWindow(); }
            return true;
        }

        private void RefreshRepair()
        {
            if (!RepairOpen) return;
            for (int i = repairRows.childCount - 1; i >= 0; i--) Destroy(repairRows.GetChild(i).gameObject);
            repairRows.DetachChildren();
            var wear = Game.Wear; float y = 0;
            foreach (var w in OwnedWeapons)
            {
                var row = Box(repairRows, "Row " + w.Id, new Vector2(.5f, 1), new Vector2(0, -y), new Vector2(176, 74), Row, false);
                y += 80;
                Icon(row, w.Sprite, new Vector2(0, 1), new Vector2(6, -6), 30);
                Label(row, w.DisplayName, 14, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(42, -4), new Vector2(130, 18), true);
                bool broken = wear.IsBroken(w);
                Label(row, broken ? "HỎNG" : $"{wear.Current(w)} / {wear.Max(w)}", 12, broken ? Red : Dim, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(42, -22), new Vector2(130, 16));
                var track = Box(row, "Bar", new Vector2(0, 1), new Vector2(42, -40), new Vector2(126, 6), new Color(.2f, .14f, .1f), false);
                Box(track, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(126 * wear.Fraction(w), 6), wear.Fraction(w) > .3f ? Green : Red, false);
                int cost = wear.RepairCost(w);
                var weapon = w;
                var button = ButtonBox(row, cost > 0 ? $"SỬA · {cost} vàng" : "CÒN NGUYÊN", new Vector2(.5f, 0), new Vector2(0, 4), new Vector2(160, 24),
                    cost > 0 ? new Color(.45f, .3f, .15f) : new Color(.3f, .25f, .22f), () => Repair(weapon), 13);
                button.interactable = cost > 0;
            }
            if (y == 0) Label(repairRows, "Không có vũ khí nào trong túi.", 13, Dim, TextAlignmentOptions.Center, new Vector2(.5f, 1), Vector2.zero, new Vector2(170, 40));
        }

        private float[] smithRowY, smithShadowY;
        private RectTransform[] smithShadows;
        private void StackSmithChoices()
        {
            var rows = smithView.choices.Select(b => (RectTransform)b.transform).ToArray();
            if (smithRowY == null)
            {
                smithRowY = rows.Select(r => r.anchoredPosition.y).ToArray();
                smithShadows = Enumerable.Range(0, rows.Length).Select(i => rows[i].parent.Find("Choice shadow " + i) as RectTransform).ToArray();
                smithShadowY = smithShadows.Select(s => s != null ? s.anchoredPosition.y : 0).ToArray();
            }
            float step = rows[0].rect.height + 6;
            int shown = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                bool on = rows[i].gameObject.activeSelf;
                if (smithShadows[i] != null) smithShadows[i].gameObject.SetActive(on);
                if (!on) continue;
                float y = smithRowY[0] - shown++ * step, delta = y - smithRowY[i];
                rows[i].anchoredPosition = new Vector2(rows[i].anchoredPosition.x, y);
                if (smithShadows[i] != null) smithShadows[i].anchoredPosition = new Vector2(smithShadows[i].anchoredPosition.x, smithShadowY[i] + delta);
            }
        }

        private GameObject workshopRoot;
        private WeaponWorkshopDisplay workshopView;
        private int workshopRevision;
        public WeaponWorkshopDisplay WorkshopView => workshopView;
        public bool WorkshopOpen => workshopView != null && workshopView.gameObject.activeInHierarchy;

        public static UpgradeKind? KindOf(ResourceDefinition weapon) =>
            weapon == null ? (UpgradeKind?)null : weapon.Tool == HandTool.Bow ? UpgradeKind.Bow : weapon.Tool == HandTool.Knife ? UpgradeKind.Knife : weapon.Tool == HandTool.Sword ? UpgradeKind.Sword : (UpgradeKind?)null;

        public bool ShowWorkshop(GameObject prefab)
        {
            if (prefab == null) return false;
            Build(); CloseAll();
            if (workshopView == null)
            {
                workshopRoot = Instantiate(prefab, root, false); workshopRoot.name = "Weapon Workshop";
                var rt = (RectTransform)workshopRoot.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = Vector2.zero;
                workshopView = workshopRoot.GetComponentInChildren<WeaponWorkshopDisplay>(true);
                workshopView.OperationRequested += OnWorkshopRequest;
                workshopView.SelectionChanged += _ => DressBackpackQuote();
                workshopView.CloseRequested += () => { if (workshopRoot != null) workshopRoot.SetActive(false); Block(false); };
                float fit = WindowFit.Fit(rt); if (rt.localScale.x > fit) rt.localScale = Vector3.one * fit;
            }
            workshopRoot.SetActive(true); workshopView.gameObject.SetActive(true);
            RefreshWorkshop();
            var first = OwnedWeapons.Where(w => KindOf(w) != null).OrderBy(w => Game.Wear.Fraction(w)).FirstOrDefault();
            if (first != null) workshopView.SelectWeapon(first.Id);
            Block(true);
            return true;
        }

        public const string BackpackId = "backpack";

        public void RefreshWorkshop()
        {
            if (workshopView == null) return;
            var quotes = OwnedWeapons.Where(w => KindOf(w) != null).OrderBy(w => (int)w.Tool).Select(w => Quote(KindOf(w).Value, w.Id, w))
                .Append(Quote(UpgradeKind.Backpack, BackpackId, null)).ToArray();
            workshopView.SetWeapons(Game.CurrentCoins, quotes);
            DressBackpackQuote();
        }

        private static string UpgradeReasonVi(string reason, bool backpack = false) =>
            reason != null && reason.StartsWith("Cần nhân vật") ? reason :
            reason == "Not Enough Coins" ? "Thiếu vàng để nâng cấp." : reason == "Not Enough Resources" ? "Thiếu nguyên liệu nâng cấp." :
            reason == "MAX LEVEL" ? (backpack ? "Balo đã đạt cấp tối đa." : "Vũ khí đã đạt cấp tối đa.") : reason == "Level changed. Review the new cost." ? "Cấp vừa thay đổi, xem lại giá." : "Chưa thể nâng cấp.";

        private WeaponWorkshopDisplay.Weapon Quote(UpgradeKind kind, string id, ResourceDefinition weapon)
        {
            var game = Game; var up = game.Upgrades; var def = up.GetDefinition(kind);
            int tier = up.GetLevel(kind), max = def.MaxLevel;
            string Stat(int level) => level < 1 || level > max ? "" : kind == UpgradeKind.Knife ? $"Thời gian xẻ thịt {def.ValueAtLevel(level)}%" :
                kind == UpgradeKind.Backpack ? $"Sức chứa {def.ValueAtLevel(level)} ô" : $"Sát thương {def.ValueAtLevel(level)}%";
            var cost = tier < max ? def.CostToLevel(tier + 1) : null;
            var materials = cost == null || cost.Resources == null ? Array.Empty<WeaponWorkshopDisplay.Material>() :
                cost.Resources.Where(e => e != null && e.Resource != null).Select(e => new WeaponWorkshopDisplay.Material
                { id = e.Resource.Id, name = UiTheme.NameFor(e.Resource), icon = e.Resource.Sprite, required = e.Quantity, owned = up.Owned(e.Resource.Id) }).ToArray();
            bool canUpgrade = up.CanPurchase(kind, tier, out var reason);
            int repairCost = weapon != null ? game.Wear.RepairCost(weapon) : 0, wear = weapon != null ? game.Wear.Max(weapon) : 0;
            var icon = def.IconAtLevel(tier) ?? weapon?.Sprite ?? def.Icon;
            return new WeaponWorkshopDisplay.Weapon
            {
                id = id, name = def.NameAtLevel(tier) ?? weapon?.DisplayName ?? def.DisplayName, icon = icon, nextIcon = tier < max ? def.IconAtLevel(tier + 1) ?? icon : null,
                tier = tier, maxTier = max, currentStat = Stat(tier), nextStat = Stat(tier + 1),
                durability = weapon != null ? game.Wear.Current(weapon) : 0, maxDurability = wear, nextMaxDurability = WeaponWear.MaxAtTier(weapon, Mathf.Min(tier + 1, max)),
                repairCost = repairCost, repairMaterials = Array.Empty<WeaponWorkshopDisplay.Material>(),
                repairAvailable = weapon != null && repairCost > 0 && game.CurrentCoins >= repairCost,
                repairReason = weapon == null ? "Balo không có độ bền, không cần sửa." : repairCost <= 0 ? "Vũ khí đã đầy độ bền." : "Thiếu vàng để sửa vũ khí.",
                upgradeCost = cost != null ? cost.Coins : 0, upgradeMaterials = materials,
                upgradeAvailable = canUpgrade, upgradeReason = canUpgrade ? "" : UpgradeReasonVi(reason, weapon == null),
                owned = true, revision = ++workshopRevision,
            };
        }

        private void DressBackpackQuote()
        {
            if (workshopView == null || workshopView.SelectedWeaponId != BackpackId) return;
            if (workshopView.durabilityText != null) workshopView.durabilityText.text = "BALO KHÔNG CÓ ĐỘ BỀN";
            if (workshopView.nextDurability != null) workshopView.nextDurability.text = "";
            if (workshopView.durabilityFill != null) workshopView.durabilityFill.fillAmount = 0;
        }

        public int WorkshopOperations { get; private set; }
        private void OnWorkshopRequest(WeaponWorkshopDisplay.Request request)
        {
            bool backpack = request.weaponId == BackpackId;
            var weapon = backpack ? null : OwnedWeapons.FirstOrDefault(o => o.Id == request.weaponId);
            UpgradeKind? kind = backpack ? UpgradeKind.Backpack : KindOf(weapon);
            bool ok = false; string message;
            if (kind == null) message = "Không tìm thấy vũ khí này trong hành trang.";
            else if (request.operation == WeaponWorkshopDisplay.Operation.Repair)
            {
                if (weapon == null) message = "Balo không có độ bền, không cần sửa.";
                else { ok = Repair(weapon); message = LastMessage; }
            }
            else
            {
                var up = Game.Upgrades;
                if (up.GetLevel(kind.Value) != request.expectedTier) message = "Cấp vừa thay đổi, xem lại giá.";
                else if (up.TryPurchase(kind.Value, request.expectedTier, out var reason)) { ok = true; message = $"{up.GetDefinition(kind.Value).NameAtLevel(up.GetLevel(kind.Value))} lên cấp {up.GetLevel(kind.Value)}."; }
                else message = UpgradeReasonVi(reason, backpack);
                LastMessage = message;
            }
            if (ok) WorkshopOperations++;
            RefreshWorkshop();
            workshopView.Resolve(request.token, ok, message);
            DressBackpackQuote();
        }

        public void CloseAll()
        {
            if (root == null) return;
            if (workshopRoot != null) workshopRoot.SetActive(false);
            if (repairWindow != null) repairWindow.SetActive(false);
            CloseStyled();
            choicePanel.gameObject.SetActive(false);
            if (smithView != null && smithView.gameObject.activeSelf) smithView.gameObject.SetActive(false);
            shopPanel.gameObject.SetActive(false);
            Block(false);
        }

        private void Block(bool blocked) { if (Player != null) Player.SetGameplayBlocked(this, blocked); }

        private void Update()
        {
            if (root == null) return;
            if (RepairWindowOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { WindowMotion.CloseView(repairWindow, CloseAll); return; }
            if (SmithChoiceOpen) return;
            if (WorkshopOpen) return;
            if ((ChoiceOpen || ShopOpen) && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            { if (StyledShopOpen) WindowMotion.CloseView(styledView.gameObject, CloseAll); else CloseAll(); }
            if (RepairOpen && (dockedTo == null || !dockedTo.IsOpen)) { repairDock.gameObject.SetActive(false); dockedTo = null; }
        }
    }
}
