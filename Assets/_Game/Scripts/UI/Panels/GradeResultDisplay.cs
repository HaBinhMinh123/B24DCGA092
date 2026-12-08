using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class GradeResultDisplay : MonoBehaviour
    {
        public enum Grade { Normal, Good, Perfect, Bad }
        public RectTransform composition;
        public CanvasGroup visibility;
        public Text label;
        public ButcherResultLettering lettering;
        public Image[] accents;
        public RectTransform[] rays;
        float elapsed;bool playing,homeSet;Grade grade;Vector2 home;
        public void Play(Grade value)
        {
            if(!homeSet){home=composition.anchoredPosition;homeSet=true;}
            grade=value;playing=true;elapsed=0;label.text=value.ToString().ToUpperInvariant();
            Color color=value==Grade.Perfect?new Color(1,.82f,.3f):value==Grade.Good?new Color(1,.56f,.49f):value==Grade.Bad?new Color(.93f,.26f,.22f):new Color(.9f,.81f,.65f);
            lettering.bottom=color;lettering.top=Color.Lerp(color,Color.white,.78f);foreach(var accent in accents)accent.color=color;Sample(0);
        }
        public void Clear(){playing=false;if(visibility)visibility.alpha=0;}
        void Update(){if(playing){elapsed+=Time.unscaledDeltaTime;Sample(elapsed);if(elapsed>=1.5f)playing=false;}}
        public void Sample(float time)
        {
            float p=Mathf.Clamp01(time/.32f);float peak=grade==Grade.Perfect?1.3f:grade==Grade.Good?1.16f:grade==Grade.Bad?1.2f:1.08f;
            float scale=p<.6f?Mathf.Lerp(.2f,peak,Mathf.SmoothStep(0,1,p/.6f)):Mathf.Lerp(peak,1,Mathf.SmoothStep(0,1,(p-.6f)/.4f));
            visibility.alpha=Mathf.Clamp01(time/.08f)*(1-Mathf.Clamp01((time-1.15f)/.35f));composition.localScale=new Vector3(scale,scale,1);
            composition.anchoredPosition=home+new Vector2(grade==Grade.Bad?Mathf.Sin(time*65)*7*Mathf.Exp(-time*5):0,18*(1-p));
            composition.localRotation=Quaternion.Euler(0,0,grade==Grade.Bad?Mathf.Sin(time*45)*5*Mathf.Exp(-time*5):Mathf.Sin(p*Mathf.PI*2)*(1-p)*5);
            lettering.sweep=Mathf.Lerp(-.25f,1.25f,Mathf.Clamp01((time-.35f)/.65f));lettering.Refresh();
            for(int i=0;i<rays.Length;i++)
            {
                float rp=Mathf.Clamp01((time-.12f)/.65f);bool visible=time>.12f && time<.77f && (grade==Grade.Perfect || grade==Grade.Good && i%2==0 || grade==Grade.Normal && i%4==0 || grade==Grade.Bad && i%3==0);
                var ray=rays[i];ray.gameObject.SetActive(visible);float a=i*Mathf.PI/6;
                ray.anchoredPosition=new Vector2(Mathf.Cos(a)*(95+rp*50),Mathf.Sin(a)*(26+rp*35)-(grade==Grade.Bad?rp*25:0));ray.localRotation=Quaternion.Euler(0,0,i*30-90+(grade==Grade.Bad?rp*70:0));ray.localScale=new Vector3(1,(1-rp)*(grade==Grade.Perfect?1.4f:1),1);var color=lettering.bottom;color.a=1-rp;ray.GetComponent<Image>().color=color;
            }
        }
        void OnDisable()=>Clear();
    }
}
