using System.Collections;
using System.Text;
using UnityEngine.UI;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using MineDemo.VFX;

namespace MineDemo.UI
{
    public sealed class UpgradeUI : ShopPanelUI
    {
        [System.Serializable]
        private sealed class EquipmentRow
        {
            private UpgradeUI owner;
            [SerializeField] private UpgradeDefinition definition;
            [SerializeField] private Image icon;
            [SerializeField] private TMP_Text titleText;
            [SerializeField] private TMP_Text levelText;
            [SerializeField] private TMP_Text valueText;
            [SerializeField] private Button upgradeButton;
            [SerializeField] private TMP_Text buttonText;
            private int quotedLevel;
            public UpgradeKind Kind => definition.Kind;
            public void Bind(UpgradeUI panel) { owner = panel; upgradeButton.onClick.AddListener(Upgrade); }
            public void Unbind() { if (upgradeButton != null) upgradeButton.onClick.RemoveListener(Upgrade); owner = null; }
            private void Upgrade() { if (owner != null && definition != null) owner.RequestUpgrade(definition.Kind, quotedLevel); }
            public void Refresh(GameSession game, bool allowPurchase)
            {
                var progress = game.Upgrades;
                quotedLevel = progress.GetLevel(Kind);
                titleText.text = definition.DisplayName;
                levelText.text = "Level " + quotedLevel;
                var text = new StringBuilder(definition.StatAtLevel(quotedLevel));
                bool max = progress.IsMaxLevel(Kind);
                if (!max)
                {
                    var cost = definition.CostToLevel(quotedLevel + 1);
                    text.Append("\nNext: ").Append(definition.StatAtLevel(quotedLevel + 1)).Append("\nCost: ").Append(cost.Coins).Append(" Coins");
                    foreach (var entry in cost.Resources)
                        text.Append(" + ").Append(entry.Resource.DisplayName).Append(" x").Append(entry.Quantity)
                            .Append(" (").Append(game.Upgrades.Owned(entry.Resource.Id)).Append(" owned)");
                }
                bool affordable = game.Upgrades.CanPurchase(Kind, quotedLevel, out string reason);
                if (!max && !affordable) text.Append("\n").Append(reason);
                valueText.text = text.ToString();
                icon.sprite = definition.IconAtLevel(quotedLevel); icon.enabled = icon.sprite != null;
                buttonText.text = max ? "MAX LEVEL" : "UPGRADE";
                upgradeButton.interactable = !max && affordable && allowPurchase;
            }
        }

        [SerializeField] private EquipmentRow[] rows = System.Array.Empty<EquipmentRow>();
        [SerializeField] private TMP_Text modeText;
        [Header("Figma equipment panel")]
        [SerializeField] private Button[] categoryButtons;
        [SerializeField] private Image[] categoryIcons;
        [SerializeField] private Image selectedIcon;
        [SerializeField] private TMP_Text coinsText, selectedTitleText, selectedLevelText;
        [SerializeField] private TMP_Text selectedDescriptionText, levelProgressText, statLabelText;
        [SerializeField] private TMP_Text currentStatText, nextStatText;
        [SerializeField] private TMP_Text resourceLabelText, ownedResourceText, requiredResourceText;
        [SerializeField] private TMP_Text coinCostText, purchaseStatusText, purchaseButtonText;
        [SerializeField] private Button purchaseButton;
        [Header("Equipment workshop presentation")]
        [SerializeField] private Image nextEquipmentIcon;
        [SerializeField] private TMP_Text currentEquipmentName, nextEquipmentName, nextEquipmentLevel, improvementText, ownedCoinsText;
        [SerializeField] private TMP_Text[] categoryTierTexts;
        [SerializeField] private RectTransform costRowTemplate, costContent;
        private readonly List<CostView> costViews = new List<CostView>();
        private sealed class CostView
        {
            public GameObject root;
            public Image icon;
            public TMP_Text name, owned, required, after;
            public CostView(Transform row)
            {
                root=row.gameObject;icon=row.Find("Resource Icon").GetComponent<Image>();
                name=row.Find("Resource Name").GetComponent<TMP_Text>();owned=row.Find("Owned").GetComponent<TMP_Text>();
                required=row.Find("Required").GetComponent<TMP_Text>();after=row.Find("After").GetComponent<TMP_Text>();
            }
        }
        private UnityAction[] categoryActions;
        private UpgradeKind selectedKind = UpgradeKind.Bow;
        private int selectedQuotedLevel;
        private static readonly UpgradeKind[] CategoryKinds = { UpgradeKind.Bow, UpgradeKind.Sword, UpgradeKind.Backpack, UpgradeKind.Knife };
        private int CategoryCount => Mathf.Min(categoryButtons.Length, CategoryKinds.Length);
        private bool UseFigma => categoryButtons != null && categoryButtons.Length >= 3 && purchaseButton != null;
        private static string ItemName(UpgradeKind kind) => kind == UpgradeKind.Pickaxe ? "Cuốc" : kind == UpgradeKind.Lamp ? "Đèn" : kind == UpgradeKind.Knife ? "Dao" : kind == UpgradeKind.Bow ? "Cung" : kind == UpgradeKind.Sword ? "Kiếm" : "Balo";
        private static string Title(UpgradeKind kind) => kind == UpgradeKind.Knife ? "DAO XẺ THỊT" : kind == UpgradeKind.Bow ? "CUNG SĂN" : kind == UpgradeKind.Sword ? "KIẾM THỢ SĂN" : kind == UpgradeKind.Backpack ? "BALO" : ItemName(kind).ToUpperInvariant() + " THỢ MỎ";
        private GameSession game;
        [Tooltip("Prevents a physical double-click from buying two different levels.")]
        private UpgradePanelDisplay styledView;
        public bool UsesStyledWindow => styledView != null;
        public GameObject Window => panel;
        public Button PurchaseButtonView => purchaseButton;
        public Button CategoryButtonView(UpgradeKind kind) => categoryButtons[System.Array.IndexOf(CategoryKinds, kind)];
        public TMP_Text NextNameView => nextEquipmentName;
        public TMP_Text CurrentNameView => currentEquipmentName;
        public TMP_Text StatusView => purchaseStatusText;
        public Image CurrentIconView => selectedIcon;
        public RectTransform CostRowsView => costContent;
        public Button CloseXButton => styledView != null ? styledView.close : null;
        protected override void Awake()
        {
            AdoptStyledWindow();
            base.Awake();
        }
        private void AdoptStyledWindow()
        {
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.equipmentUpgrade : null;
            if (prefab == null || panel == null) return;
            var view = Instantiate(prefab, panel.transform.parent, false);
            view.name = "Woodland Upgrade";
            var d = view.GetComponentInChildren<UpgradePanelDisplay>(true);
            if (d == null) { Destroy(view); return; }
            styledView = d;
            panel.SetActive(false);
            panel = view;
            var spare = new GameObject("Unused texts", typeof(RectTransform)); spare.transform.SetParent(view.transform, false); spare.SetActive(false);
            TMP_Text Spare(string name) { var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>(); t.transform.SetParent(spare.transform, false); return t; }
            categoryButtons = d.categoryButtons; purchaseButton = d.purchase;
            purchaseButtonText = d.purchase.GetComponentInChildren<TMP_Text>(true) ?? Spare("Purchase label");
            selectedIcon = d.currentIcon; nextEquipmentIcon = d.nextIcon;
            currentEquipmentName = d.currentName; nextEquipmentName = d.nextName;
            currentStatText = d.currentStat; nextStatText = d.nextStat;
            coinCostText = d.price; purchaseStatusText = d.status; coinsText = d.coins;
            costRowTemplate = d.costRowTemplate; costContent = d.costContent;
            selectedTitleText = Spare("Title"); selectedLevelText = Spare("Level"); nextEquipmentLevel = Spare("Next level");
            selectedDescriptionText = Spare("Description"); levelProgressText = Spare("Progress"); statLabelText = Spare("Stat label");
            improvementText = Spare("Improvement"); ownedCoinsText = Spare("Owned coins");
            resourceLabelText = Spare("Resource"); ownedResourceText = Spare("Owned"); requiredResourceText = Spare("Required");
            categoryIcons = new Image[CategoryKinds.Length];
            for (int i = 0; i < categoryIcons.Length; i++) { categoryIcons[i] = new GameObject("Category icon " + i, typeof(RectTransform)).AddComponent<Image>(); categoryIcons[i].transform.SetParent(spare.transform, false); }
            categoryTierTexts = null;
            if (costRowTemplate != null) costRowTemplate.gameObject.SetActive(false);
            CloseButton = d.close;
            d.CloseRequested += CloseImmediately;
        }
        [SerializeField, Min(0.1f)] private float purchaseClickGuard = 0.4f;
        private float nextPurchaseTime;
        private Coroutine buttonReset;
        protected override void OnEnable()
        {
            base.OnEnable(); if (!isActiveAndEnabled) return;
            nextPurchaseTime = 0;
            if (UseFigma)
            {
                categoryActions = new UnityAction[CategoryCount];
                for (int i = 0; i < CategoryCount; i++)
                {
                    UpgradeKind kind = CategoryKinds[i];
                    categoryActions[i] = () => SelectKind(kind);
                    categoryButtons[i].onClick.AddListener(categoryActions[i]);
                }
                purchaseButton.onClick.AddListener(PurchaseSelected);
            }
            else foreach (var row in rows) row.Bind(this);
            game = GameSession.EnsureInstance();
            game.Upgrades.Changed += Refresh; game.CoinsChanged += Refresh; game.Storage.Changed += Refresh; game.Inventory.Changed += Refresh; game.HomeChest.Changed += Refresh;
        }
        public bool RequestUpgrade(UpgradeKind kind, int expectedLevel)
        {
            if (!IsOpen || game == null || Time.unscaledTime < nextPurchaseTime) return false;
            nextPurchaseTime = Time.unscaledTime + Mathf.Max(0.1f, purchaseClickGuard);
            if (buttonReset != null) StopCoroutine(buttonReset);
            buttonReset = StartCoroutine(ResetButtons());
            bool success = game.Upgrades.TryPurchase(kind, expectedLevel, out string reason);
            Refresh();
            if (success && nextEquipmentIcon != null)
                purchaseStatusText.text = "Đã nâng cấp " + game.Upgrades.GetDefinition(kind).NameAtLevel(game.Upgrades.GetLevel(kind)) + ".";
            if (!success && modeText != null) modeText.text += "\n" + reason;
            if (!success && UseFigma && purchaseStatusText != null && nextEquipmentIcon == null) purchaseStatusText.text = UiTheme.ReasonFor(reason);
            return success;
        }
        public void SelectKind(UpgradeKind kind)
        {
            selectedKind = kind;
            Refresh();
        }
        private void PurchaseSelected() => RequestUpgrade(selectedKind, selectedQuotedLevel);
        private IEnumerator ResetButtons()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, purchaseClickGuard));
            buttonReset = null; Refresh();
        }
        protected override void Refresh()
        {
            if (!IsOpen || game == null) return;
            if(nextEquipmentIcon!=null)transform.SetAsLastSibling();
            if (UseFigma) { RefreshFigma(); return; }
            if (modeText != null) modeText.text = game.CurrentCoins + " COINS  |  Costs are paid from Storage, the home chest and the bag";
            foreach (var row in rows) row.Refresh(game, Time.unscaledTime >= nextPurchaseTime);
        }
        private void RefreshFigma()
        {
            var progress = game.Upgrades;
            var definition = progress.GetDefinition(selectedKind);
            int level = progress.GetLevel(selectedKind);
            selectedQuotedLevel = level;
            bool max = progress.IsMaxLevel(selectedKind);
            string reason = "";
            bool affordable = !max && progress.CanPurchase(selectedKind, level, out reason);
            if (max) reason = "MAX LEVEL";
            coinsText.text = game.CurrentCoins.ToString("N0");
            selectedTitleText.text = Title(selectedKind);
            selectedLevelText.text = "TRANG BỊ / Lv" + level;
            selectedDescriptionText.text = selectedKind == UpgradeKind.Pickaxe ? "Dụng cụ cũ, không còn dùng." :
                selectedKind == UpgradeKind.Backpack ? "Mang thêm đồ mỗi chuyến đi săn." :
                selectedKind == UpgradeKind.Knife ? "Xẻ thịt thú săn nhanh hơn trong rừng." :
                selectedKind == UpgradeKind.Bow ? "Mũi tên gây thêm sát thương." : selectedKind == UpgradeKind.Sword ? "Nhát chém kiếm mạnh hơn." :
                "Dụng cụ cũ, không còn dùng.";
            levelProgressText.text = max ? "ĐÃ ĐẠT CẤP TỐI ĐA" : "Lv" + level + "  →  Lv" + (level + 1);
            statLabelText.text = selectedKind == UpgradeKind.Pickaxe ? "Tốc độ đào" :
                selectedKind == UpgradeKind.Backpack ? "Sức chứa Balo" : selectedKind == UpgradeKind.Knife ? "Thời gian xẻ thịt" : definition.IsWeapon ? "Sát thương" : "Bán kính đèn";
            currentStatText.text = StatValue(definition, level);
            nextStatText.text = max ? "—" : StatValue(definition, level + 1);
            coinCostText.text = max ? "—" : definition.CostToLevel(level + 1).Coins + " Coin";
            if (nextEquipmentIcon == null && max)
            {
                resourceLabelText.text = "Tài nguyên";
                ownedResourceText.text = requiredResourceText.text = "—";
            }
            else if(nextEquipmentIcon == null)
            {
                var costs = definition.CostToLevel(level + 1).Resources;
                if (costs.Count > 0)
                {
                    var names=new StringBuilder();var owned=new StringBuilder();var needed=new StringBuilder();
                    foreach(var cost in costs){if(names.Length>0){names.AppendLine();owned.AppendLine();needed.AppendLine();}names.Append(UiTheme.NameFor(cost.Resource));owned.Append(game.Upgrades.Owned(cost.Resource.Id));needed.Append("x").Append(cost.Quantity);}
                    resourceLabelText.text=names.ToString();ownedResourceText.text=owned.ToString();requiredResourceText.text=needed.ToString();
                }
                else resourceLabelText.text=ownedResourceText.text=requiredResourceText.text="—";
            }
            purchaseStatusText.text = max ? "Đã đạt cấp tối đa." : affordable ? "Đủ vàng và nguyên liệu." : UiTheme.ReasonFor(reason);
            purchaseButtonText.text = max ? "MAX LEVEL" : "NÂNG CẤP";
            purchaseButton.interactable = !max && affordable && Time.unscaledTime >= nextPurchaseTime;
            int index = System.Array.IndexOf(CategoryKinds, selectedKind);
            for (int i = 0; i < CategoryCount; i++)
            {
                categoryButtons[i].interactable = i != index;
                var motion = categoryButtons[i].GetComponent<ButtonHoverEffect>();
                if (motion != null) motion.selectedState = i == index;
                var categoryKind=CategoryKinds[i];
                var category=progress.GetDefinition(categoryKind);int categoryLevel=progress.GetLevel(categoryKind);
                if(categoryIcons!=null&&i<categoryIcons.Length)categoryIcons[i].sprite=category.IconAtLevel(categoryLevel);
                if(categoryTierTexts!=null&&i<categoryTierTexts.Length)categoryTierTexts[i].text=category.NameAtLevel(categoryLevel)+"\nCấp "+categoryLevel+" / "+category.MaxLevel;
                foreach(var label in categoryButtons[i].GetComponentsInChildren<TMP_Text>(true))if(label.name=="Label")label.text=ItemName(categoryKind).ToUpperInvariant();
            }
            if (selectedIcon != null && categoryIcons != null && categoryIcons.Length > index)
            {
                selectedIcon.sprite = definition.IconAtLevel(level);
                selectedIcon.preserveAspect = true;
            }
            if(nextEquipmentIcon!=null)RefreshWorkshop(definition,level,max,affordable);
        }
        private void RefreshWorkshop(UpgradeDefinition definition,int level,bool max,bool affordable)
        {
            string item=ItemName(selectedKind);
            selectedTitleText.text=Title(selectedKind);
            selectedLevelText.text="ĐANG TRANG BỊ  ·  CẤP "+level+" / "+definition.MaxLevel;
            currentEquipmentName.text=definition.NameAtLevel(level);
            nextEquipmentIcon.sprite=definition.IconAtLevel(max?level:level+1);nextEquipmentIcon.preserveAspect=true;
            nextEquipmentLevel.text=max?"ĐÃ HOÀN THIỆN":"SAU NÂNG CẤP  ·  CẤP "+(level+1)+" / "+definition.MaxLevel;
            nextEquipmentName.text=max?"Đã đạt cấp tối đa":definition.NameAtLevel(level+1);
            levelProgressText.text=max?"TRANG BỊ TỐI ĐA":"CẤP "+level+"  →  "+(level+1);
            ownedCoinsText.text="Đang có: "+game.CurrentCoins.ToString("N0")+" vàng";
            var costs=max?null:definition.CostToLevel(level+1);
            coinCostText.text=max?"—":costs.Coins.ToString("N0")+" vàng";
            coinCostText.color=max||game.CurrentCoins>=costs.Coins?new Color(.93f,.77f,.45f):new Color(1,.55f,.4f);
            improvementText.text=max?"Đã hoàn thiện trang bị":selectedKind==UpgradeKind.Pickaxe?
                "+"+(definition.MiningSpeedAtLevel(level+1)-definition.MiningSpeedAtLevel(level)).ToString("0.00")+"× tốc độ đào":
                selectedKind==UpgradeKind.Backpack?"+"+(definition.ValueAtLevel(level+1)-definition.ValueAtLevel(level))+" sức chứa":
                selectedKind==UpgradeKind.Knife?"−"+(definition.ValueAtLevel(level)-definition.ValueAtLevel(level+1))+"% thời gian xẻ thịt":
                definition.IsWeapon?"+"+(definition.ValueAtLevel(level+1)-definition.ValueAtLevel(level))+"% sát thương":
                "+"+(definition.LampLighting.GetSettings(level+1).Radius-definition.LampLighting.GetSettings(level).Radius).ToString("0.0")+" m tầm sáng";
            int count=costs?.Resources.Count??0;
            while(costViews.Count<count)
            {
                var row=Instantiate(costRowTemplate,costContent,false);row.name="Resource Cost "+costViews.Count;row.anchoredPosition=new Vector2(0,-costViews.Count*64);costViews.Add(new CostView(row));
            }
            costContent.sizeDelta=new Vector2(costContent.sizeDelta.x,count*64);
            var missing=new StringBuilder();
            if(costs!=null&&game.CurrentCoins<costs.Coins)missing.Append("Thiếu ").Append((costs.Coins-game.CurrentCoins).ToString("N0")).Append(" vàng");
            for(int i=0;i<costViews.Count;i++)
            {
                var view=costViews[i];view.root.SetActive(i<count);if(i>=count)continue;
                var cost=costs.Resources[i];int owned=game.Upgrades.Owned(cost.Resource.Id);bool enough=owned>=cost.Quantity;
                view.icon.sprite=cost.Resource.Sprite;view.icon.enabled=cost.Resource.Sprite!=null;
                view.name.text=UiTheme.NameFor(cost.Resource);view.owned.text=owned.ToString();view.required.text="−"+cost.Quantity;
                view.after.text=enough?(owned-cost.Quantity).ToString():"Thiếu "+(cost.Quantity-owned);
                view.after.color=enough?new Color(.6f,.85f,.66f):new Color(1,.55f,.4f);
                if(!enough){if(missing.Length>0)missing.Append(" · ");missing.Append("Thiếu ").Append(cost.Quantity-owned).Append(" ").Append(UiTheme.NameFor(cost.Resource));}
            }
            purchaseStatusText.text=max?"Trang bị đã đạt cấp tối đa.":affordable?"Đủ vàng và nguyên liệu.":missing.Length>0?missing.ToString():"Chưa thể nâng cấp lúc này.";
            purchaseStatusText.color=max||affordable?new Color(.65f,.85f,.7f):new Color(1,.63f,.48f);
            purchaseButtonText.text=max?"ĐÃ TỐI ĐA":"NÂNG CẤP "+item.ToUpperInvariant();
            if(styledView!=null){styledView.SetTierLevels(level,max?0:level+1);foreach(var row in costViews)if(row.root!=null&&row.root.transform==costRowTemplate)row.root.SetActive(false);}
        }
        private static string StatValue(UpgradeDefinition definition, int level) => definition.Kind == UpgradeKind.Pickaxe ?
            definition.MiningSpeedAtLevel(level).ToString("0.00") + "×" : definition.Kind == UpgradeKind.Backpack ?
            definition.ValueAtLevel(level).ToString() : definition.Kind == UpgradeKind.Knife || definition.IsWeapon ? definition.ValueAtLevel(level) + "%" :
            definition.LampLighting.GetSettings(level).Radius.ToString("0.0") + " m";
        protected override void OnDisable()
        {
            if (game != null) { game.Upgrades.Changed -= Refresh; game.CoinsChanged -= Refresh; game.Storage.Changed -= Refresh; game.Inventory.Changed -= Refresh; game.HomeChest.Changed -= Refresh; }
            if (buttonReset != null) StopCoroutine(buttonReset);
            if (UseFigma)
            {
                for (int i = 0; i < categoryActions.Length; i++) categoryButtons[i].onClick.RemoveListener(categoryActions[i]);
                purchaseButton.onClick.RemoveListener(PurchaseSelected);
                categoryActions = null;
            }
            else foreach (var row in rows) row.Unbind();
            buttonReset = null;
            base.OnDisable();
        }
    }
}
