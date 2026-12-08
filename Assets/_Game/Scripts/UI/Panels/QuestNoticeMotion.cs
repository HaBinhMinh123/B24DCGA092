using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class QuestNoticeMotion : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler,IPointerDownHandler,IPointerUpHandler,ISubmitHandler
    {
        public RectTransform content;public CanvasGroup group,highlight;public Button button;
        Vector2 home;bool captured,hovered,selected,pressed;float age=100,submit;
        void Capture(){if(!captured&&content){home=content.anchoredPosition;captured=true;}}
        public void Reveal(float delay){Capture();age=-Mathf.Max(0,delay);hovered=selected=pressed=false;submit=0;Advance(0);}
        public void Advance(float dt)
        {
            if(!float.IsFinite(dt)||dt<0||!content||!group)return;Capture();age=Mathf.Min(100,age+dt);submit=Mathf.Max(0,submit-dt);
            bool reduced=MineDemo.UI.PanelMotion.ReduceMotion,focus=button&&button.interactable&&(hovered||selected);
            float p=reduced?1:Mathf.Clamp01(age/.22f),ease=1-Mathf.Pow(1-p,3);
            group.alpha=ease;group.interactable=group.blocksRaycasts=p>=1;
            if(highlight)highlight.alpha=reduced?(focus?1:0):Mathf.MoveTowards(highlight.alpha,focus?1:0,dt*10);
            float lift=focus?4:0;if(pressed||submit>0)lift=-1;
            content.anchoredPosition=home+(reduced?Vector2.zero:new Vector2(0,Mathf.Round(-10*(1-ease)+lift)));
        }
        void Update()=>Advance(Time.unscaledDeltaTime);
        public void ResetView(){Capture();age=100;submit=0;hovered=selected=pressed=false;if(content)content.anchoredPosition=home;if(group){group.alpha=1;group.interactable=group.blocksRaycasts=true;}if(highlight)highlight.alpha=0;}
        void OnDisable()=>ResetView();
        public void OnPointerEnter(PointerEventData e)=>hovered=true;
        public void OnPointerExit(PointerEventData e){hovered=false;pressed=false;}
        public void OnSelect(BaseEventData e)=>selected=true;
        public void OnDeselect(BaseEventData e)=>selected=false;
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&button&&button.IsInteractable())pressed=true;}
        public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)pressed=false;}
        public void OnSubmit(BaseEventData e){if(button&&button.IsInteractable())submit=.12f;}
    }
}
