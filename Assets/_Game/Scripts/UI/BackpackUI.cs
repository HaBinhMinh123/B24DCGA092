using System.Collections.Generic;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class BackpackUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerInputController playerInput;
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform itemList;
        [SerializeField] private BackpackItemSlot slotTemplate;
        [SerializeField] private TMP_Text capacityText;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button selectedDropButton;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailNameText, detailQuantityText, detailPriceText;
        [SerializeField] private string toggleBinding = "<Keyboard>/i";
        [Header("Drop quantity popup")]
        [SerializeField] private GameObject dropPanel;
        [SerializeField] private TMP_Text dropTitleText, dropAmountText, dropStatusText;
        [SerializeField] private TMP_Text dropCapacityText, dropConfirmLabel;
        [SerializeField] private Image dropIcon;
        [SerializeField] private Button dropMinusButton, dropPlusButton, dropConfirmButton, dropCancelButton;
        private ResourceDefinition selectedDrop;
        private ResourceDefinition selectedResource;
        public ResourceDefinition SelectedResource=>selectedResource;
        [SerializeField] private SlotInventoryUI slotPresentation;
        private int dropAmount;
        private bool confirmingDrop;
        private InputAction cancelDropAction;
        public bool DropIsOpen => dropPanel != null && dropPanel.activeSelf;
        public int DropAmount => dropAmount;
        private bool HasDrop => false;
        private InputAction toggleAction;
        private bool toggleRequested,escapeRequested;
        private bool bHeld;
        private void RequestToggle(InputAction.CallbackContext context)=>toggleRequested=true;
        private void RequestEscape(InputAction.CallbackContext context)=>escapeRequested=true;
        private readonly List<BackpackItemSlot> slots = new List<BackpackItemSlot>();
        public bool IsOpen { get; private set; }
        private bool closing;
        public bool OpeningBlocked { get; private set; }
        [Header("Authored inventory grid and five quick slots")]
        [SerializeField] private BackpackItemSlot[] gridSlots;
        [SerializeField] private Button[] quickSlots, equipmentButtons;
        [SerializeField] private Image[] quickIcons, equipmentIcons;
        [SerializeField] private TMP_Text[] quickQuantities, equipmentLabels;
        [SerializeField] private TMP_Text equipmentStatus, quickCapacity;
        [SerializeField] private Image[] equipmentHUDIcons;
        private GameSession game;
        private UnityEngine.Events.UnityAction[] quickActions, equipmentActions;
        public int VisibleGridSlots { get; private set; }

        public void SetOpeningBlocked(bool blocked)
        {
            OpeningBlocked = blocked;
            if (blocked && IsOpen) Close();
        }

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            HideDrop();
        }

        private void OnEnable()
        {
            if (inventory == null || playerInput == null || panel == null || itemList == null ||
                slotTemplate == null || capacityText == null)
            {
                Debug.LogError("Assign Inventory, Player Input, Panel, Item List, Slot Template and Capacity Text on BackpackUI.", this);
                enabled = false;
                return;
            }
            IsOpen = false;
            panel.SetActive(false);
            slotTemplate.gameObject.SetActive(false);
            if (toggleBinding == "<Keyboard>/b") toggleBinding = "<Keyboard>/i";
            toggleAction = new InputAction("ToggleBackpack", InputActionType.Button, toggleBinding);
            toggleAction.performed+=RequestToggle;
            toggleAction.Enable();
            inventory.Changed += Refresh;
            game=GameSession.EnsureInstance();game.Inventory.Changed+=RefreshQuickBar;
            game.Upgrades.Changed+=RefreshQuickBar;
            if(quickSlots!=null)
            {
                quickActions=new UnityEngine.Events.UnityAction[quickSlots.Length];
                for(int i=0;i<quickSlots.Length;i++){int index=i;quickActions[i]=()=>OpenQuickSlot(index);quickSlots[i].onClick.AddListener(quickActions[i]);}
            }
            if(equipmentButtons!=null)
            {
                equipmentActions=new UnityEngine.Events.UnityAction[equipmentButtons.Length];
                for(int i=0;i<equipmentButtons.Length;i++){int index=i;equipmentActions[i]=()=>ToggleEquipment(index);equipmentButtons[i].onClick.AddListener(equipmentActions[i]);}
            }
            RefreshQuickBar();
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (selectedDropButton != null) selectedDropButton.onClick.AddListener(ShowSelectedDrop);
            if (HasDrop)
            {
                dropMinusButton.onClick.AddListener(MinusDrop); dropPlusButton.onClick.AddListener(PlusDrop);
                dropConfirmButton.onClick.AddListener(ConfirmDrop); dropCancelButton.onClick.AddListener(HideDrop);
                HideDrop();
            }
            cancelDropAction = new InputAction("CancelResourceDrop", InputActionType.Button, "<Keyboard>/escape");
            cancelDropAction.performed+=RequestEscape;
            cancelDropAction.Enable();
        }

        private void Update()
        {
            var keyboard=Keyboard.current;
            if(!closing&&keyboard!=null&&IsOpen)
                for(int i=0;i<5;i++)if(keyboard[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)OpenQuickSlot(i);
            bool togglePressed=toggleRequested;toggleRequested=false;
            if(toggleBinding=="<Keyboard>/i"&&keyboard!=null)
            {bool down=keyboard.iKey.isPressed;togglePressed|=down&&!bHeld;bHeld=down;}
            if (togglePressed) { var journal = slotPresentation != null ? slotPresentation.Journal : null; if (journal != null) journal.ToggleBackpack(); else SetOpen(!IsOpen); }
            bool escapePressed=escapeRequested||cancelDropAction!=null&&cancelDropAction.WasPressedThisFrame()||keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame;escapeRequested=false;
            if (escapePressed)
            {
                if (DropIsOpen) HideDrop();
                else if (IsOpen) Close();
            }
        }

        public void Close() => SetOpen(false);
        public void SelectResource(ResourceDefinition resource)
        {
            if (!IsOpen || resource == null) return;
            selectedResource = resource;
            RefreshDetail();
        }
        public void ShowSelectedDrop() { if (selectedResource != null) ShowDrop(selectedResource); }

        public void SetOpen(bool open)
        {
            if(closing)return;
            if (open && OpeningBlocked) return;
            if (open && !IsOpen && playerInput != null && playerInput.GameplayBlocked) return;
            if (!open) HideDrop();
            var book = slotPresentation != null ? slotPresentation.Journal : null;
            if (!open && IsOpen && book != null && book.IsOpen)
            {
                if (book.Journal.IsPending) return;
                closing = true; book.RequestClose(); return;
            }
            if(!open&&IsOpen&&isActiveAndEnabled&&panel!=null&&panel.activeInHierarchy)
            {
                var motion=panel.GetComponent<PanelMotion>();
                if(motion!=null){closing=true;motion.Hide(FinishClose);return;}
            }
            IsOpen = open;
            if (panel != null) panel.SetActive(open);
            if (playerInput != null) playerInput.SetGameplayBlocked(this, open);
            if (open) { Refresh(); book = slotPresentation != null ? slotPresentation.Journal : null; if (book != null) book.Show(); }
        }
        public void CompleteClose() => FinishClose();
        private void FinishClose()
        {
            closing=false;IsOpen=false;
            if(panel!=null)panel.SetActive(false);
            if(playerInput!=null)playerInput.SetGameplayBlocked(this,false);
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            if(slotPresentation!=null){VisibleGridSlots=game.Inventory.Capacity;slotPresentation.Refresh();RefreshDrop();return;}
            if(gridSlots!=null&&gridSlots.Length>0)
            {
                VisibleGridSlots=Mathf.Min(gridSlots.Length,inventory.MaxCapacity);
                int stackIndex=0,withinStack=0;
                for(int i=0;i<gridSlots.Length;i++)
                {
                    var cell=gridSlots[i];cell.gameObject.SetActive(i<VisibleGridSlots);
                    if(i<inventory.UsedCapacity&&stackIndex<inventory.Items.Count)
                    {
                        cell.Bind(inventory.Items[stackIndex].Item,1,this);
                        withinStack++;
                        if(withinStack>=inventory.Items[stackIndex].Quantity){stackIndex++;withinStack=0;}
                    }
                    else cell.BindEmpty();
                }
                if(selectedResource==null||inventory.GetQuantity(selectedResource)<=0)
                    selectedResource=inventory.Items.Count>0?inventory.Items[0].Item:null;
                RefreshCapacity();RefreshDetail();RefreshDrop();
                if(emptyText!=null)emptyText.gameObject.SetActive(inventory.UsedCapacity==0);
                return;
            }
            int visibleRows = 0;
            foreach (var stack in inventory.Items)
            {
                if (stack.Item == null || (stack.Quantity <= 0 && !HasDrop)) continue;
                if (visibleRows == slots.Count) slots.Add(Instantiate(slotTemplate, itemList));
                var slot = slots[visibleRows++];
                slot.Bind(stack.Item, stack.Quantity, HasDrop ? this : null);
                slot.gameObject.SetActive(true);
            }
            for (int i = visibleRows; i < slots.Count; i++) slots[i].gameObject.SetActive(false);
            if (selectedResource == null || inventory.GetQuantity(selectedResource) <= 0)
            {
                selectedResource = null;
                foreach (var stack in inventory.Items)
                    if (stack.Item != null && stack.Quantity > 0) { selectedResource = stack.Item; break; }
            }
            RefreshCapacity();
            RefreshDetail();
            RefreshDrop();
            if (emptyText != null) emptyText.gameObject.SetActive(inventory.UsedCapacity == 0 && visibleRows == 0);
        }

        private void RefreshCapacity()
        {
            capacityText.text = inventory.UsedCapacity + " / " + inventory.MaxCapacity;
        }
        private void RefreshDetail()
        {
            foreach (var slot in slots) slot.SetSelected(slot.Resource == selectedResource);
            if(gridSlots!=null)foreach(var slot in gridSlots)slot.SetSelected(slot.Resource!=null&&slot.Resource==selectedResource);
            int quantity = selectedResource != null ? inventory.GetQuantity(selectedResource) : 0;
            if (selectedDropButton != null) selectedDropButton.interactable = quantity > 0;
            if (detailIcon != null)
            {
                var theme = UiTheme.Instance;
                detailIcon.sprite = selectedResource == null ? null : theme != null ? theme.IconFor(selectedResource) : selectedResource.Sprite;
                detailIcon.enabled = detailIcon.sprite != null;
            }
            if (detailNameText != null) detailNameText.text = selectedResource != null ? UiTheme.NameFor(selectedResource) : "Chọn tài nguyên";
            if (detailQuantityText != null) detailQuantityText.text = "×" + quantity;
            if (detailPriceText != null) detailPriceText.text = selectedResource != null ? selectedResource.SellingPrice + " Coin / đơn vị" : "";
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.Changed -= Refresh;
            if(game!=null){game.Inventory.Changed-=RefreshQuickBar;game.Upgrades.Changed-=RefreshQuickBar;}
            if(quickSlots!=null&&quickActions!=null)for(int i=0;i<quickSlots.Length;i++)quickSlots[i].onClick.RemoveListener(quickActions[i]);
            if(equipmentButtons!=null&&equipmentActions!=null)for(int i=0;i<equipmentButtons.Length;i++)equipmentButtons[i].onClick.RemoveListener(equipmentActions[i]);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (selectedDropButton != null) selectedDropButton.onClick.RemoveListener(ShowSelectedDrop);
            if(toggleAction!=null)toggleAction.performed-=RequestToggle;
            if(cancelDropAction!=null)cancelDropAction.performed-=RequestEscape;
            toggleRequested=escapeRequested=false;
            bHeld=false;
            toggleAction?.Disable();
            toggleAction?.Dispose();
            toggleAction = null;
            HideDrop();FinishClose();
            if (HasDrop)
            {
                dropMinusButton.onClick.RemoveListener(MinusDrop); dropPlusButton.onClick.RemoveListener(PlusDrop);
                dropConfirmButton.onClick.RemoveListener(ConfirmDrop); dropCancelButton.onClick.RemoveListener(HideDrop);
            }
            cancelDropAction?.Disable(); cancelDropAction?.Dispose(); cancelDropAction = null;
        }
        public void ShowDrop(ResourceDefinition resource)
        {
            if (!isActiveAndEnabled || !HasDrop || DropIsOpen || !IsOpen || resource == null || inventory.GetQuantity(resource) < 1) return;
            selectedDrop = resource; dropAmount = 1; dropStatusText.text = "";
            dropPanel.SetActive(true); RefreshDrop();
        }
        private void HideDrop() { if (dropPanel != null) dropPanel.SetActive(false); selectedDrop = null; dropAmount = 0; }
        private void MinusDrop() { if (DropIsOpen) { dropAmount--; RefreshDrop(); } }
        private void PlusDrop() { if (DropIsOpen) { dropAmount++; RefreshDrop(); } }
        private void RefreshDrop()
        {
            if (!DropIsOpen || selectedDrop == null) return;
            int quantity = inventory.GetQuantity(selectedDrop);
            if (quantity < 1) { HideDrop(); return; }
            dropAmount = Mathf.Clamp(dropAmount, 1, quantity);
            dropTitleText.text = "THẢ " + UiTheme.NameFor(selectedDrop).ToUpperInvariant(); dropAmountText.text = dropAmount.ToString();
            if (dropIcon != null)
            {
                var theme = UiTheme.Instance;
                dropIcon.sprite = theme != null ? theme.IconFor(selectedDrop) : selectedDrop.Sprite;
            }
            if (dropCapacityText != null)
                dropCapacityText.text = "Balo: " + inventory.UsedCapacity + " / " + inventory.MaxCapacity +
                    " → " + (inventory.UsedCapacity - dropAmount) + " / " + inventory.MaxCapacity;
            if (dropConfirmLabel != null) dropConfirmLabel.text = "THẢ " + dropAmount;
            dropMinusButton.interactable = dropAmount > 1; dropPlusButton.interactable = dropAmount < quantity;
            dropConfirmButton.interactable = !confirmingDrop;
        }
        private void ConfirmDrop()
        {
            if (confirmingDrop || !DropIsOpen || selectedDrop == null || !IsOpen) return;
            RefreshDrop(); if (!DropIsOpen) return;
            confirmingDrop = true; dropConfirmButton.interactable = false;
            confirmingDrop = false; HideDrop();
        }
        private void OpenQuickSlot(int index)
        {
            if(!IsOpen)SetOpen(true);
            if(IsOpen&&slotPresentation!=null){slotPresentation.SelectBagSlot(index);return;}
            if(IsOpen&&index<inventory.Items.Count)SelectResource(inventory.Items[index].Item);
        }
        public void ToggleEquipment(int index)
        {
            if(game==null||!IsOpen||index<0||index>2)return;
            var kind=(UpgradeKind)index;
            bool ok=game.Inventory.TrySetEquipped(kind,!game.Inventory.IsEquipped(kind),out string reason);
            if(equipmentStatus!=null)equipmentStatus.text=ok?"Đã cập nhật trang bị.":reason;
            Refresh();
        }
        private void HideHotbar()
        {
            if(quickSlots==null||quickSlots.Length==0||quickCapacity==null)return;
            for(var t=quickSlots[0].transform.parent;t!=null&&t.GetComponent<Canvas>()==null;t=t.parent)
                if(quickCapacity.transform.IsChildOf(t)){if(t.gameObject.activeSelf)t.gameObject.SetActive(false);return;}
        }
        private static Image HandHighlight(Transform cell)
        {
            var found=cell.Find("Hand Highlight");if(found!=null)return found.GetComponent<Image>();
            var go=new GameObject("Hand Highlight",typeof(RectTransform),typeof(Image));go.transform.SetParent(cell,false);go.transform.SetAsFirstSibling();
            var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(-3,-3);rect.offsetMax=new Vector2(3,3);
            var image=go.GetComponent<Image>();image.color=new Color(1f,.82f,.35f,.3f);image.raycastTarget=false;
            return image;
        }
        private void RefreshQuickBar()
        {
            if(game==null)return;
            if(slotPresentation!=null)
            {
                HideHotbar();
                slotPresentation.Refresh();return;
            }
            if(quickIcons!=null)for(int i=0;i<quickIcons.Length;i++)
            {
                bool filled=i<inventory.Items.Count;
                quickIcons[i].sprite=filled?inventory.Items[i].Item.Sprite:null;quickIcons[i].enabled=filled;
                if(quickQuantities!=null&&i<quickQuantities.Length)quickQuantities[i].text=filled?inventory.Items[i].Quantity.ToString():"";
            }
            if(equipmentIcons!=null)for(int i=0;i<equipmentIcons.Length;i++)
            {
                var kind=(UpgradeKind)i;var definition=game.Upgrades.GetDefinition(kind);
                equipmentIcons[i].sprite=definition.IconAtLevel(game.Upgrades.GetLevel(kind));
                bool equipped=game.Inventory.IsEquipped(kind);
                equipmentIcons[i].color=equipped?Color.white:new Color(.6f,.6f,.6f,.65f);
                if(equipmentHUDIcons!=null&&i<equipmentHUDIcons.Length)
                {equipmentHUDIcons[i].sprite=equipmentIcons[i].sprite;equipmentHUDIcons[i].color=equipmentIcons[i].color;}
                if(equipmentLabels!=null&&i<equipmentLabels.Length)
                    equipmentLabels[i].text=(kind==UpgradeKind.Pickaxe?"Cuốc":kind==UpgradeKind.Backpack?"Balo":"Đèn")+" Lv"+game.Upgrades.GetLevel(kind)+(equipped?" • Đang dùng":" • Trang bị");
            }
            if(quickCapacity!=null)quickCapacity.text=$"HÀNH TRANG   {inventory.UsedCapacity} / {inventory.MaxCapacity}    [B]";
            if(equipmentStatus!=null)equipmentStatus.text=game.Inventory.IsEquipped(UpgradeKind.Backpack)
                ?$"Balo Lv{game.Upgrades.GetLevel(UpgradeKind.Backpack)}: {inventory.MaxCapacity} ô · Mỗi ô chứa một chồng đồ."
                :"Chưa đeo balo: 5 ô. Nhấn vào balo phía trên để trang bị.";
        }
    }
}
