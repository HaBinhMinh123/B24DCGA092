using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class QuestBoardDisplay : MonoBehaviour
    {
        public enum Status { Available, Accepted, Ready, Completed, Locked }
        [Serializable] public sealed class Objective { public string name;public Sprite icon;public int have,need=1; }
        [Serializable] public sealed class Quest
        {
            public string id,title,giver,description,deliveryHint,reason;
            public int revision,coins,xp;public Status status;public bool canAccept=true;
            public Objective[] objectives=Array.Empty<Objective>();
        }
        public readonly struct Request
        {
            public readonly int token,revision;public readonly string questId;
            public Request(int token,Quest quest){this.token=token;revision=quest.revision;questId=quest.id;}
        }
        [Serializable] public sealed class Notice
        {
            public Button button;public QuestNoticeMotion motion;public TMP_Text title;public string questId;
        }
        [Serializable] public sealed class ObjectiveRow
        {
            public RectTransform root;public TMP_Text name,count;
        }
        public Notice[] notices;
        public Button close,previous,next,detailClose,back,accept,shield;
        public TMP_Text summary,pageText,empty,title,giver,description,deliveryHint,coins,xp,status,acceptLabel;
        public RectTransform descriptionRect,deliveryRect,detailContent,objectives;
        public ScrollRect detailScroll;
        public ObjectiveRow objectiveTemplate;
        public GameObject detailRoot;
        public CanvasGroup boardGroup,stamp;
        public CanvasGroup confirmationGlints;
        public RectTransform[] glints;
        public Image modalShade;
        public WindowMotion boardMotion,detailMotion;
        public ActionPopup feedback;
        public event Action<Request> AcceptRequested;
        public event Action<string> DetailOpened;
        public event Action CloseRequested;
        readonly List<ObjectiveRow> rows=new List<ObjectiveRow>();
        readonly HashSet<string> receipts=new HashSet<string>();
        Quest[] quests=Array.Empty<Quest>();Request pending;string selectedId;int page,active,maximum=3,completed,serial;bool bound,closing;float stampAge=100;
        UnityAction[] picks;
        public bool IsPending { get; private set; }
        public bool IsDetailOpen=>detailRoot&&detailRoot.activeSelf;
        public int Page=>page;
        public int PageCount=>Mathf.Max(1,Mathf.CeilToInt(quests.Length/(float)Mathf.Max(1,notices.Length)));
        public Quest Selected=>Array.Find(quests,q=>q.id==selectedId);
        void OnEnable()=>Bind();
        void OnDisable(){Unbind();ResetView();}
        public void Bind()
        {
            if(bound||notices==null||!close||!accept)return;picks=new UnityAction[notices.Length];
            for(int i=0;i<notices.Length;i++){int slot=i;picks[i]=()=>OpenDetail(notices[slot].questId);notices[i].button.onClick.AddListener(picks[i]);}
            close.onClick.AddListener(CloseBoard);previous.onClick.AddListener(Previous);next.onClick.AddListener(Next);detailClose.onClick.AddListener(Back);back.onClick.AddListener(Back);shield.onClick.AddListener(Back);accept.onClick.AddListener(RequestAccept);bound=true;
        }
        public void Unbind()
        {
            if(!bound)return;for(int i=0;i<notices.Length;i++)notices[i].button.onClick.RemoveListener(picks[i]);
            close.onClick.RemoveListener(CloseBoard);previous.onClick.RemoveListener(Previous);next.onClick.RemoveListener(Next);detailClose.onClick.RemoveListener(Back);back.onClick.RemoveListener(Back);shield.onClick.RemoveListener(Back);accept.onClick.RemoveListener(RequestAccept);bound=false;
        }
        public void Show()
        {
            gameObject.SetActive(true);Bind();ResetView();Refresh();boardMotion.Show();RevealNotices();SelectFirst();
        }
        public void SetSnapshot(Quest[] supplied,int activeCount,int maxActive,int completedCount)
        {
            quests=(supplied??Array.Empty<Quest>()).Where(q=>q!=null&&!string.IsNullOrEmpty(q.id)).GroupBy(q=>q.id).Select(g=>g.First()).ToArray();
            active=Mathf.Max(0,activeCount);maximum=Mathf.Max(0,maxActive);completed=Mathf.Max(0,completedCount);page=Mathf.Clamp(page,0,PageCount-1);
            bool removed=IsDetailOpen&&Selected==null;
            if(removed){IsPending=false;detailRoot.SetActive(false);selectedId=null;boardGroup.interactable=true;feedback.Clear();}
            Refresh();if(removed)SelectFirst();
        }
        Status ViewStatus(Quest quest)=>receipts.Contains(quest.id)&&quest.status==Status.Available?Status.Accepted:quest.status;
        static string StateLabel(Status value)=>value==Status.Accepted?"ĐANG LÀM":value==Status.Ready?"ĐỦ ĐỒ · MANG ĐẾN NGƯỜI NHỜ":value==Status.Completed?"ĐÃ HOÀN THÀNH":value==Status.Locked?"CHƯA MỞ":"CHƯA NHẬN";
        bool CanAccept(Quest q)=>q!=null&&ViewStatus(q)==Status.Available&&q.canAccept&&active<maximum&&!IsPending&&!closing;
        string Reason(Quest q)=>q==null?"Chọn một nhiệm vụ để xem chi tiết.":ViewStatus(q)==Status.Locked&&!string.IsNullOrEmpty(q.reason)?q.reason:ViewStatus(q)!=Status.Available?StateLabel(ViewStatus(q)):active>=maximum?"Đã nhận đủ "+maximum+" việc. Hoàn thành bớt rồi quay lại nhé.":!q.canAccept?(string.IsNullOrEmpty(q.reason)?"Chưa thể nhận nhiệm vụ này.":q.reason):"Nhận việc rồi mang đủ vật phẩm đến người nhờ.";
        public void Refresh()
        {
            if(notices==null||!summary)return;
            summary.text=$"Đang nhận {active} / {maximum} việc   ·   Đã hoàn thành {completed}";pageText.text=$"{page+1} / {PageCount}";
            previous.interactable=page>0&&!IsDetailOpen;next.interactable=page+1<PageCount&&!IsDetailOpen;empty.gameObject.SetActive(quests.Length==0);
            for(int i=0;i<notices.Length;i++)
            {
                int index=page*notices.Length+i;var n=notices[i];bool exists=index<quests.Length;n.button.gameObject.SetActive(exists);if(!exists){n.questId=null;continue;}
                var q=quests[index];n.questId=q.id;n.title.text=PixelText.Normalize(q.title);
            }
            if(IsDetailOpen)RefreshDetail();
        }
        public bool OpenDetail(string id)
        {
            if(IsPending||closing||boardMotion.IsClosing||detailMotion.IsClosing&&detailMotion.IsRunning)return false;
            var q=Array.Find(quests,item=>item.id==id);if(q==null)return false;selectedId=id;feedback.Clear();stampAge=100;detailRoot.SetActive(true);boardGroup.interactable=false;
            RefreshDetail();detailScroll.StopMovement();detailScroll.verticalNormalizedPosition=1;detailMotion.Show();DetailOpened?.Invoke(id);if(EventSystem.current)EventSystem.current.SetSelectedGameObject(back.gameObject);return true;
        }
        static float TextHeight(TMP_Text text,string value,float width)
        {
            text.text=PixelText.Normalize(value);return Mathf.Ceil(text.GetPreferredValues(text.text,width,0).y)+8;
        }
        void RefreshDetail()
        {
            var q=Selected;if(q==null)return;title.text=PixelText.Normalize(q.title);giver.text="Người nhờ: "+PixelText.Normalize(q.giver);
            float y=0;float height=Mathf.Max(48,TextHeight(description,q.description,612));descriptionRect.anchoredPosition=new Vector2(0,-y-height/2);descriptionRect.sizeDelta=new Vector2(612,height);y+=height+12;
            var heading=objectives.parent.Find("Objectives heading") as RectTransform;heading.anchoredPosition=new Vector2(0,-y-12);y+=32;
            var list=(q.objectives??Array.Empty<Objective>()).Where(o=>o!=null).ToArray();objectives.anchoredPosition=new Vector2(0,-y);objectives.sizeDelta=new Vector2(612,list.Length*42);
            while(rows.Count<list.Length)
            {
                var r=Instantiate(objectiveTemplate.root,objectives,false);r.name="Objective "+rows.Count;
                rows.Add(new ObjectiveRow{root=r,name=r.Find("Name").GetComponent<TMP_Text>(),count=r.Find("Count").GetComponent<TMP_Text>()});
            }
            for(int i=0;i<rows.Count;i++)
            {
                var r=rows[i];r.root.gameObject.SetActive(i<list.Length);if(i>=list.Length)continue;var o=list[i];r.root.anchoredPosition=new Vector2(0,-21-i*42);r.name.text=PixelText.Normalize(o.name);
                r.count.text=Mathf.Max(0,o.have)+" / "+Mathf.Max(1,o.need);r.count.color=o.have>=o.need?new Color32(55,100,53,255):new Color32(127,74,46,255);
            }
            y+=list.Length*42+10;height=Mathf.Max(28,TextHeight(deliveryHint,q.deliveryHint,612));deliveryRect.anchoredPosition=new Vector2(0,-y-height/2);deliveryRect.sizeDelta=new Vector2(612,height);y+=height+10;
            coins.text=Mathf.Max(0,q.coins)+" vàng";xp.text=Mathf.Max(0,q.xp)+" XP";detailContent.sizeDelta=new Vector2(detailContent.sizeDelta.x,Mathf.Max(detailScroll.viewport.rect.height,y));
            bool overflow=y>detailScroll.viewport.rect.height+.5f;detailScroll.vertical=overflow;if(detailScroll.verticalScrollbar)detailScroll.verticalScrollbar.gameObject.SetActive(overflow);
            status.text=IsPending?"Đang xác nhận nhận nhiệm vụ…":Reason(q);accept.interactable=CanAccept(q);
            acceptLabel.text=IsPending?"ĐANG NHẬN…":ViewStatus(q)==Status.Available?"NHẬN NHIỆM VỤ":ViewStatus(q)==Status.Completed?"ĐÃ HOÀN THÀNH":"ĐÃ NHẬN";
            stamp.alpha=ViewStatus(q)==Status.Accepted||ViewStatus(q)==Status.Ready?1:0;
        }
        public void RequestAccept()
        {
            var q=Selected;if(IsPending||!IsDetailOpen||closing)return;
            if(!CanAccept(q)||AcceptRequested==null){feedback.Show("CHƯA THỂ NHẬN",AcceptRequested==null&&CanAccept(q)?"Chưa thể nhận nhiệm vụ lúc này.":Reason(q),ActionPopup.Tone.Warning);return;}
            IsPending=true;pending=new Request(++serial,q);RefreshDetail();feedback.Show("ĐANG XÁC NHẬN","Đang gửi lời nhận việc…");AcceptRequested.Invoke(pending);
        }
        public bool Resolve(int token,bool accepted,string message)
        {
            if(!IsPending||pending.token!=token||!IsDetailOpen)return false;IsPending=false;
            if(accepted){receipts.Add(pending.questId);stampAge=0;}Refresh();
            feedback.Show(accepted?"ĐÃ NHẬN NHIỆM VỤ":"CHƯA THỂ NHẬN",message,accepted?ActionPopup.Tone.Success:ActionPopup.Tone.Warning);return true;
        }
        public void Back()
        {
            if(!IsDetailOpen||detailMotion.IsClosing)return;IsPending=false;
            detailMotion.Hide(()=>{detailRoot.SetActive(false);boardGroup.interactable=true;feedback.Clear();Refresh();SelectFirst();});
        }
        public void Close()
        {
            if(closing)return;if(IsDetailOpen){Back();return;}CloseBoard();
        }
        public void CloseBoard()
        {
            if(closing)return;closing=true;IsPending=false;
            if(IsDetailOpen)detailMotion.Hide(()=>detailRoot.SetActive(false));
            boardMotion.Hide(()=>{gameObject.SetActive(false);CloseRequested?.Invoke();});
        }
        void SelectFirst(){if(EventSystem.current){var n=notices.FirstOrDefault(item=>item.button.gameObject.activeSelf&&item.questId==selectedId)??notices.FirstOrDefault(item=>item.button.gameObject.activeSelf);EventSystem.current.SetSelectedGameObject(n!=null?n.button.gameObject:close.gameObject);}}
        void Previous()=>SetPage(page-1);
        void Next()=>SetPage(page+1);
        public void SetPage(int value){if(IsDetailOpen||closing)return;page=Mathf.Clamp(value,0,PageCount-1);Refresh();RevealNotices();SelectFirst();}
        void RevealNotices(){for(int i=0;i<notices.Length;i++)if(notices[i].button.gameObject.activeSelf)notices[i].motion.Reveal(.06f*i);}
        public void Advance(float dt)
        {
            if(dt<0||!float.IsFinite(dt))return;stampAge=Mathf.Min(100,stampAge+dt);
            if(modalShade)modalShade.color=new Color(.035f,.05f,.035f,.58f*detailMotion.group.alpha);
            if(stamp&&stamp.alpha>0){float p=Mathf.Clamp01(stampAge/.28f);stamp.transform.localScale=Vector3.one*(MineDemo.UI.PanelMotion.ReduceMotion?1:1+.2f*Mathf.Sin((1-p)*Mathf.PI));}
            if(confirmationGlints)
            {
                float p=Mathf.Clamp01(stampAge/.55f);confirmationGlints.alpha=IsDetailOpen&&stamp.alpha>0&&!MineDemo.UI.PanelMotion.ReduceMotion?Mathf.Sin(p*Mathf.PI):0;
                for(int i=0;i<glints.Length;i++){float angle=i*Mathf.PI*2/glints.Length;glints[i].anchoredPosition=new Vector2(Mathf.Round(Mathf.Cos(angle)*(88+p*16)),Mathf.Round(Mathf.Sin(angle)*(26+p*12)));}
            }
        }
        void Update(){Advance(Time.unscaledDeltaTime);if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
        public void ResetView()
        {
            IsPending=false;closing=false;selectedId=null;receipts.Clear();stampAge=100;
            if(detailRoot)detailRoot.SetActive(false);if(boardGroup)boardGroup.interactable=true;if(feedback)feedback.Clear();if(stamp)stamp.transform.localScale=Vector3.one;
            if(confirmationGlints)confirmationGlints.alpha=0;
            if(boardMotion)boardMotion.ResetView();if(detailMotion)detailMotion.ResetView();if(notices!=null)foreach(var n in notices)if(n.motion)n.motion.ResetView();
        }
    }
}
