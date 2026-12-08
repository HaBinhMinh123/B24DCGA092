using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HunterJournalDisplay : MonoBehaviour
    {
        public enum Page { Backpack, Attributes, StoryItems }
        public InventoryPanelDisplay backpack;
        public CharacterUpgradeDisplay attributes;
        public StoryItemCollectionDisplay story;
        public WindowMotion motion;
        public CanvasGroup group;
        public RectTransform fitRoot;
        public Vector2 referenceSize=new Vector2(664,650);
        public CanvasGroup[] pages,badges;
        public RectTransform[] tabRects;
        public Button[] tabs;
        public Image[] tabFaces,tabSeams;
        public TMP_Text pointsBadge,storyBadge;
        public TMP_Text[] currentStats;
        public Button close;
        public bool autoShow=true;
        public bool IsOpen { get; private set; }
        public bool IsPending { get; private set; }
        public bool IsSwitching { get; private set; }
        public Page CurrentPage { get; private set; }
        public event Action Closed;
        public event Action<Page> PageChanged;
        public event Action<CharacterUpgradeDisplay.Attribute> SpendRequested;
        public event Action<string> StoryViewed;
        readonly Vector2[] tabHome=new Vector2[3];
        readonly float[] tabSelected=new float[3];
        UnityEngine.Events.UnityAction[] tabActions;
        Page target;
        float switchAge,pulseAge=1;
        int unspent,direction=1;
        bool swapped,bound,ready,closed;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        void OnEnable(){Bind();if(autoShow&&Application.isPlaying)Show();}
        void OnDisable()=>Unbind();
        public void Unbind()
        {
            if(bound)
            {
                for(int i=0;i<3;i++)tabs[i].onClick.RemoveListener(tabActions[i]);close.onClick.RemoveListener(RequestClose);
                attributes.SpendRequested-=RequestSpend;backpack.CloseRequested-=RequestClose;attributes.CloseRequested-=RequestClose;story.Viewed-=OnStoryViewed;bound=false;
            }
            IsOpen=IsSwitching=IsPending=false;if(group){group.alpha=0;group.blocksRaycasts=group.interactable=false;}
        }
        public void Bind()
        {
            if(bound||tabs==null||tabs.Length!=3||!attributes)return;
            if(backpack.enabled)backpack.Bind();if(attributes.enabled)attributes.Bind();story.Bind();
            if(!ready){for(int i=0;i<3;i++)tabHome[i]=tabRects[i].anchoredPosition;ready=true;}
            tabActions=new UnityEngine.Events.UnityAction[3];for(int i=0;i<3;i++){int n=i;tabActions[i]=()=>SelectPage((Page)n);tabs[i].onClick.AddListener(tabActions[i]);}
            close.onClick.AddListener(RequestClose);attributes.SpendRequested+=RequestSpend;backpack.CloseRequested+=RequestClose;attributes.CloseRequested+=RequestClose;story.Viewed+=OnStoryViewed;bound=true;
        }
        void OnStoryViewed(string id)=>StoryViewed?.Invoke(id);
        void LateUpdate()=>FitToParent();
        public void FitToParent()
        {
            if(!fitRoot||!(transform.parent is RectTransform area))return;
            float scale=Mathf.Min(1,(area.rect.width-32)/referenceSize.x,(area.rect.height-32)/referenceSize.y);
            if(scale>0)fitRoot.localScale=Vector3.one*scale;
        }
        public void Show(Page page=Page.Backpack)
        {
            if(IsOpen&&IsPending)return;
            Bind();FitToParent();IsOpen=true;closed=false;IsSwitching=false;CurrentPage=target=Valid(page);SetPage();
            group.interactable=group.blocksRaycasts=true;motion.Show();UpdateTabs();
        }
        static Page Valid(Page page)=>(int)page>=0&&(int)page<3?page:Page.Backpack;
        public void SelectPage(Page page)
        {
            if(!IsOpen||IsPending||motion.IsClosing)return;page=Valid(page);
            if(!IsSwitching&&page==CurrentPage)return;
            backpack.HideDescription();backpack.descriptionPanel.GetComponent<ItemDetailMotion>().Advance(1);
            if(page==CurrentPage){target=page;IsSwitching=false;SetPage();UpdateTabs();return;}
            direction=(int)page>(int)CurrentPage?1:-1;target=page;switchAge=0;swapped=false;IsSwitching=true;
            for(int i=0;i<3;i++)pages[i].interactable=pages[i].blocksRaycasts=false;UpdateTabs();
        }
        void SetPage()
        {
            for(int i=0;i<3;i++)
            {
                pages[i].alpha=i==(int)CurrentPage?1:0;pages[i].interactable=pages[i].blocksRaycasts=i==(int)CurrentPage;
                ((RectTransform)pages[i].transform).anchoredPosition=Vector2.zero;
            }
        }
        public void SetCurrentStats(string health,string energy,string attack,string defense,string carry,string weapon)
        {
            string[] values={health,energy,attack,defense,carry,weapon};
            for(int i=0;i<currentStats.Length;i++)
            {
                PixelText.Set(currentStats[i],string.IsNullOrWhiteSpace(values[i])?"—":values[i]);currentStats[i].fontSize=24;
                if(currentStats[i].GetPreferredValues(currentStats[i].text).x>currentStats[i].rectTransform.rect.width)currentStats[i].fontSize=16;
            }
        }
        public void SetProgression(int level,int xp,int next,int points,CharacterUpgradeDisplay.AttributeSnapshot[] values,bool maximum=false)
        {
            if(points>unspent)pulseAge=0;unspent=Mathf.Max(0,points);attributes.SetSnapshot(level,xp,next,unspent,values,maximum);
            pointsBadge.text=unspent.ToString();badges[0].alpha=unspent>0?1:0;
        }
        public void SetStoryItems(StoryItemCollectionDisplay.Entry[] entries)
        {
            story.SetEntries(entries);storyBadge.text=story.NewCount.ToString();badges[1].alpha=story.NewCount>0?1:0;
        }
        void RequestSpend(CharacterUpgradeDisplay.Attribute attribute)
        {
            if(IsPending)return;
            if(SpendRequested==null){attributes.ResolveSpend(false);return;}
            IsPending=true;UpdateTabs();SpendRequested.Invoke(attribute);
        }
        public void ResolveSpend(bool accepted)
        {
            if(!IsPending)return;attributes.ResolveSpend(accepted);IsPending=false;UpdateTabs();
        }
        void UpdateTabs()
        {
            for(int i=0;i<3;i++)
            {
                bool selected=i==(int)(IsSwitching?target:CurrentPage);tabFaces[i].color=selected?new Color32(57,72,46,255):new Color32(81,56,35,255);tabSeams[i].enabled=selected;tabs[i].interactable=!IsPending;
            }
            close.interactable=!IsPending;
            backpack.close.interactable=attributes.close.interactable=!IsPending;
        }
        public void RequestClose()
        {
            if(!IsOpen||motion.IsClosing)return;
            if(IsPending){attributes.NotifyUnavailable();return;}
            IsSwitching=false;motion.Hide(()=>{IsOpen=false;if(!closed){closed=true;Closed?.Invoke();}});
        }
        void Update()
        {
            Advance(Time.unscaledDeltaTime);if(!IsOpen||motion.IsRunning)return;var k=Keyboard.current;if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame)
            {
                if(CurrentPage==Page.Backpack&&backpack.descriptionPanel.gameObject.activeSelf)backpack.HideDescription();else RequestClose();
            }
            else if(k.tabKey.wasPressedThisFrame)SelectPage((Page)(((int)(IsSwitching?target:CurrentPage)+(k.shiftKey.isPressed?2:1))%3));
        }
        public void Advance(float seconds)
        {
            if(seconds<0||!float.IsFinite(seconds)||!ready)return;pulseAge=Mathf.Min(1,pulseAge+seconds/.5f);
            ((RectTransform)badges[0].transform).localScale=Vector3.one*(1+(Reduced?0:Mathf.Sin(pulseAge*Mathf.PI)*.12f));
            for(int i=0;i<3;i++)
            {
                bool selected=i==(int)(IsSwitching?target:CurrentPage);tabSelected[i]=Reduced?(selected?1:0):Mathf.MoveTowards(tabSelected[i],selected?1:0,seconds*8);
                tabRects[i].anchoredPosition=tabHome[i]+new Vector2(Mathf.Round(-6*tabSelected[i]),0);
            }
            if(!IsSwitching)return;switchAge+=seconds;float outTime=Reduced?.05f:.09f,inTime=Reduced?.07f:.18f;
            if(switchAge<outTime){pages[(int)CurrentPage].alpha=1-Mathf.SmoothStep(0,1,switchAge/outTime);return;}
            if(!swapped){CurrentPage=target;SetPage();swapped=true;PageChanged?.Invoke(CurrentPage);}
            float t=Mathf.Clamp01((switchAge-outTime)/inTime);pages[(int)CurrentPage].alpha=Mathf.SmoothStep(0,1,t);
            ((RectTransform)pages[(int)CurrentPage].transform).anchoredPosition=new Vector2(Reduced?0:Mathf.Round((1-t)*12*direction),0);
            pages[(int)CurrentPage].interactable=pages[(int)CurrentPage].blocksRaycasts=t>=1;
            if(t>=1){IsSwitching=false;SetPage();}
        }
    }
}
