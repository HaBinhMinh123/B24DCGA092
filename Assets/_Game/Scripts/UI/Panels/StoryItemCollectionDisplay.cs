using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class StoryItemCollectionDisplay : MonoBehaviour
    {
        [Serializable] public sealed class Entry
        {
            public string id,title,origin,description;
            public Sprite icon;
            public bool isNew;
        }
        public Button[] slots;
        public Image[] icons,selected,newMarks;
        public Button previous,next;
        public TMP_Text countLabel,pageLabel,itemTitle,originLabel,descriptionLabel,emptyLabel;
        public Image hero,rule;
        public CanvasGroup identity;
        public RectTransform heroPivot;
        public ScrollRect descriptionScroll;
        public int heroPixels=128;
        public event Action<string> Viewed;
        public Entry[] Entries { get; private set; }=Array.Empty<Entry>();
        public int SelectedIndex { get; private set; }=-1;
        public int PageIndex { get; private set; }
        public int NewCount=>Entries.Count(e=>e.isNew);
        UnityAction[] handlers;
        float reveal=1;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        void OnEnable(){Bind();Refresh();}
        void OnDisable()
        {
            if(handlers==null)return;for(int i=0;i<slots.Length;i++)slots[i].onClick.RemoveListener(handlers[i]);
            previous.onClick.RemoveListener(Previous);next.onClick.RemoveListener(Next);handlers=null;reveal=1;
        }
        public void Bind()
        {
            if(handlers!=null||slots==null||!previous||!next)return;
            handlers=new UnityAction[slots.Length];for(int i=0;i<slots.Length;i++){int n=i;handlers[i]=()=>SelectSlot(n);slots[i].onClick.AddListener(handlers[i]);}
            previous.onClick.AddListener(Previous);next.onClick.AddListener(Next);
        }
        public void SetEntries(Entry[] entries)
        {
            string old=SelectedIndex>=0&&SelectedIndex<Entries.Length?Entries[SelectedIndex].id:null;
            Entries=(entries??Array.Empty<Entry>()).Where(e=>e!=null).ToArray();
            SelectedIndex=old==null?-1:Array.FindIndex(Entries,e=>e.id==old);
            if(SelectedIndex<0&&Entries.Length>0)SelectedIndex=0;
            PageIndex=SelectedIndex>=0?SelectedIndex/slots.Length:0;Refresh();ShowDetail();
        }
        void Previous()=>SetPage(PageIndex-1);
        void Next()=>SetPage(PageIndex+1);
        public void SetPage(int value)
        {
            int max=Mathf.Max(0,(Entries.Length-1)/slots.Length);PageIndex=Mathf.Clamp(value,0,max);Refresh();
        }
        public void SelectSlot(int slot)
        {
            int index=PageIndex*slots.Length+slot;
            if(slot<0||slot>=slots.Length||index>=Entries.Length)return;
            SelectedIndex=index;Refresh();ShowDetail();Viewed?.Invoke(Entries[index].id);
        }
        public void Refresh()
        {
            if(slots==null||!countLabel)return;
            countLabel.text=Entries.Length+" KỶ VẬT";pageLabel.text=$"{PageIndex+1} / {Mathf.Max(1,Mathf.CeilToInt(Entries.Length/(float)slots.Length))}";
            previous.interactable=PageIndex>0;next.interactable=(PageIndex+1)*slots.Length<Entries.Length;
            for(int i=0;i<slots.Length;i++)
            {
                int at=PageIndex*slots.Length+i;bool filled=at<Entries.Length;
                icons[i].enabled=filled&&Entries[at].icon;icons[i].sprite=filled?Entries[at].icon:null;
                selected[i].enabled=filled&&at==SelectedIndex;newMarks[i].enabled=filled&&Entries[at].isNew;slots[i].interactable=filled;
            }
        }
        void ShowDetail()
        {
            bool filled=SelectedIndex>=0&&SelectedIndex<Entries.Length;
            emptyLabel.gameObject.SetActive(!filled);identity.gameObject.SetActive(filled);
            if(!filled)return;var item=Entries[SelectedIndex];
            PixelText.Set(itemTitle,item.title);itemTitle.fontSize=32;
            if(itemTitle.GetPreferredValues(itemTitle.text).x>itemTitle.rectTransform.rect.width)itemTitle.fontSize=24;
            PixelText.Set(originLabel,item.origin);PixelText.Set(descriptionLabel,item.description);
            hero.sprite=item.icon;hero.enabled=item.icon;
            if(item.icon)
            {
                var size=item.icon.rect.size;float extent=Mathf.Max(size.x,size.y);float factor=extent<=heroPixels?Mathf.Max(1,Mathf.Floor(heroPixels/extent)):1/Mathf.Ceil(extent/heroPixels);
                hero.rectTransform.sizeDelta=size*factor;
            }
            float height=Mathf.Max(descriptionScroll.viewport.rect.height,descriptionLabel.GetPreferredValues(descriptionLabel.text,416,0).y+12);
            descriptionLabel.rectTransform.sizeDelta=new Vector2(416,height);descriptionScroll.content.sizeDelta=new Vector2(416,height);
            descriptionScroll.StopMovement();descriptionScroll.verticalNormalizedPosition=1;reveal=0;Sample();
        }
        void Update()=>Advance(Time.unscaledDeltaTime);
        public void Advance(float seconds){if(seconds<0||!float.IsFinite(seconds))return;reveal=Mathf.Min(1,reveal+seconds/(Reduced?.1f:.26f));Sample();}
        void Sample()
        {
            if(!identity)return;identity.alpha=Mathf.SmoothStep(0,1,reveal);rule.fillAmount=Reduced?1:reveal;
            heroPivot.anchoredPosition=new Vector2(0,Reduced?0:Mathf.Round(Mathf.Sin(reveal*Mathf.PI)*6));
        }
    }
}
