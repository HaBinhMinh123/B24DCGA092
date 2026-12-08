using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class CommercePanelDisplay : MonoBehaviour
    {
        [Serializable] public sealed class Item
        {
            public string name,description,status,category,attributes,weight;public Sprite icon;public int unitPrice,quantityLimit=1;public bool available=true;
        }
        public bool selling;
        public Item[] items;
        public Button[] itemButtons;
        public Image[] selectionFrames;
        public Image selectedIcon;
        public TMP_Text selectedName,description,unitPrice,totalPrice,quantityText,statusText,coinsText;
        public Button buyTab,sellTab,minus,plus,max,confirm,close,cornerClose;
        public ItemDescriptionDisplay itemDescription;
        public ScrollRect catalogScroll;
        public CommerceInteractionFeedback feedback;
        public event Action<int,int> TransactionRequested;
        public event Action<bool> ModeRequested;
        public event Action CloseRequested;
        public int SelectedIndex{get;private set;}
        public int Quantity{get;private set;}=1;
        UnityAction[] selectionActions;
        void OnEnable()
        {
            selectionActions=new UnityAction[itemButtons.Length];for(int i=0;i<itemButtons.Length;i++){int index=i;selectionActions[i]=()=>Select(index);itemButtons[i].onClick.AddListener(selectionActions[i]);}
            minus.onClick.AddListener(Less);plus.onClick.AddListener(More);max.onClick.AddListener(Maximum);confirm.onClick.AddListener(Confirm);close.onClick.AddListener(Close);buyTab.onClick.AddListener(Buy);sellTab.onClick.AddListener(Sell);Select(0);
            if(cornerClose)cornerClose.onClick.AddListener(Close);
        }
        void OnDisable()
        {
            if(selectionActions!=null)for(int i=0;i<itemButtons.Length;i++)itemButtons[i].onClick.RemoveListener(selectionActions[i]);
            minus.onClick.RemoveListener(Less);plus.onClick.RemoveListener(More);max.onClick.RemoveListener(Maximum);confirm.onClick.RemoveListener(Confirm);close.onClick.RemoveListener(Close);buyTab.onClick.RemoveListener(Buy);sellTab.onClick.RemoveListener(Sell);
            if(cornerClose)cornerClose.onClick.RemoveListener(Close);
        }
        public void Select(int index){if(items==null||items.Length==0){Refresh();return;}if(index<0 || index>=items.Length)return;SelectedIndex=index;Quantity=1;Refresh();if(feedback)feedback.Selection();}
        void Less(){if(items==null||items.Length==0)return;Quantity=Mathf.Max(1,Quantity-1);Refresh();if(feedback)feedback.QuantityChanged();}void More(){if(items==null||items.Length==0)return;Quantity=Mathf.Min(Mathf.Max(1,items[SelectedIndex].quantityLimit),Quantity+1);Refresh();if(feedback)feedback.QuantityChanged();}void Maximum(){if(items==null||items.Length==0)return;Quantity=Mathf.Max(1,items[SelectedIndex].quantityLimit);Refresh();if(feedback)feedback.QuantityChanged();}
        void Confirm(){if(confirm.interactable){if(feedback)feedback.Requested();TransactionRequested?.Invoke(SelectedIndex,Quantity);if(feedback)feedback.ObserveStatus();}}void Close()=>WindowMotion.CloseView(gameObject,()=>CloseRequested?.Invoke());void Buy()=>ModeRequested?.Invoke(false);void Sell()=>ModeRequested?.Invoke(true);
        public void ResolveTransaction(bool accepted,string message){if(feedback)feedback.Resolve(accepted,message);}
        public void Refresh()
        {
            bool any=items!=null&&items.Length>0;for(int i=0;i<itemButtons.Length;i++)itemButtons[i].gameObject.SetActive(any&&i<items.Length);
            if(!any){selectedName.text="Chưa có vật phẩm";description.text=selling?"Balo chưa có vật phẩm để bán.":"Cửa hàng chưa có hàng.";selectedIcon.enabled=false;unitPrice.text="";totalPrice.text="—";quantityText.text="0";statusText.text="Danh sách trống";confirm.interactable=minus.interactable=plus.interactable=max.interactable=false;if(itemDescription)itemDescription.SetItem(null,selectedName.text,"",description.text,"","","");return;}
            SelectedIndex=Mathf.Clamp(SelectedIndex,0,items.Length-1);var item=items[SelectedIndex];Quantity=Mathf.Clamp(Quantity,1,Mathf.Max(1,item.quantityLimit));
            selectedName.text=item.name;description.text=item.description;selectedIcon.sprite=item.icon;selectedIcon.enabled=item.icon;unitPrice.text=item.unitPrice.ToString("N0")+" vàng / món";quantityText.text=Quantity.ToString();totalPrice.text=((long)item.unitPrice*Quantity).ToString("N0")+" vàng";
            statusText.text=item.status;confirm.interactable=item.available && item.quantityLimit>0;minus.interactable=Quantity>1;plus.interactable=item.available&&Quantity<item.quantityLimit;max.interactable=item.available&&item.quantityLimit>1;buyTab.interactable=selling;sellTab.interactable=!selling;
            if(itemDescription)itemDescription.SetItem(item.icon,item.name,item.category,item.description,item.attributes,item.weight,unitPrice.text);
            for(int i=0;i<selectionFrames.Length;i++)selectionFrames[i].color=i==SelectedIndex?new Color(.88f,.73f,.43f):new Color(.32f,.27f,.2f);
        }
    }
}
