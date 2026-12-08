using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class RestaurantOpeningDisplay : MonoBehaviour
    {
        public const float Duration=3.2f;
        public CanvasGroup overlay,sign;
        public RectTransform board,halo;
        public Image dimmer;
        public Text title,subtitle;
        public RectTransform[] sparks;
        public bool IsPlaying {get;private set;}
        public event Action Completed;
        float elapsed;
        void OnEnable()=>Cancel();
        void OnDisable()=>Cancel();
        public void Play(string heading="MỞ CỬA",string message="Bếp đã ấm • Mời khách vào quán")
        {
            title.text=heading;subtitle.text=message;elapsed=0;IsPlaying=true;Sample(0);
        }
        public void Cancel(){IsPlaying=false;if(overlay){overlay.alpha=0;overlay.blocksRaycasts=false;overlay.interactable=false;}}
        void Update(){if(IsPlaying)Advance(Time.unscaledDeltaTime);}
        public void Advance(float delta)
        {
            if(!IsPlaying || delta<0 || float.IsNaN(delta) || float.IsInfinity(delta))return;
            elapsed=Mathf.Min(Duration,elapsed+delta);Sample(elapsed);
            if(elapsed>=Duration){Cancel();Completed?.Invoke();}
        }
        static float Smooth(float p)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(p));
        public void Sample(float time)
        {
            float t=Mathf.Clamp(time,0,Duration),enter=Smooth(t/.32f),leave=Smooth((t-2.55f)/.65f);
            overlay.alpha=1-leave;overlay.blocksRaycasts=false;overlay.interactable=false;
            sign.alpha=enter;
            float p=Mathf.Clamp01(t/.65f)-1;
            float pop=1+2.70158f*p*p*p+1.70158f*p*p;
            board.localScale=Vector3.one*Mathf.Lerp(.78f,1,pop);
            board.anchoredPosition=new Vector2(0,(1-Smooth(t/.65f))*48+leave*24);
            board.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*9)*4*Mathf.Exp(-t*3));
            dimmer.color=new Color(.04f,.025f,.01f,.36f*enter);
            halo.localRotation=Quaternion.Euler(0,0,t*5);
            halo.localScale=Vector3.one*(.92f+.08f*Mathf.Sin(t*2));
            for(int i=0;i<sparks.Length;i++)
            {
                float phase=(t*.65f+i*.137f)%1;
                float a=i*2.39996f;
                sparks[i].anchoredPosition=new Vector2(Mathf.Cos(a)*(290+phase*90),Mathf.Sin(a)*(90+phase*100));
                sparks[i].localScale=Vector3.one*(Mathf.Sin(phase*Mathf.PI)*enter);
                sparks[i].localRotation=Quaternion.Euler(0,0,45+t*12);
            }
        }
    }
}
