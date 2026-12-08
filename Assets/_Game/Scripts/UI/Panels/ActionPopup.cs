using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ActionPopup : MonoBehaviour
    {
        public enum Tone { Neutral, Success, Warning }
        public CanvasGroup group;
        public CanvasGroup underlay;
        public RectTransform plate;
        public TMP_Text title,detail;
        public Image accent,icon;
        Vector2 home;bool captured;float age=100,duration=2;
        void OnEnable(){Capture();Clear();}
        void OnDisable()=>Clear();
        void Update()=>Advance(Time.unscaledDeltaTime);
        void Capture(){if(!captured&&plate){home=plate.anchoredPosition;captured=true;}}
        public void Show(string heading,string text,Tone tone=Tone.Neutral,Sprite sprite=null)
        {
            Capture();if(!group)return;age=0;title.text=PixelText.Normalize(heading);detail.text=PixelText.Normalize(text);
            var color=tone==Tone.Success?new Color32(200,229,158,255):tone==Tone.Warning?new Color32(231,178,112,255):new Color32(231,214,170,255);
            title.color=color;if(accent)accent.color=color;if(icon){icon.sprite=sprite;icon.enabled=sprite;}
            Advance(0);
        }
        public void Advance(float dt)
        {
            if(dt<0||!float.IsFinite(dt)||!group)return;Capture();age=Mathf.Min(100,age+dt);
            bool reduced=MineDemo.UI.PanelMotion.ReduceMotion;
            float enter=reduced?1:Mathf.Clamp01(age/.14f),exit=1-Mathf.Clamp01((age-duration)/.2f);
            group.alpha=age<duration+.2f?enter*exit:0;
            if(underlay)underlay.alpha=1-group.alpha;
            if(plate)plate.anchoredPosition=home+(reduced?Vector2.zero:new Vector2(0,Mathf.Round(-6*(1-enter)+6*(1-exit))));
        }
        public void Clear(){age=100;if(group)group.alpha=0;if(underlay)underlay.alpha=1;if(captured&&plate)plate.anchoredPosition=home;}
    }
}
