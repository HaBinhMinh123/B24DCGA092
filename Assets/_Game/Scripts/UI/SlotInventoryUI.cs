using System;
using System.Collections.Generic;
using MineDemo.Player;
using MineDemo.World;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MineDemo.UI
{
    public sealed class SlotInventoryUI : MonoBehaviour
    {
        public BackpackUI backpack;
        public InventorySlotView[] bagCells,equipmentCells,warehouseCells;
        public InventorySlotView[] weaponCells;
        public Image avatar,selectedIcon,dragIcon;
        public TMP_Text capacityText,statusText,selectedText,pageText;
        public Button previousPage,nextPage;
        public bool verticalPaperdoll;
        public RectTransform layoutWindow,closeLayoutButton;
        public RectTransform expandedBagFrame,quickSlotFrame;
        public TMP_Text bagStateText;
        public Image capacityFill;
        private GameSession game;
        private SpriteRenderer actor;
        private int page,selectedIndex=-1;
        private InventorySlotArea selectedArea;
        private InventorySlotView source;
        private CarriedInventory.SlotItem expected;
        private string dragResource;
        private int dragAmount,expectedStored;
        private ResourceStock chestStock;
        private Func<MineDemo.Mining.ResourceDefinition,bool> chestAccepts;
        private string chestRefusal;
        public bool ChestMode=>chestStock!=null;
        public ResourceStock Stock=>chestStock??game?.Storage;
        public string Status=>statusText!=null?statusText.text:"";
        public void UseChest(ResourceStock stock,Func<MineDemo.Mining.ResourceDefinition,bool> accepts,string refusal)
        {
            bool live=isActiveAndEnabled&&game!=null;if(live)Stock.Changed-=Refresh;
            chestStock=stock;chestAccepts=accepts;chestRefusal=refusal;page=0;selectedIndex=-1;
            if(statusText!=null)statusText.text="";if(live){Stock.Changed+=Refresh;Refresh();}
        }
        private bool Modal=>ChestMode;
        public bool HasDrag=>source!=null;
        public bool IsOpen=>ChestMode?gameObject.activeInHierarchy:backpack!=null&&backpack.IsOpen;
        public static Sprite IconFor(GameSession game,CarriedInventory.SlotItem item)
        {if(game==null||item==null)return null;return item.Resource!=null?item.Resource.Sprite:game.Upgrades.GetDefinition(item.Equipment.Value).IconAtLevel(game.Upgrades.GetLevel(item.Equipment.Value));}
        private void OnEnable()
        {
            AdoptStyledBackpack();
            game=GameSession.EnsureInstance();game.Inventory.Changed+=Refresh;Stock.Changed+=Refresh;
            if(selectedIndex<0&&selectedIcon!=null)selectedIcon.enabled=false;
            if(previousPage!=null)previousPage.onClick.AddListener(Previous);if(nextPage!=null)nextPage.onClick.AddListener(Next);
            var player=UnityEngine.Object.FindAnyObjectByType<VillageCharacterAnimator>();actor=player!=null?player.visual:null;
            if(verticalPaperdoll)EnsureWeaponCells();
            Refresh();
        }
        private void OnDisable()
        {
            EndDrag();HideInfo();if(game!=null){game.Inventory.Changed-=Refresh;Stock.Changed-=Refresh;}
            if(previousPage!=null)previousPage.onClick.RemoveListener(Previous);if(nextPage!=null)nextPage.onClick.RemoveListener(Next);
        }
        private void LateUpdate(){if(avatar!=null&&actor!=null)avatar.sprite=actor.sprite;if(InfoVisible&&!IsOpen)HideInfo();}
        public void Refresh()
        {
            if(game==null)game=GameSession.Instance;if(game==null)return;
            if(!IsOpen)HideInfo();else if(infoSlot>=0)ShowInfo(infoSlot);
            if(verticalPaperdoll&&layoutWindow!=null)ArrangePaperdoll();
            for(int i=0;i<bagCells.Length;i++){bagCells[i].gameObject.SetActive(i<game.Inventory.Capacity);bagCells[i].Bind(game.Inventory.GetSlot(i));}
            for(int i=0;i<equipmentCells.Length;i++)equipmentCells[i].Bind(game.Inventory.GetEquipmentSlot(i));
            if(weaponCells!=null)for(int i=0;i<weaponCells.Length;i++)weaponCells[i].Bind(game.Inventory.GetWeaponSlot(i));
            if(capacityText!=null)capacityText.text=$"HÀNH TRANG   <color=#EBC989>{game.Inventory.UsedSlots} / {game.Inventory.Capacity}</color> ô";
            if(capacityFill!=null)capacityFill.fillAmount=game.Inventory.UsedSlots/(float)game.Inventory.Capacity;
            if(styledWeight!=null)styledWeight.text=$"Tải {game.Inventory.Weight:0.#} / {game.Inventory.MaxWeight:0.#} kg";
            if(bagStateText!=null)bagStateText.text=game.Inventory.IsEquipped(UpgradeKind.Backpack)?$"Balo Lv{game.Upgrades.GetLevel(UpgradeKind.Backpack)}  ·  {game.Inventory.Capacity} ô hành trang":$"Chưa đeo balo  ·  {CarriedInventory.BaseBagSlots} ô hành trang";
            if(warehouseCells!=null&&warehouseCells.Length>0)
            {
                var chunks=new List<(string id,int amount,int total)>();
                foreach(var r in game.Configuration.Resources)
                {int total=Stock.GetQuantity(r.Id),per=Math.Max(CarriedInventory.StackLimit,r.MaxStack);for(int n=total;n>0;n-=per)chunks.Add((r.Id,Math.Min(n,per),total));}
                int pages=Math.Max(1,(chunks.Count+warehouseCells.Length-1)/warehouseCells.Length);page=Mathf.Clamp(page,0,pages-1);
                for(int i=0;i<warehouseCells.Length;i++){int index=page*warehouseCells.Length+i;if(index<chunks.Count){var c=chunks[index];warehouseCells[i].Bind(null,c.id,c.total,c.amount);}else warehouseCells[i].Bind(null);}
                if(pageText!=null)pageText.text=$"Trang {page+1} / {pages}   ·   {Stock.TotalQuantity} "+"vật phẩm";
                if(previousPage!=null)previousPage.interactable=page>0;if(nextPage!=null)nextPage.interactable=page<pages-1;
            }
            foreach(var c in bagCells)if(c.selection!=null)c.selection.enabled=selectedArea==InventorySlotArea.Bag&&c.index==selectedIndex;
            foreach(var c in equipmentCells)if(c.selection!=null)c.selection.enabled=selectedArea==InventorySlotArea.Equipment&&c.index==selectedIndex;
            if(weaponCells!=null)foreach(var c in weaponCells)if(c.selection!=null)c.selection.enabled=selectedArea==InventorySlotArea.Weapon&&c.index==selectedIndex;
        }
        private void ArrangePaperdoll()
        {
            const float top=-174,step=76,gridTop=-604;
            int rows=Mathf.Max(1,Mathf.CeilToInt(game.Inventory.Capacity/10f));
            float height=-gridTop+rows*64+76;
            bool changed=!Mathf.Approximately(layoutWindow.sizeDelta.y,height);
            layoutWindow.sizeDelta=new Vector2(980,height);layoutWindow.anchoredPosition=new Vector2(-490,height*.5f);
            void At(Component c,float x,float y){if(c==null)return;var r=(RectTransform)c.transform;r.localScale=Vector3.one;r.anchoredPosition=new Vector2(x,y);}
            if(weaponCells!=null)for(int i=0;i<weaponCells.Length;i++){At(weaponCells[i],205,top-i*step);At(weaponCells[i].equipmentCaption,62,top-17-i*step);}
            for(int i=0;i<equipmentCells.Length;i++){At(equipmentCells[i],709,top-i*step);At(equipmentCells[i].equipmentCaption,790,top-17-i*step);}
            for(int i=0;i<bagCells.Length;i++)At(bagCells[i],174+i%10*64,gridTop-i/10*64);
            if(expandedBagFrame!=null){expandedBagFrame.gameObject.SetActive(true);expandedBagFrame.anchoredPosition=new Vector2(150,gridTop+12);expandedBagFrame.sizeDelta=new Vector2(680,rows*64+20);}
            if(quickSlotFrame!=null)quickSlotFrame.gameObject.SetActive(false);
            if(bagStateText!=null){At(bagStateText,300,-392);bagStateText.rectTransform.sizeDelta=new Vector2(380,28);bagStateText.alignment=TextAlignmentOptions.Center;}
            if(capacityText!=null){At(capacityText,174,-558);capacityText.rectTransform.sizeDelta=new Vector2(630,32);}
            if(closeLayoutButton!=null)closeLayoutButton.anchoredPosition=new Vector2(888,-40);
            if(changed)GetComponent<PanelMotion>()?.RefreshLayout();
        }
        private void EnsureWeaponCells()
        {
            if(layoutWindow==null||equipmentCells==null||equipmentCells.Length==0||weaponCells!=null&&weaponCells.Length>0)return;
            for(int i=0;i<equipmentCells.Length;i++)
                if(equipmentCells[i].equipmentCaption==null)equipmentCells[i].equipmentCaption=layoutWindow.Find("Visual Art/Socket label "+i)?.GetComponent<TMP_Text>();
            var template=equipmentCells[0];var cells=new InventorySlotView[CarriedInventory.WeaponSlotCount];
            for(int i=0;i<cells.Length;i++)
            {
                var cell=Instantiate(template,template.transform.parent);cell.name="Weapon Slot "+i;
                cell.owner=this;cell.area=InventorySlotArea.Weapon;cell.index=i;
                if(template.equipmentCaption!=null){cell.equipmentCaption=Instantiate(template.equipmentCaption,template.equipmentCaption.transform.parent);cell.equipmentCaption.name="Weapon label "+i;}
                cells[i]=cell;
            }
            weaponCells=cells;
            var title=layoutWindow.Find("Equipment Title")?.GetComponent<TMP_Text>();
            if(title!=null)
            {
                title.text="VŨ KHÍ";
                var right=Instantiate(title,title.transform.parent);right.name="Armor Title";right.text="TRANG PHỤC";
                var r=right.rectTransform;r.anchoredPosition=new Vector2(790,r.anchoredPosition.y);
            }
            var hint=layoutWindow.Find("Hint")?.GetComponent<TMP_Text>();if(hint!=null)hint.text="Kéo thả vũ khí, giáp và đồ vào ô phù hợp  ·  [I] đóng";
        }
        public const int MaxBagCells = 60;
        public bool UsesStyledBackpack { get; private set; }
        public RectTransform StyledWindow { get; private set; }
        public JournalMenu Journal { get; private set; }
        public JournalMenu EnsureJournal() { AdoptStyledBackpack(); return Journal; }
        private bool adoptTried;
        private void AdoptStyledBackpack()
        {
            if (adoptTried) return; adoptTried = true;
            var lib = FeedbackUILibrary.Instance;
            var prefab = lib == null ? null : lib.journal != null ? lib.journal : lib.backpack;
            if (prefab == null || backpack == null || (warehouseCells != null && warehouseCells.Length > 0)) return;
            var holder = new GameObject("Styled Holder"); holder.SetActive(false);
            var view = Instantiate(prefab, holder.transform, false);
            var journal = view.GetComponent<MineDemo.VFX.HunterJournalDisplay>();
            var d = journal != null ? journal.backpack : view.GetComponentInChildren<MineDemo.VFX.InventoryPanelDisplay>(true);
            if (d == null || d.slots == null || d.slots.Length == 0) { Destroy(holder); return; }
            InventorySlotView Slot(Button cell, InventorySlotArea area, int index, Image icon, TMP_Text amount, Image selected)
            {
                var v = cell.gameObject.AddComponent<InventorySlotView>();
                v.owner = this; v.area = area; v.index = index;
                v.icon = icon != null ? icon : cell.transform.Find("Icon")?.GetComponent<Image>();
                v.quantity = amount != null ? amount : cell.transform.Find("Quantity")?.GetComponent<TMP_Text>();
                v.selection = selected != null ? selected : cell.transform.Find("Selection")?.GetComponent<Image>();
                v.emptyGlyph = cell.transform.Find("Empty glyph")?.GetComponent<Image>();
                return v;
            }
            var weapons = new InventorySlotView[d.weaponSlots.Length];
            for (int i = 0; i < weapons.Length; i++) weapons[i] = Slot(d.weaponSlots[i], InventorySlotArea.Weapon, i, null, null, null);
            var armour = new InventorySlotView[d.equipmentSlots.Length];
            for (int i = 0; i < armour.Length; i++) armour[i] = Slot(d.equipmentSlots[i], InventorySlotArea.Equipment, i, null, null, null);
            var first = (RectTransform)d.slots[0].transform; var root = (RectTransform)view.transform;
            float step = d.slots.Length > 1 ? ((RectTransform)d.slots[1].transform).anchoredPosition.x - first.anchoredPosition.x : 44;
            var viewport = new GameObject("Bag Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(first.parent, false); viewport.anchorMin = viewport.anchorMax = new Vector2(.5f, .5f); viewport.pivot = new Vector2(.5f, 1);
            viewport.sizeDelta = new Vector2(step * 10 + 4, step * 2 + 4);
            viewport.anchoredPosition = new Vector2(0, first.anchoredPosition.y + step * .5f + 2);
            var hit = viewport.GetComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = new GameObject("Bag Cells", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false); content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = step * .5f;
            var bag = new List<InventorySlotView>();
            for (int i = 0; i < MaxBagCells; i++)
            {
                var cell = i < d.slots.Length ? d.slots[i] : Instantiate(d.slots[0], content, false);
                cell.name = "Item slot " + i;
                var rt = (RectTransform)cell.transform; rt.SetParent(content, false);
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.anchoredPosition = new Vector2((i % 10 - 4.5f) * step, -(i / 10) * step - step * .5f - 2);
                bag.Add(Slot(cell, InventorySlotArea.Bag, i, i < d.slotIcons.Length ? d.slotIcons[i] : null, i < d.amounts.Length ? d.amounts[i] : null, i < d.selection.Length ? d.selection[i] : null));
            }
            content.sizeDelta = new Vector2(step * 10 + 4, step * MaxBagCells / 10 + 4);
            bagCells = bag.ToArray(); equipmentCells = armour; weaponCells = weapons;
            avatar = d.avatar; capacityText = d.capacity; capacityFill = d.capacityFill; bagStateText = d.bagState;
            if (d.status != null) statusText = d.status;
            verticalPaperdoll = false; layoutWindow = null; expandedBagFrame = null; quickSlotFrame = null; closeLayoutButton = null;
            if (d.close != null) d.close.onClick.AddListener(() => backpack.Close());
            foreach (var b in new[] { d.previous, d.next, d.dropOne, d.dropStack, d.descriptionClose }) if (b != null) b.gameObject.SetActive(false);
            if (d.descriptionPanel != null) d.descriptionPanel.gameObject.SetActive(false);
            if (d.descriptionShade != null) d.descriptionShade.SetActive(false);
            if (d.page != null) d.page.gameObject.SetActive(false);
            if (d.weightQuote != null) styledWeight = d.weightQuote;
            if (journal != null) { d.Unbind(); d.enabled = false; }
            else DestroyImmediate(d);
            foreach (Transform child in transform) if (child != view.transform) child.gameObject.SetActive(false);
            if (journal != null)
            {
                var area = new GameObject("Journal Area", typeof(RectTransform)).GetComponent<RectTransform>(); area.SetParent(transform, false);
                area.anchorMin = area.anchorMax = new Vector2(.5f, .5f);
                var canvasRect = (RectTransform)GetComponentInParent<Canvas>(true).rootCanvas.transform; area.sizeDelta = canvasRect.rect.size;
                view.transform.SetParent(area, false); view.name = "Hunter Journal";
                var binder = view.AddComponent<JournalMenu>(); binder.Setup(journal, backpack); Journal = binder;
                journal.PageChanged += _ => HideInfo();
            }
            else { view.transform.SetParent(transform, false); view.name = "Woodland Backpack"; }
            WindowFit.Grow(root, 1.6f);
            view.SetActive(true);
            if (dragIcon != null) { dragIcon.transform.SetParent(view.transform, true); dragIcon.transform.SetAsLastSibling(); }
            Destroy(holder);
            StyledWindow = root; UsesStyledBackpack = true;
        }
        private TMP_Text styledWeight;

        private static SlotArea AreaOf(InventorySlotArea area)=>area==InventorySlotArea.Weapon?SlotArea.Weapon:area==InventorySlotArea.Equipment?SlotArea.Armor:SlotArea.Bag;
        public void SelectBagSlot(int i){if(i>=0&&i<bagCells.Length&&i<game.Inventory.Capacity)Select(bagCells[i]);}
        public void Select(InventorySlotView cell)
        {
            if(!IsOpen)return;selectedIndex=cell.index;selectedArea=cell.area;
            var item=cell.Item;string id=cell.ResourceId??item?.Resource?.Id;
            if(selectedIcon!=null){selectedIcon.sprite=cell.icon.sprite;selectedIcon.enabled=selectedIcon.sprite!=null;}
            if(id!=null)
            {
                var r=game.Configuration.FindResource(id);
                if(selectedText!=null)selectedText.text=$"{UiTheme.NameFor(r)}  ×{(cell.ResourceId!=null?cell.Amount:item.Quantity)}"+(Modal?"\n":"  ·  ")+$"{r.SellingPrice} Coin / đơn vị";
                if(backpack!=null)backpack.SelectResource(r);
                if(!Modal&&cell.area==InventorySlotArea.Bag&&item?.Resource!=null){ShowInfo(cell.index);PlaceInfoAt(PointerOr(cell));}else HideInfo();
            }
            else if(item?.Equipment!=null)
            {var kind=item.Equipment.Value;if(selectedText!=null)selectedText.text=game.Upgrades.GetDefinition(kind).NameAtLevel(game.Upgrades.GetLevel(kind))+(Modal?"\n":"  ·  ")+"Kéo thả để trang bị.";}
            else if(selectedText!=null)selectedText.text="Ô trống";
            Refresh();
        }
        public void BeginDrag(InventorySlotView cell,PointerEventData e)
        {
            EndDrag();if(!IsOpen||cell.owner!=this||(cell.Item==null&&cell.ResourceId==null))return;
            source=cell;expected=cell.Item;dragResource=cell.ResourceId;dragAmount=cell.Amount;expectedStored=cell.StoredAtBind;
            if(dragIcon!=null){dragIcon.sprite=cell.icon.sprite;dragIcon.gameObject.SetActive(true);MoveDrag(e);}
        }
        public void MoveDrag(PointerEventData e)
        {
            if(source==null||dragIcon==null)return;
            var parent=(RectTransform)dragIcon.transform.parent;var canvas=dragIcon.GetComponentInParent<Canvas>();
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,e.position,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var position))dragIcon.rectTransform.localPosition=position;
        }
        public bool DropOn(InventorySlotView target)
        {
            if(source==null||!IsOpen||target.owner!=this)return false;
            bool ok=false;string reason="Ô trang bị chỉ nhận dụng cụ.";
            if(source.area==InventorySlotArea.Warehouse&&target.area==InventorySlotArea.Bag)
                ok=ChestMode?TakeFromChest(target.index,out reason):game.Inventory.TryWithdrawStack(dragResource,dragAmount,expectedStored,target.index,out reason);
            else if(source.area==InventorySlotArea.Bag&&target.area==InventorySlotArea.Warehouse)
                ok=ChestMode?PutInChest(source.index,expected,out reason):game.Inventory.TryDepositStack(source.index,expected,out reason);
            else if(source.area!=InventorySlotArea.Warehouse&&target.area!=InventorySlotArea.Warehouse)
                ok=game.Inventory.TryMove(AreaOf(source.area),source.index,AreaOf(target.area),target.index,expected,out reason);
            if(statusText!=null)statusText.text=reason;
            EndDrag();Refresh();return ok;
        }
        private bool TakeFromChest(int slot,out string reason)
        {
            reason="Rương đã thay đổi hoặc túi không đủ chỗ.";
            var there=game.Inventory.GetSlot(slot);
            if(chestStock.GetQuantity(dragResource)!=expectedStored||there!=null&&there.Resource?.Id!=dragResource)return false;
            if(!game.Inventory.TryMoveFrom(chestStock,dragResource,dragAmount,-1,slot))return false;
            reason=$"Đã lấy {dragAmount} {UiTheme.NameFor(game.Configuration.FindResource(dragResource))} vào túi.";return true;
        }
        private bool PutInChest(int slot,CarriedInventory.SlotItem item,out string reason)
        {
            var r=item?.Resource;
            if(r==null){reason="Balo và dụng cụ không cất vào đây; kéo sang ô trang bị.";return false;}
            if(chestAccepts!=null&&!chestAccepts(r)){reason=chestRefusal;return false;}
            if(!ReferenceEquals(game.Inventory.GetSlot(slot),item)||!game.Inventory.TryMoveTo(chestStock,r.Id,item.Quantity)){reason="Không cất được, túi hoặc rương đã thay đổi.";return false;}
            reason=$"Đã cất {item.Quantity} {UiTheme.NameFor(r)}.";return true;
        }
        public void EndDrag(){source=null;expected=null;dragResource=null;if(dragIcon!=null)dragIcon.gameObject.SetActive(false);}
        public void EndDrag(PointerEventData e)
        {
            if(source!=null&&!Modal&&source.area==InventorySlotArea.Bag&&expected?.Resource!=null&&!OverWindow(e.position))
            {int slot=source.index,amount=expected.Quantity;EndDrag();DropToGround(slot,amount);Refresh();return;}
            EndDrag();
        }
        private bool OverWindow(Vector2 screen)
        {
            var window=layoutWindow!=null?layoutWindow:(RectTransform)transform;var canvas=window.GetComponentInParent<Canvas>();
            return RectTransformUtility.RectangleContainsScreenPoint(window,screen,canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null);
        }
        public bool DropToGround(int slot,int amount)
        {
            var item=game.Inventory.GetSlot(slot);var r=item?.Resource;
            if(r==null||amount<1)return false;amount=Mathf.Min(amount,item.Quantity);
            var mover=UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();if(mover==null)return false;
            if(!game.Inventory.TryRemove(r,amount)){if(statusText!=null)statusText.text="Không vứt được vật phẩm này.";return false;}
            var drop=new GameObject(r.DisplayName+" Resource");
            drop.transform.position=(Vector2)mover.transform.position+mover.FacingDirection.normalized*.7f+new Vector2(0,.1f);
            if(r.Sprite!=null)drop.transform.localScale=Vector3.one*(.55f/Mathf.Max(.01f,Mathf.Max(r.Sprite.bounds.size.x,r.Sprite.bounds.size.y)));
            drop.AddComponent<MineDemo.Mining.ResourcePickup>().Initialize(r,amount);
            if(statusText!=null)statusText.text=$"Đã vứt {amount} {r.DisplayName} xuống đất.";
            LastDropped=r;HideInfo();return true;
        }
        public MineDemo.Mining.ResourceDefinition LastDropped{get;private set;}

        private RectTransform infoPanel;private Image infoIcon;private TMP_Text infoName,infoText;private Button dropOne,dropAll;private int infoSlot=-1;
        public bool InfoVisible=>infoPanel!=null&&infoPanel.gameObject.activeSelf&&infoSlot>=0;
        public const float InfoScale = 1.3f;
        public void ShowInfo(int slot)
        {
            var item=game.Inventory.GetSlot(slot);var r=item?.Resource;if(r==null){HideInfo();return;}
            BuildInfo();infoSlot=slot;infoPanel.gameObject.SetActive(true);infoPanel.SetAsLastSibling();PixelFontApplier.ApplyNow(infoPanel);
            string kind=r.IsTool?"Vũ khí":r.IsWearable?(r.Wear==MineDemo.Mining.WearSlot.Clothes?"Quần áo":"Trang sức"):r.IsFood?"Thực phẩm":"Vật phẩm";
            string extra=r.IsTool||r.IsWearable?TradeUI.Describe(r):"";
            if(styledInfo!=null)
            {
                string about=r.IsTool?"Vũ khí cầm tay. Mỗi lần dùng hao mòn một chút; sửa ở lò rèn khi độ bền xuống thấp."
                    :r.IsWearable?"Trang bị mặc lên người, giữ bạn an toàn hơn trong rừng."
                    :r.IsFood?"Nguyên liệu nấu ăn: cất vào kho bếp nhà hàng để nấu món, hoặc bán ở chợ."
                    :"Vật phẩm thu được khi đi săn, có thể bán ở chợ.";
                styledInfo.view.SetItem(r.Sprite,UiTheme.NameFor(r),$"{kind}  ·  ×{item.Quantity}",about,extra.Replace(" · ","\n"),$"{r.Weight:0.##} kg",$"{r.SellingPrice}");
                if(MineDemo.Progression.WeaponWear.Wears(r))styledInfo.SetDurability(game.Wear.Current(r),game.Wear.Max(r));
                styledInfo.dropStack.gameObject.SetActive(item.Quantity>1);styledInfo.RefreshLayout();
                return;
            }
            infoIcon.sprite=r.Sprite;infoIcon.enabled=r.Sprite!=null;infoName.text=UiTheme.NameFor(r);
            if(MineDemo.Progression.WeaponWear.Wears(r))extra+=$"\nĐộ bền {game.Wear.Current(r)} / {game.Wear.Max(r)}";
            infoText.text=$"{kind}  ·  ×{item.Quantity}\nNặng {r.Weight:0.##} kg / cái  ·  Bán {r.SellingPrice} vàng"+(extra.Length>0?"\n"+extra:"");
            dropAll.gameObject.SetActive(item.Quantity>1);
        }
        public Vector2 InfoAnchorScreen { get; private set; }
        private static Vector2 PointerOr(InventorySlotView cell)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null) return mouse.position.ReadValue();
            return RectTransformUtility.WorldToScreenPoint(null, cell.transform.position);
        }
        public void PlaceInfoAt(Vector2 screen)
        {
            if (infoPanel == null || !(infoPanel.parent is RectTransform area)) return;
            InfoAnchorScreen = screen;
            var canvas = infoPanel.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, cam, out var local)) return;
            const float gap = 14f;
            var size = infoPanel.sizeDelta * infoPanel.localScale.x; var r = area.rect;
            bool left = local.x + gap + size.x > r.xMax, up = local.y - gap - size.y < r.yMin;
            infoPanel.anchorMin = infoPanel.anchorMax = new Vector2(.5f, .5f);
            infoPanel.pivot = new Vector2(left ? 1 : 0, up ? 0 : 1);
            var at = local + new Vector2(left ? -gap : gap, up ? gap : -gap);
            at.x = left ? Mathf.Clamp(at.x, r.xMin + size.x, r.xMax) : Mathf.Clamp(at.x, r.xMin, r.xMax - size.x);
            at.y = up ? Mathf.Clamp(at.y, r.yMin, r.yMax - size.y) : Mathf.Clamp(at.y, r.yMin + size.y, r.yMax);
            infoPanel.anchoredPosition = at - r.center;
        }
        public void HideInfo()
        {
            infoSlot=-1;if(infoPanel==null||!infoPanel.gameObject.activeSelf)return;
            var go=infoPanel.gameObject;
            if(styledInfo!=null)MineDemo.VFX.ItemDetailMotion.CloseView(go,()=>{if(infoSlot<0&&go!=null)go.SetActive(false);});
            else go.SetActive(false);
        }
        private MineDemo.VFX.ItemDetailPresentation styledInfo;
        private void BuildInfo()
        {
            if(infoPanel!=null)return;
            var canvas=(dragIcon!=null?dragIcon.canvas:GetComponentInParent<Canvas>()).rootCanvas;
            var styled=FeedbackUILibrary.Instance!=null?FeedbackUILibrary.Instance.itemDetails:null;
            if(styled!=null)
            {
                var go=Instantiate(styled,canvas.transform,false);go.name="Item Info";infoPanel=(RectTransform)go.transform;
                infoPanel.localScale=Vector3.one*InfoScale;
                var layer=go.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=30000;go.AddComponent<GraphicRaycaster>();
                var cg=go.GetComponent<CanvasGroup>();if(cg==null)cg=go.AddComponent<CanvasGroup>();cg.ignoreParentGroups=true;
                styledInfo=go.GetComponent<MineDemo.VFX.ItemDetailPresentation>();
                styledInfo.close.onClick.AddListener(HideInfo);
                styledInfo.dropOne.onClick.AddListener(()=>{if(infoSlot>=0)DropToGround(infoSlot,1);});
                styledInfo.dropStack.onClick.AddListener(()=>{if(infoSlot>=0)DropToGround(infoSlot,game.Inventory.GetSlot(infoSlot)?.Quantity??0);});
                go.SetActive(false);
                return;
            }
            var font=capacityText!=null?capacityText.font:null;
            RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,Color color)
            {var go=new GameObject(name,typeof(RectTransform),typeof(Image));var rt=(RectTransform)go.transform;rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=rt.pivot=anchor;rt.anchoredPosition=pos;rt.sizeDelta=size;go.GetComponent<Image>().color=color;return rt;}
            TMP_Text Label(Transform parent,string text,float size,Vector2 anchor,Vector2 pos,Vector2 box,TextAlignmentOptions align)
            {var rt=(RectTransform)new GameObject("Text",typeof(RectTransform)).transform;rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=rt.pivot=anchor;rt.anchoredPosition=pos;rt.sizeDelta=box;var t=rt.gameObject.AddComponent<TextMeshProUGUI>();if(font!=null)t.font=font;t.text=text;t.fontSize=size;t.alignment=align;t.color=new Color(1,.93f,.8f);t.raycastTarget=false;return t;}
            infoPanel=Box(canvas.transform,"Item Info",new Vector2(1,.5f),new Vector2(-16,0),new Vector2(300,270),new Color(.17f,.11f,.08f,.97f));
            var own=infoPanel.gameObject.AddComponent<Canvas>();own.overrideSorting=true;own.sortingOrder=30000;infoPanel.gameObject.AddComponent<GraphicRaycaster>();infoPanel.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups=true;
            var outline=infoPanel.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.78f,.58f,.3f);outline.effectDistance=new Vector2(2,-2);
            infoIcon=Box(infoPanel,"Icon",new Vector2(0,1),new Vector2(14,-14),new Vector2(56,56),Color.white).GetComponent<Image>();infoIcon.preserveAspect=true;
            infoName=Label(infoPanel,"",22,new Vector2(0,1),new Vector2(80,-18),new Vector2(205,50),TextAlignmentOptions.Left);infoName.fontStyle=FontStyles.Bold;infoName.color=new Color(1,.84f,.35f);
            infoText=Label(infoPanel,"",16,new Vector2(0,1),new Vector2(14,-82),new Vector2(272,120),TextAlignmentOptions.TopLeft);
            Button Btn(string text,Vector2 pos,UnityEngine.Events.UnityAction act)
            {var rt=Box(infoPanel,"Button "+text,new Vector2(0,0),pos,new Vector2(130,40),new Color(.5f,.22f,.16f));var b=rt.gameObject.AddComponent<Button>();b.onClick.AddListener(act);var t=Label(rt,text,17,new Vector2(.5f,.5f),Vector2.zero,new Vector2(130,40),TextAlignmentOptions.Center);t.fontStyle=FontStyles.Bold;return b;}
            dropOne=Btn("VỨT 1",new Vector2(14,14),()=>{if(infoSlot>=0)DropToGround(infoSlot,1);});
            dropAll=Btn("VỨT CẢ CHỒNG",new Vector2(156,14),()=>{if(infoSlot>=0)DropToGround(infoSlot,game.Inventory.GetSlot(infoSlot)?.Quantity??0);});
            var close=Box(infoPanel,"Close",new Vector2(1,1),new Vector2(-8,-8),new Vector2(28,28),new Color(.45f,.2f,.15f));close.gameObject.AddComponent<Button>().onClick.AddListener(HideInfo);
            Label(close,"X",15,new Vector2(.5f,.5f),Vector2.zero,new Vector2(28,28),TextAlignmentOptions.Center);
            infoPanel.localScale = Vector3.one * InfoScale;
            infoPanel.gameObject.SetActive(false);
        }
        private void Previous(){page--;Refresh();}private void Next(){page++;Refresh();}
    }
}
