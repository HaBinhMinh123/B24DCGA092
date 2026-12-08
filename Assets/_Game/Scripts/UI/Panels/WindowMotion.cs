using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class WindowMotion : MonoBehaviour
    {
        public enum Style { WindowPop, SlideLeft, SlideRight, BookOpen, TooltipPop, SoftRise, QuickFade }
        public Style style;
        public RectTransform content;
        public CanvasGroup group;
        public bool autoShow=true;
        public float openDuration=.32f,closeDuration=.2f;
        public bool IsRunning{get;private set;}
        public bool IsClosing{get;private set;}
        Vector2 restPosition,fromPosition,toPosition;
        Vector3 restScale,fromScale,toScale;
        Quaternion restRotation,fromRotation,toRotation;
        float elapsed,duration,fromAlpha,toAlpha;
        bool captured,pendingShow,restInteractable,restBlocks;
        Action finished;
        public static void CloseView(GameObject target,Action completed)
        {
            var motion=target?target.GetComponent<WindowMotion>():null;
            if(motion&&target.activeInHierarchy)motion.Hide(completed);else completed?.Invoke();
        }
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        void OnEnable(){if(autoShow)pendingShow=true;}
        void LateUpdate(){if(pendingShow){pendingShow=false;Show();}else if(IsRunning)Advance(Time.unscaledDeltaTime);}
        void OnDisable()=>ResetView();
        public void ResetView()
        {
            pendingShow=false;IsRunning=false;IsClosing=false;finished=null;
            if(captured){RestoreTransform();group.alpha=1;group.interactable=restInteractable;group.blocksRaycasts=restBlocks;}
        }
        void Capture()
        {
            if(!content)content=(RectTransform)transform;
            if(!group){group=GetComponent<CanvasGroup>();if(!group)group=gameObject.AddComponent<CanvasGroup>();}
            if(captured)return;
            restPosition=content.anchoredPosition;restScale=content.localScale;restRotation=content.localRotation;
            restInteractable=group.interactable;restBlocks=group.blocksRaycasts;captured=true;
        }
        void RestoreTransform(){content.anchoredPosition=restPosition;content.localScale=restScale;content.localRotation=restRotation;}
        public void RefreshLayout()
        {
            if(IsRunning){RestoreTransform();IsRunning=false;group.interactable=restInteractable;group.blocksRaycasts=restBlocks;}finished=null;pendingShow=false;captured=false;Capture();group.alpha=1;group.interactable=restInteractable;group.blocksRaycasts=restBlocks;
        }
        Vector2 Offset(bool closing)
        {
            if(Reduced)return Vector2.zero;
            float amount=closing?36:60;
            return style==Style.SlideLeft?Vector2.left*amount:style==Style.SlideRight?Vector2.right*amount:style==Style.SoftRise?Vector2.down*(closing?12:25):style==Style.WindowPop?Vector2.down*12:Vector2.zero;
        }
        Vector3 SmallScale()
        {
            if(Reduced)return restScale;
            float scale=style==Style.TooltipPop?.8f:style==Style.WindowPop?.92f:style==Style.SoftRise?.98f:1;
            return Vector3.Scale(restScale,style==Style.BookOpen?new Vector3(.84f,1,1):Vector3.one*scale);
        }
        Quaternion SmallRotation()=>restRotation*(Reduced?Quaternion.identity:style==Style.BookOpen?Quaternion.Euler(0,-14,0):style==Style.TooltipPop?Quaternion.Euler(0,0,-2):Quaternion.identity);
        public void Show()
        {
            Capture();pendingShow=false;finished=null;
            bool reverse=IsRunning&&IsClosing;IsClosing=false;
            fromPosition=reverse?content.anchoredPosition:restPosition+Offset(false);fromScale=reverse?content.localScale:SmallScale();fromRotation=reverse?content.localRotation:SmallRotation();fromAlpha=reverse?group.alpha:0;
            toPosition=restPosition;toScale=restScale;toRotation=restRotation;toAlpha=1;
            duration=Reduced?.1f:style==Style.QuickFade?.13f:Mathf.Max(.01f,openDuration);elapsed=0;IsRunning=true;group.interactable=false;group.blocksRaycasts=restBlocks;Sample(0);
        }
        public void Hide(Action onHidden=null)
        {
            if(!isActiveAndEnabled){onHidden?.Invoke();return;}
            Capture();pendingShow=false;if(IsRunning&&IsClosing)return;
            finished=onHidden;IsClosing=true;IsRunning=true;elapsed=0;duration=Reduced?.08f:Mathf.Max(.01f,closeDuration);
            fromPosition=content.anchoredPosition;fromScale=content.localScale;fromRotation=content.localRotation;fromAlpha=group.alpha;
            toPosition=restPosition+Offset(true);toScale=SmallScale();toRotation=SmallRotation();toAlpha=0;group.interactable=false;group.blocksRaycasts=restBlocks;Sample(0);
        }
        public void Advance(float delta)
        {
            if(!IsRunning||delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;elapsed=Mathf.Min(duration,elapsed+delta);Sample(elapsed/duration);
            if(elapsed<duration)return;IsRunning=false;group.alpha=toAlpha;
            if(!IsClosing){RestoreTransform();group.interactable=restInteractable;group.blocksRaycasts=restBlocks;}
            else{group.interactable=false;group.blocksRaycasts=false;var callback=finished;finished=null;callback?.Invoke();}
        }
        void Sample(float t)
        {
            float p=1-Mathf.Pow(1-Mathf.Clamp01(t),3);float scaleProgress=p;
            if(!Reduced&&!IsClosing&&(style==Style.WindowPop||style==Style.TooltipPop)){float q=t-1;scaleProgress=1+2.70158f*q*q*q+1.70158f*q*q;}
            content.anchoredPosition=Vector2.LerpUnclamped(fromPosition,toPosition,p);content.localScale=Vector3.LerpUnclamped(fromScale,toScale,scaleProgress);content.localRotation=Quaternion.Slerp(fromRotation,toRotation,p);group.alpha=Mathf.Lerp(fromAlpha,toAlpha,p);
        }
    }
}
