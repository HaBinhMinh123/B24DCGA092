using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class CharacterUpgradeFeedback : MonoBehaviour
    {
        public enum Kind { Selected, Waiting, Success, Warning, Rejected }
        [Serializable] public sealed class RowFX
        {
            public RectTransform icon;
            public CanvasGroup outline, gain, sparks;
            public TMP_Text amount;
            public Image[] flecks;
            [NonSerialized] public Vector2 iconHome, gainHome;
            [NonSerialized] public float age=100;
            [NonSerialized] public bool success;
        }
        public RowFX[] rows;
        public HunterMenuButtonFocus[] focus;
        public CanvasGroup[] press;
        public CanvasGroup toast, summary, pointSpend;
        public RectTransform toastPlate, pointPlate;
        public TMP_Text title, detail;
        public Image toastIcon, toastSurface, toastAccent;
        public bool compact;
        public Kind LastKind { get; private set; }
        public string LastTitle => title ? title.text : "";
        float[] pressAge;
        float toastAge=100, pointAge=100, hold;
        bool sticky,captured;
        Vector2 toastHome,pointHome;
        float summaryAlpha=1;
        bool Reduced => MineDemo.UI.PanelMotion.ReduceMotion;
        void OnEnable(){Capture();Clear();}
        void OnDisable()=>Clear();
        void Update()=>Advance(Time.unscaledDeltaTime);

        void Capture()
        {
            if(captured||rows==null||rows.Length!=5||!toastPlate||!pointPlate)return;
            foreach(var row in rows){row.iconHome=row.icon.anchoredPosition;row.gainHome=((RectTransform)row.gain.transform).anchoredPosition;row.age=100;}
            toastHome=toastPlate.anchoredPosition;pointHome=pointPlate.anchoredPosition;
            if(summary)summaryAlpha=summary.alpha;
            pressAge=new float[press.Length];for(int i=0;i<pressAge.Length;i++)pressAge[i]=100;
            captured=true;
        }
        public void Selected(int row,string name,int points,bool hasGain)
        {
            StartRow(row,false);Press(row);
            if(!hasGain)Message(Kind.Warning,"ĐÃ ĐẠT GIỚI HẠN",compact?"Chỉ số đã đạt tối đa.":name+" không thể tăng thêm.",row,1.6f);
            else if(points==0)Message(Kind.Warning,"HẾT ĐIỂM CHỈ SỐ","Lên cấp để nâng "+name.ToLowerInvariant()+".",row,1.6f);
            else Message(Kind.Selected,"ĐÃ CHỌN "+name.ToUpperInvariant(),compact?"Xác nhận dùng 1 điểm.":"Dùng 1 điểm để nâng chỉ số này.",row,1.15f);
        }
        public void Waiting(int row)
        {
            Press(5);Message(Kind.Waiting,"ĐANG XÁC NHẬN",compact?"Đang chờ xác nhận.":"Đang chờ kết quả nâng chỉ số…",row,0,true);
        }
        public void Resolved(int row,bool accepted,string name,string amount,string gain,int remaining)
        {
            if(!accepted){Message(Kind.Rejected,"CHƯA THỂ NÂNG",compact?"Chưa dùng điểm. Thử lại.":"Chưa dùng điểm. Vui lòng thử lại.",row,1.8f);return;}
            StartRow(row,true);rows[row].amount.text=PixelText.Normalize(amount);pointAge=0;
            Message(Kind.Success,"ĐÃ NÂNG "+name.ToUpperInvariant(),(compact?amount:gain)+"  ·  Còn "+remaining+" điểm",row,1.8f);
        }
        public void Hint(string heading,string body)
        {
            if(compact&&heading=="ĐANG XÁC NHẬN")body="Vui lòng chờ kết quả.";
            if(compact&&heading=="ĐÃ ĐẠT GIỚI HẠN")body="Chỉ số đã đạt tối đa.";
            Message(Kind.Warning,heading,body,-1,1.6f);
        }
        public void Press(int index)
        {
            Capture();if(pressAge!=null&&index>=0&&index<pressAge.Length)pressAge[index]=0;
        }
        void StartRow(int index,bool success)
        {
            Capture();if(!captured||index<0||index>=rows.Length)return;
            rows[index].age=0;rows[index].success=success;
        }
        void Message(Kind kind,string heading,string body,int row,float seconds,bool waiting=false)
        {
            Capture();if(!captured)return;
            if(kind!=Kind.Success)
            {
                foreach(var previous in rows)if(previous.success)
                {
                    previous.age=100;previous.success=false;previous.gain.alpha=previous.sparks.alpha=previous.outline.alpha=0;
                    previous.icon.anchoredPosition=previous.iconHome;
                }
                pointAge=100;pointSpend.alpha=0;
            }
            LastKind=kind;toastAge=0;hold=seconds;sticky=waiting;
            title.text=PixelText.Normalize(heading);detail.text=PixelText.Normalize(body);
            var tint=kind==Kind.Success?new Color32(205,234,157,255):kind==Kind.Rejected?new Color32(239,159,133,255):kind==Kind.Warning?new Color32(235,194,116,255):new Color32(235,218,177,255);
            title.color=tint;toastAccent.color=tint;
            toastSurface.color=kind==Kind.Rejected?new Color32(57,34,27,255):kind==Kind.Warning?new Color32(55,43,25,255):new Color32(34,46,30,255);
            if(row>=0&&row<rows.Length)toastIcon.sprite=rows[row].icon.GetComponent<Image>().sprite;
            Sample();
        }
        public void Advance(float seconds)
        {
            if(seconds<0||!float.IsFinite(seconds))return;Capture();if(!captured)return;
            toastAge=Mathf.Min(100,toastAge+seconds);pointAge=Mathf.Min(100,pointAge+seconds);
            foreach(var row in rows)row.age=Mathf.Min(100,row.age+seconds);
            for(int i=0;i<pressAge.Length;i++)pressAge[i]=Mathf.Min(100,pressAge[i]+seconds);
            Sample();
        }
        void Sample()
        {
            if(!captured)return;
            bool show=sticky||toastAge<hold+.2f;
            float enter=Reduced?1:Mathf.Clamp01(toastAge/.12f);
            float leave=sticky?1:1-Mathf.Clamp01((toastAge-hold)/.2f);
            toast.alpha=show?enter*leave:0;
            if(summary)summary.alpha=show?0:summaryAlpha;
            toastPlate.anchoredPosition=toastHome+(Reduced?Vector2.zero:new Vector2(0,Mathf.Round(-5*(1-enter)+5*(1-leave))));
            for(int i=0;i<rows.Length;i++)
            {
                var row=rows[i];float p=Mathf.Clamp01(row.age/(row.success?.9f:.55f));
                row.outline.alpha=p<1?(1-p)*(row.success?1:.65f):0;
                float nudge=Reduced?0:Mathf.Round(Mathf.Sin(p*Mathf.PI)*(row.success?3:2));
                row.icon.anchoredPosition=row.iconHome+new Vector2(0,nudge);
                float g=Mathf.Clamp01(row.age/.95f);
                row.gain.alpha=row.success&&g<1?Mathf.Min(1,row.age/.08f)*(1-Mathf.Clamp01((g-.65f)/.35f)):0;
                ((RectTransform)row.gain.transform).anchoredPosition=row.gainHome+(Reduced?Vector2.zero:new Vector2(0,Mathf.Round(g*8)));
                row.sparks.alpha=row.success&&!Reduced&&row.age<.6f?1-row.age/.6f:0;
                if(row.flecks!=null)for(int j=0;j<row.flecks.Length;j++)
                {
                    float angle=j*Mathf.PI*2/row.flecks.Length;
                    float spread=14+Mathf.Min(row.age,.6f)*24;
                    row.flecks[j].rectTransform.anchoredPosition=new Vector2(Mathf.Round(Mathf.Cos(angle)*spread),Mathf.Round(Mathf.Sin(angle)*14+Mathf.Min(row.age,.6f)*5));
                }
            }
            float point=Mathf.Clamp01((pointAge-.12f)/.9f);
            pointSpend.alpha=pointAge>.12f&&point<1?Mathf.Min(1,(pointAge-.12f)/.1f)*(1-Mathf.Clamp01((point-.65f)/.35f)):0;
            pointPlate.anchoredPosition=pointHome+(Reduced?Vector2.zero:new Vector2(0,Mathf.Round(-6*(1-point))));
            for(int i=0;i<press.Length;i++)press[i].alpha=pressAge[i]<.28f?1-pressAge[i]/.28f:0;
        }
        public void Clear()
        {
            sticky=false;toastAge=pointAge=100;
            if(toast)toast.alpha=0;if(pointSpend)pointSpend.alpha=0;if(summary)summary.alpha=summaryAlpha;
            if(!captured)return;
            toastPlate.anchoredPosition=toastHome;pointPlate.anchoredPosition=pointHome;
            foreach(var row in rows){row.age=100;row.success=false;row.outline.alpha=row.gain.alpha=row.sparks.alpha=0;row.icon.anchoredPosition=row.iconHome;((RectTransform)row.gain.transform).anchoredPosition=row.gainHome;}
            for(int i=0;i<press.Length;i++){pressAge[i]=100;press[i].alpha=0;}
        }
    }
}
