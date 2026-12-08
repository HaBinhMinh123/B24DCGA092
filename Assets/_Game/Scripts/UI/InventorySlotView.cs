using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MineDemo.UI
{
    public enum InventorySlotArea { Bag, Equipment, Warehouse, Weapon }
    public sealed class InventorySlotView : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IDropHandler,IPointerClickHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public SlotInventoryUI owner;
        public InventorySlotArea area;
        public int index;
        public Image icon;
        public TMP_Text quantity;
        public Image selection;
        public Image hover,emptyGlyph;
        public GameObject quantityBadge;
        public TMP_Text equipmentCaption;
        public CarriedInventory.SlotItem Item {get;private set;}
        public string ResourceId {get;private set;}
        public int StoredAtBind {get;private set;}
        public int Amount {get;private set;}
        public void Bind(CarriedInventory.SlotItem item,string resourceId=null,int stored=0,int amount=0)
        {
            Item=item;ResourceId=resourceId;StoredAtBind=stored;Amount=amount;
            var game=GameSession.Instance;
            icon.sprite=resourceId!=null?game.Configuration.FindResource(resourceId)?.Sprite:SlotInventoryUI.IconFor(game,item);
            icon.enabled=icon.sprite!=null;quantity.text=resourceId!=null?amount.ToString():item?.Resource!=null&&item.Resource.MaxStack>1?item.Quantity.ToString():"";
            if(emptyGlyph!=null)emptyGlyph.enabled=!icon.enabled;
            if(quantityBadge!=null)quantityBadge.SetActive(quantity.text.Length>0);
            if(equipmentCaption!=null)
            {
                string slot=area==InventorySlotArea.Weapon?CarriedInventory.WeaponSlotNames[index]:CarriedInventory.ArmorSlotNames[index];
                var kind=item?.Equipment;
                equipmentCaption.text=kind!=null?$"Balo · Lv{game.Upgrades.GetLevel(kind.Value)}":item?.Resource!=null?item.Resource.DisplayName:slot;
                equipmentCaption.color=item!=null?new Color(.95f,.86f,.66f):new Color(.62f,.58f,.5f);
            }
        }
        public void OnPointerEnter(PointerEventData e){if(hover!=null)hover.enabled=true;}
        public void OnPointerExit(PointerEventData e){if(hover!=null)hover.enabled=false;}
        private void OnDisable(){if(hover!=null)hover.enabled=false;}
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)owner.Select(this);}
        public void OnBeginDrag(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)owner.BeginDrag(this,e);}
        public void OnDrag(PointerEventData e)=>owner.MoveDrag(e);
        public void OnEndDrag(PointerEventData e)=>owner.EndDrag(e);
        public void OnDrop(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)owner.DropOn(this);}
    }
}
