using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class NewDayTransition : MonoBehaviour
    {
        public const float Duration=3.4f;
        public CanvasGroup overlay, card;
        public Image blackout, moon, sun;
        public Text oldWeekday,newWeekday,oldDate,newDate,month;
        public Text oldMonth,statusLabel;
        public bool playDemoOnEnable;
        public event Action Covered, Completed;
        public bool IsPlaying { get; private set; }
        public bool IsWaitingForReveal => IsPlaying && waitForReveal && elapsed>=2.4f;
        float elapsed;
        bool waitForReveal,coveredSent;

        void OnEnable(){if(playDemoOnEnable)PlayDemo();else if(overlay){overlay.alpha=0;overlay.blocksRaycasts=false;}}
        void OnDisable(){IsPlaying=false;waitForReveal=false;if(overlay){overlay.alpha=0;overlay.blocksRaycasts=false;}}
        public void PlayDemo()=>Play("Thứ Hai",1,"Thứ Ba",2,1);
        public void Play(string fromWeekday,int fromDate,string toWeekday,int toDate,int targetMonth,bool holdForLoading=false)
            => PlayCalendar(fromWeekday,fromDate,targetMonth,toWeekday,toDate,targetMonth,holdForLoading);
        public void PlayCalendar(string fromWeekday,int fromDate,int fromMonth,string toWeekday,int toDate,int targetMonth,bool holdForLoading=false)
        {
            oldWeekday.text=fromWeekday;newWeekday.text=toWeekday;
            oldDate.text=fromDate.ToString("00");newDate.text=toDate.ToString("00");month.text=targetMonth.ToString("00");
            if(oldMonth)oldMonth.text=fromMonth.ToString("00");
            elapsed=0;coveredSent=false;waitForReveal=holdForLoading;IsPlaying=true;
            overlay.blocksRaycasts=true;Sample(0);
        }
        public void ReleaseReveal(){waitForReveal=false;if(IsPlaying)Sample(elapsed);}
        public void Cancel(){IsPlaying=false;waitForReveal=false;overlay.alpha=0;overlay.blocksRaycasts=false;}
        void Update(){if(IsPlaying)Advance(Time.unscaledDeltaTime);}
        public void Advance(float seconds)
        {
            if(!IsPlaying || seconds<0 || float.IsNaN(seconds) || float.IsInfinity(seconds))return;
            elapsed=Mathf.Min(Duration,elapsed+seconds);
            if(waitForReveal)elapsed=Mathf.Min(elapsed,2.4f);
            Sample(elapsed);
            if(!coveredSent && elapsed>=.4f){coveredSent=true;Covered?.Invoke();}
            if(!IsPlaying)return;
            if(elapsed>=Duration){IsPlaying=false;overlay.blocksRaycasts=false;Completed?.Invoke();}
        }
        static float Ease(float value)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(value));
        static void Roll(Text before,Text after,float progress)
        {
            float p=Ease(progress);
            before.rectTransform.anchoredPosition=new Vector2(0,p*78);
            after.rectTransform.anchoredPosition=new Vector2(0,(p-1)*78);
        }
        public void Sample(float seconds)
        {
            float t=Mathf.Clamp(seconds,0,Duration);
            overlay.alpha=1;
            blackout.color=new Color(0,0,0,Ease(t/.4f)*(1-Ease((t-2.8f)/.6f)));
            card.alpha=Ease((t-.4f)/.3f)*(1-Ease((t-2.6f)/.4f));
            Roll(oldWeekday,newWeekday,(t-.95f)/.65f);
            Roll(oldDate,newDate,(t-1.05f)/.65f);
            if(oldMonth)
            {
                if(oldMonth.text==month.text){oldMonth.gameObject.SetActive(false);month.rectTransform.anchoredPosition=Vector2.zero;}
                else{oldMonth.gameObject.SetActive(true);Roll(oldMonth,month,(t-1.15f)/.55f);}
            }
            if(statusLabel)statusLabel.text=IsWaitingForReveal?"Đang chuẩn bị ngày mới…":t<1.7f?"Một đêm nghỉ ngơi":"Một ngày mới bắt đầu";
            float p=Ease((t-1.1f)/.6f);
            moon.color=new Color(1,1,1,Mathf.Clamp01(1-p*2));sun.color=new Color(1,1,1,Mathf.Clamp01(p*2-1));
        }
    }
}
