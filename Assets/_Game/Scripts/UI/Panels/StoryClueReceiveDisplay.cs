using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class StoryClueReceiveDisplay : MonoBehaviour
    {
        public const float ReadyAt=1.2f,CloseSeconds=.28f;
        public string storyId;
        public CanvasGroup group,paperGroup,textGroup,buttonsGroup,sparkGroup;
        public RectTransform fitRoot,paperRoot,sweep;
        public Image paper;
        public TMP_Text title,description,origin;
        public Button continueButton,notebookButton;
        public RectTransform[] sparks;
        public bool IsPlaying {get;private set;}
        public bool IsClosing {get;private set;}
        public bool CanAcknowledge {get;private set;}
        public event Action<string> Revealed;
        public event Action<string,bool> Closed;
        float age,closingAge;
        bool bound,revealed,closed,openNotebook;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        void OnEnable(){Bind();Clear();}
        void OnDisable(){Unbind();Clear();}
        void Update()
        {
            Fit();if(!IsPlaying)return;Advance(Time.unscaledDeltaTime);
            var keyboard=Keyboard.current;
            if(CanAcknowledge&&keyboard!=null&&(keyboard.enterKey.wasPressedThisFrame||keyboard.spaceKey.wasPressedThisFrame))Continue();
        }
        public void Bind()
        {
            if(bound)return;bound=true;if(continueButton)continueButton.onClick.AddListener(Continue);if(notebookButton)notebookButton.onClick.AddListener(OpenNotebook);
        }
        public void Unbind()
        {
            if(!bound)return;bound=false;if(continueButton)continueButton.onClick.RemoveListener(Continue);if(notebookButton)notebookButton.onClick.RemoveListener(OpenNotebook);
        }
        public void Fit()
        {
            if(!fitRoot||!(transform is RectTransform rt))return;var size=rt.rect.size;
            if(size.x>0&&size.y>0)fitRoot.localScale=Vector3.one*Mathf.Min(1,Mathf.Min(size.x/960f,size.y/540f));
        }
        public void Play(){Bind();age=closingAge=0;revealed=closed=openNotebook=false;IsPlaying=true;IsClosing=CanAcknowledge=false;if(group){group.blocksRaycasts=true;group.interactable=false;}Sample();Fit();}
        public void Play(string id,string name,string text,string source,Sprite artwork)
        {
            storyId=id;PixelText.Set(title,name);PixelText.Set(description,text);PixelText.Set(origin,source);if(paper){paper.sprite=artwork;paper.enabled=artwork;}Play();
        }
        public void Advance(float dt)
        {
            if(!IsPlaying||!float.IsFinite(dt)||dt<0)return;
            if(IsClosing)
            {
                closingAge=Mathf.Min(CloseSeconds,closingAge+dt);Sample();
                if(closingAge>=CloseSeconds){IsPlaying=false;IsClosing=CanAcknowledge=false;if(group){group.alpha=0;group.blocksRaycasts=group.interactable=false;}if(!closed){closed=true;Closed?.Invoke(storyId,openNotebook);}}return;
            }
            age+=dt;CanAcknowledge=age>=ReadyAt;if(group)group.interactable=CanAcknowledge;
            if(continueButton)continueButton.interactable=CanAcknowledge;if(notebookButton)notebookButton.interactable=CanAcknowledge;Sample();
            if(!revealed&&age>=.8f){revealed=true;Revealed?.Invoke(storyId);}
        }
        static float Fade(float time,float start,float duration)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((time-start)/duration));
        void Sample()
        {
            float close=IsClosing?closingAge/CloseSeconds:0,enter=Fade(age,0,.25f);
            if(group)group.alpha=enter*(1-Mathf.SmoothStep(0,1,close));
            float reveal=Fade(age,.12f,.6f),bounce=1+2.70158f*Mathf.Pow(reveal-1,3)+1.70158f*Mathf.Pow(reveal-1,2);
            if(paperRoot){paperRoot.localScale=Vector3.one*(Reduced?1:Mathf.LerpUnclamped(.78f,1,bounce));paperRoot.anchoredPosition=new Vector2(-290,Reduced?24:24+Mathf.Round((1-reveal)*-24+close*24));}
            if(paperGroup)paperGroup.alpha=Fade(age,.12f,.25f);
            if(textGroup)textGroup.alpha=Fade(age,.38f,.3f);
            if(buttonsGroup)buttonsGroup.alpha=Fade(age,ReadyAt,.18f);
            if(sweep){sweep.gameObject.SetActive(!Reduced&&age>.35f&&age<1.1f);sweep.anchoredPosition=new Vector2(Mathf.Round(Mathf.Lerp(-410,410,Mathf.Clamp01((age-.35f)/.75f))),-131);}
            float burst=Mathf.Clamp01((age-.18f)/.9f);if(sparkGroup)sparkGroup.alpha=Reduced||age<.18f?0:1-burst;
            if(sparks!=null)for(int i=0;i<sparks.Length;i++)
            {
                float angle=(i+.2f)*Mathf.PI*2/Mathf.Max(1,sparks.Length);sparks[i].anchoredPosition=new Vector2(Mathf.Round(Mathf.Cos(angle)*(88+burst*52)),Mathf.Round(Mathf.Sin(angle)*(88+burst*52)));
            }
        }
        public void Continue()=>Acknowledge(false);
        public void OpenNotebook()=>Acknowledge(true);
        void Acknowledge(bool notebook)
        {
            if(!IsPlaying||!CanAcknowledge||IsClosing)return;openNotebook=notebook;IsClosing=true;CanAcknowledge=false;closingAge=0;
            if(group)group.interactable=false;if(continueButton)continueButton.interactable=false;if(notebookButton)notebookButton.interactable=false;
        }
        public void Clear()
        {
            IsPlaying=IsClosing=CanAcknowledge=false;age=closingAge=0;
            if(group){group.alpha=0;group.blocksRaycasts=group.interactable=false;}
            if(continueButton)continueButton.interactable=false;if(notebookButton)notebookButton.interactable=false;
            if(sparkGroup)sparkGroup.alpha=0;
        }
    }
}
