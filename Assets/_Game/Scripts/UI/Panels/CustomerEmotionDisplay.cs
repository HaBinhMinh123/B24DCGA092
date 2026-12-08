using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class CustomerEmotionDisplay : MonoBehaviour
    {
        public enum Emotion { Happy, Delighted, Hungry, Waiting, Impatient, Angry, Disappointed, Surprised }
        public Sprite[] icons;
        public SpriteRenderer bubble;
        public Vector3 headOffset=new Vector3(0,.12f,0);
        public float size=.75f;
        public bool IsPlaying{get;private set;}
        public Emotion Current{get;private set;}
        Transform target;
        float age,lifetime;
        Vector3 origin;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        public void Show(Emotion emotion,Transform head,float seconds=2)
        {
            ShowAt(emotion,head?head.position:transform.position-headOffset,seconds);target=head;
        }
        public void ShowAt(Emotion emotion,Vector3 position,float seconds=2)
        {
            if(icons==null||(int)emotion<0||(int)emotion>=icons.Length||!icons[(int)emotion]||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            gameObject.SetActive(true);target=null;origin=position;Current=emotion;age=0;lifetime=Mathf.Max(.55f,seconds);IsPlaying=true;bubble.sprite=icons[(int)emotion];bubble.enabled=true;Sample();
        }
        public void SetSorting(int layerID,int order){bubble.sortingLayerID=layerID;bubble.sortingOrder=order;}
        public void Hide(){if(IsPlaying)age=Mathf.Max(age,lifetime-.22f);}
        void LateUpdate()=>Advance(Time.unscaledDeltaTime);
        void OnDisable()=>Clear();
        public void Clear(){IsPlaying=false;target=null;if(bubble){bubble.enabled=false;bubble.transform.localScale=Vector3.one*size;bubble.transform.localRotation=Quaternion.identity;}}
        public void Advance(float delta)
        {
            if(!IsPlaying||delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            age+=delta;if(age>=lifetime){Clear();return;}Sample();
        }
        void Sample()
        {
            if(target)origin=target.position;var p=origin+headOffset;
            float enter=Mathf.Clamp01(age/.18f),exit=1-Mathf.Clamp01((age-lifetime+.22f)/.22f);
            float wobble=0,bob=0;
            if(!Reduced)
            {
                if(Current==Emotion.Angry||Current==Emotion.Impatient)wobble=Mathf.Sin(age*24)*Mathf.Exp(-age*2)/32;
                if(Current==Emotion.Happy||Current==Emotion.Delighted||Current==Emotion.Surprised)bob=Mathf.Sin(Mathf.Min(1,age/.45f)*Mathf.PI)/32;
                p+=new Vector3(wobble,bob+(1-enter)*.12f,0);
            }
            p.x=Mathf.Round(p.x*32)/32;p.y=Mathf.Round(p.y*32)/32;transform.position=p;
            float q=enter-1,pop=1+2.70158f*q*q*q+1.70158f*q*q;
            bubble.transform.localScale=Vector3.one*(size*(Reduced?1:Mathf.LerpUnclamped(.7f,1,pop)*Mathf.Lerp(.9f,1,exit)));
            bubble.color=new Color(1,1,1,enter*exit);
        }
    }
}
