using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class InventoryPanelDisplay : MonoBehaviour
    {
        [Serializable] public sealed class Item
        {public Sprite icon;public string name,category,description,attributes,weight,price;public int quantity;}
        public Button[] slots;
        public Image[] slotIcons,selection;
        public TMP_Text[] amounts;
        public Item[] items;
        public TMP_Text capacity,status,page;
        public Image capacityFill;
        public Button close,previous,next;
        public ItemDescriptionDisplay descriptionPanel;
        public Button descriptionClose;
        public GameObject descriptionShade;
        public Button dropOne,dropStack;
        public bool allowDrop=true;
        public Button[] equipmentSlots,weaponSlots;
        public Image avatar;
        public TMP_Text bagState;
        public TMP_Text weightQuote;
        int selectedIndex=-1;
        public event Action<int> ItemSelected;
        public event Action<int> PageRequested;
        public event Action CloseRequested;
        public event Action<int,int> DropRequested;
        UnityAction[] actions;
        void OnEnable()=>Bind();
        public void Bind()
        {
            if(actions!=null||slots==null||!close||!descriptionClose)return;
            actions=new UnityAction[slots.Length];for(int i=0;i<slots.Length;i++){int index=i;actions[i]=()=>Select(index);slots[i].onClick.AddListener(actions[i]);}
            close.onClick.AddListener(Close);descriptionClose.onClick.AddListener(HideDescription);if(previous)previous.onClick.AddListener(Previous);if(next)next.onClick.AddListener(Next);Refresh();HideDescription();
            dropOne.onClick.AddListener(DropOne);dropStack.onClick.AddListener(DropStack);
        }
        void OnDisable()=>Unbind();
        public void Unbind()
        {
            if(actions==null)return;
            if(actions!=null)for(int i=0;i<actions.Length;i++)slots[i].onClick.RemoveListener(actions[i]);close.onClick.RemoveListener(Close);descriptionClose.onClick.RemoveListener(HideDescription);if(previous)previous.onClick.RemoveListener(Previous);if(next)next.onClick.RemoveListener(Next);HideDescription();
            dropOne.onClick.RemoveListener(DropOne);dropStack.onClick.RemoveListener(DropStack);
            actions=null;
        }
        void Previous()=>PageRequested?.Invoke(-1);void Next()=>PageRequested?.Invoke(1);void Close(){HideDescription();WindowMotion.CloseView(gameObject,()=>CloseRequested?.Invoke());}
        void DropOne(){if(selectedIndex>=0)DropRequested?.Invoke(selectedIndex,1);}void DropStack(){if(selectedIndex>=0&&selectedIndex<items.Length)DropRequested?.Invoke(selectedIndex,items[selectedIndex].quantity);}
        public void HideDescription()
        {
            void Done(){if(descriptionPanel)descriptionPanel.gameObject.SetActive(false);if(descriptionShade)descriptionShade.SetActive(false);selectedIndex=-1;}
            if(descriptionPanel&&gameObject.activeInHierarchy)ItemDetailMotion.CloseView(descriptionPanel.gameObject,Done);else Done();
        }
        public void Refresh()
        {
            for(int i=0;i<slots.Length;i++){bool filled=items!=null&&i<items.Length&&items[i]!=null&&items[i].quantity>0;slotIcons[i].enabled=filled;slotIcons[i].sprite=filled?items[i].icon:null;amounts[i].text=filled&&items[i].quantity>1?items[i].quantity.ToString():"";selection[i].enabled=false;}
        }
        public void Select(int index)
        {
            if(index<0||items==null||index>=items.Length||items[index]==null||items[index].quantity<=0){HideDescription();return;}
            var item=items[index];for(int i=0;i<selection.Length;i++)selection[i].enabled=i==index;
            selectedIndex=index;dropOne.gameObject.SetActive(allowDrop);dropStack.gameObject.SetActive(allowDrop&&item.quantity>1);
            if(descriptionShade)descriptionShade.SetActive(true);
            descriptionPanel.SetItem(item.icon,item.name,item.category+" · ×"+item.quantity,item.description,item.attributes,item.weight,item.price);
            descriptionPanel.gameObject.SetActive(true);descriptionPanel.transform.SetAsLastSibling();ItemSelected?.Invoke(index);
            var motion=descriptionPanel.GetComponent<WindowMotion>();if(motion)motion.Show();
        }
    }
}
