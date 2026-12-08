using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class ItemDetailMotion : MonoBehaviour
    {
        public RectTransform card, icon;
        public CanvasGroup group;
        public CanvasGroup[] sections;
        public Image revealRule;
        public bool autoShow=true;
        public bool IsRunning { get; private set; }
        public bool IsClosing { get; private set; }
        public float OpenDuration=>Reduced?.09f:.28f;
        public float CloseDuration=>Reduced?.07f:.16f;
        bool captured;
        Vector2 home,iconHome;
        float elapsed,fromAlpha=1,changeTime=1;
        Vector2 fromPosition;
        Action hidden;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;

        void OnEnable(){if(autoShow&&card&&group)Show();}
        void LateUpdate()=>Advance(Time.unscaledDeltaTime);
        void Capture()
        {
            if(captured)return;
            home=card.anchoredPosition;if(icon)iconHome=icon.anchoredPosition;captured=true;
        }
        public void Show()
        {
            if(!card||!group)return;Capture();hidden=null;
            bool reverse=IsRunning&&IsClosing;
            fromAlpha=reverse?group.alpha:0;
            fromPosition=reverse?card.anchoredPosition:home+(Reduced?Vector2.zero:Vector2.down*12);
            elapsed=0;changeTime=0;IsClosing=false;IsRunning=true;
            group.interactable=false;group.blocksRaycasts=true;Sample();
        }
        public void ContentChanged()
        {
            if(!card||!group||!gameObject.activeInHierarchy)return;
            Capture();changeTime=0;
            if(IsClosing)Show();else if(!IsRunning)SampleChange();
        }
        public void Hide(Action completed)
        {
            if(!card||!group||!isActiveAndEnabled){completed?.Invoke();return;}
            Capture();if(IsRunning&&IsClosing)return;
            hidden=completed;fromAlpha=group.alpha;fromPosition=card.anchoredPosition;
            elapsed=0;IsClosing=true;IsRunning=true;group.interactable=false;group.blocksRaycasts=true;
        }
        public static void CloseView(GameObject target,Action completed)
        {
            var view=target?target.GetComponent<ItemDetailMotion>():null;
            if(view&&target.activeInHierarchy)view.Hide(completed);
            else WindowMotion.CloseView(target,completed);
        }
        public void Advance(float delta)
        {
            if(!card||!group||delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            Capture();changeTime=Mathf.Min(1,changeTime+delta);
            if(IsRunning)
            {
                float duration=IsClosing?CloseDuration:OpenDuration;elapsed=Mathf.Min(duration,elapsed+delta);Sample();
                if(elapsed>=duration)
                {
                    IsRunning=false;
                    if(IsClosing){group.blocksRaycasts=false;var done=hidden;hidden=null;done?.Invoke();}
                    else{card.anchoredPosition=home;group.alpha=1;group.interactable=true;foreach(var s in sections)if(s)s.alpha=1;}
                }
            }
            if(!IsClosing)SampleChange();
        }
        void Sample()
        {
            float t=Mathf.Clamp01(elapsed/(IsClosing?CloseDuration:OpenDuration));
            float ease=1-Mathf.Pow(1-t,3);
            group.alpha=Mathf.Lerp(fromAlpha,IsClosing?0:1,ease);
            Vector2 to=IsClosing?home+(Reduced?Vector2.zero:Vector2.down*7):home;
            var p=Vector2.Lerp(fromPosition,to,ease);card.anchoredPosition=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
            if(!IsClosing)for(int i=0;i<sections.Length;i++)if(sections[i])sections[i].alpha=Reduced?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-i*.035f)/.14f));
        }
        void SampleChange()
        {
            float t=Mathf.Clamp01(changeTime/.22f);
            if(icon)icon.anchoredPosition=iconHome+(Reduced?Vector2.zero:Vector2.up*Mathf.Round(Mathf.Sin(t*Mathf.PI)*4));
            if(revealRule)revealRule.fillAmount=Reduced?1:Mathf.SmoothStep(0,1,t);
        }
        public void ResetView()
        {
            hidden=null;IsRunning=IsClosing=false;elapsed=0;changeTime=1;
            if(captured){card.anchoredPosition=home;if(icon)icon.anchoredPosition=iconHome;}
            if(group){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}
            if(sections!=null)foreach(var s in sections)if(s)s.alpha=1;
            if(revealRule)revealRule.fillAmount=1;
        }
        void OnDisable()=>ResetView();
    }
}
