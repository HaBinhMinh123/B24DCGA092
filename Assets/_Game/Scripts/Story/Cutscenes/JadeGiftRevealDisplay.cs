using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class JadeGiftRevealDisplay : MonoBehaviour
    {
        public const float ReadyAt=1.8f,CloseSeconds=.36f;
        public CanvasGroup group,jewelGroup,headingGroup,descriptionGroup,continueGroup;
        public Image jewel,halo,glint;
        public RectTransform[] sparks;
        public CanvasGroup[] sparkAlpha;
        public TMP_Text itemName,description;
        public Button continueButton;
        public Material haloTemplate;
        public bool playOnEnable=true;
        public bool IsPlaying { get; private set; }
        public bool CanAcknowledge { get; private set; }
        public bool IsClosing { get; private set; }
        public event Action Revealed;
        public event Action Dismissed;
        Material live,previous;
        float age,closingAge;
        bool bound,notified,dismissed;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        public void Bind()
        {
            if(bound||!continueButton)return;continueButton.onClick.AddListener(Acknowledge);bound=true;
        }
        void OnEnable(){Bind();if(playOnEnable&&Application.isPlaying)Play();else Clear();}
        void Update()
        {
            if(!IsPlaying)return;Advance(Time.unscaledDeltaTime);
            var keys=Keyboard.current;
            if(CanAcknowledge&&keys!=null&&(keys.enterKey.wasPressedThisFrame||keys.spaceKey.wasPressedThisFrame))Acknowledge();
        }
        void EnsureMaterial()
        {
            if(live||!halo||!haloTemplate)return;
            previous=halo.material;live=new Material(haloTemplate){name="Jade gift halo (instance)",hideFlags=HideFlags.HideAndDontSave};halo.material=live;
        }
        public void Play(string name="NGỌC LỤC CỦA ÔNG",string text="Một viên ngọc xanh khắc hoa văn sừng hươu và lá rừng.")
        {
            Bind();EnsureMaterial();PixelText.Set(itemName,name);PixelText.Set(description,text);
            age=closingAge=0;notified=dismissed=false;IsPlaying=true;IsClosing=false;CanAcknowledge=false;
            group.blocksRaycasts=true;group.interactable=false;continueButton.interactable=false;Sample();
        }
        public void Advance(float seconds)
        {
            if(!IsPlaying||seconds<0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            if(IsClosing)
            {
                closingAge=Mathf.Min(CloseSeconds,closingAge+seconds);Sample();
                if(closingAge>=CloseSeconds)
                {
                    IsPlaying=false;CanAcknowledge=false;group.alpha=0;group.blocksRaycasts=group.interactable=false;
                    if(!dismissed){dismissed=true;Dismissed?.Invoke();}
                }
                return;
            }
            age+=seconds;CanAcknowledge=age>=ReadyAt;group.interactable=CanAcknowledge;continueButton.interactable=CanAcknowledge;Sample();
            if(!notified&&age>=1.2f){notified=true;Revealed?.Invoke();}
        }
        static float Fade(float time,float start,float duration)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((time-start)/duration));
        void Sample()
        {
            bool reduced=Reduced;float close=IsClosing?Mathf.Clamp01(closingAge/CloseSeconds):0;
            group.alpha=Fade(age,0,reduced?.18f:.35f)*(1-Mathf.SmoothStep(0,1,close));
            float enter=Fade(age,.2f,.65f);float back=1+2.70158f*Mathf.Pow(enter-1,3)+1.70158f*Mathf.Pow(enter-1,2);
            float scale=reduced?2:Mathf.LerpUnclamped(1.4f,2,back);scale=Mathf.Lerp(scale,.9f,close);
            var rect=jewel.rectTransform;rect.sizeDelta=Vector2.one*Mathf.Round(128*scale);
            float hover=reduced?0:Mathf.Round(Mathf.Sin(Mathf.Max(0,age-1.2f)*1.5f)*2);
            rect.anchoredPosition=new Vector2(0,Mathf.Round(Mathf.Lerp(reduced?75:25,75,enter)+hover+close*42));
            jewelGroup.alpha=Fade(age,.18f,.25f);headingGroup.alpha=Fade(age,.6f,.35f);descriptionGroup.alpha=Fade(age,.95f,.4f);continueGroup.alpha=Fade(age,ReadyAt,.22f);
            if(live){live.SetFloat("_Age",age);live.SetFloat("_Reduced",reduced?1:0);}
            if(glint)
            {
                float t=Mathf.Clamp01((age-.72f)/.55f);glint.color=new Color(.85f,1,.72f,reduced?0:Mathf.Sin(t*Mathf.PI)*.9f);
                glint.rectTransform.sizeDelta=Vector2.one*Mathf.Round(14+Mathf.Sin(t*Mathf.PI)*16);
            }
            for(int i=0;i<sparks.Length;i++)
            {
                float delay=i*.025f,t=Mathf.Clamp01((age-.32f-delay)/1.4f);bool visible=!reduced&&age>=.32f+delay&&t<1;
                sparkAlpha[i].alpha=visible?Mathf.Sin(t*Mathf.PI)*(1-t*.4f):0;
                float angle=i*2.39996f;float radius=Mathf.Lerp(34,180+17*(i%3),1-Mathf.Pow(1-t,2));
                sparks[i].anchoredPosition=new Vector2(Mathf.Round(Mathf.Cos(angle)*radius),Mathf.Round(-6+Mathf.Sin(angle)*radius*.72f+t*40));
                sparks[i].sizeDelta=Vector2.one*(i%3==0?18:9);
            }
        }
        public void Acknowledge()
        {
            if(!IsPlaying||!CanAcknowledge||IsClosing)return;
            IsClosing=true;CanAcknowledge=false;closingAge=0;group.interactable=false;continueButton.interactable=false;
        }
        public void Clear()
        {
            IsPlaying=IsClosing=CanAcknowledge=false;age=closingAge=0;
            if(group){group.alpha=0;group.blocksRaycasts=group.interactable=false;}
            if(continueButton)continueButton.interactable=false;
        }
        public void Release()
        {
            Clear();if(!live)return;if(halo&&halo.material==live)halo.material=previous;
            if(Application.isPlaying)Destroy(live);else DestroyImmediate(live);live=null;
        }
        void OnDisable()
        {
            if(bound){continueButton.onClick.RemoveListener(Acknowledge);bound=false;}Release();
        }
    }
}
