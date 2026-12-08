using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class RecipeUnlockDisplay : MonoBehaviour
    {
        public RectTransform content, iconRoot, sweep;
        public CanvasGroup group, sparkleGroup;
        public Image icon, accent;
        public TMP_Text heading, recipeName, detail, counter;
        public RectTransform[] sparks;
        public bool compact;
        public float holdSeconds=3;
        public string CurrentId { get; private set; }
        public int PendingCount => queue.Count;
        public bool IsShowing => CurrentId!=null;
        public event Action<string> Presented;
        public event Action<string> PresentationEnded;
        sealed class Notice {public string id,name,source;public Sprite icon;}
        readonly Queue<Notice> queue=new Queue<Notice>();
        readonly HashSet<string> seen=new HashSet<string>();
        float age;
        int ordinal,total;
        public float Duration => Mathf.Max(1,holdSeconds)+.65f;
        bool Reduced => MineDemo.UI.PanelMotion.ReduceMotion;
        void Update()=>Advance(Time.unscaledDeltaTime);
        void OnDisable()=>Clear();
        public bool Enqueue(string recipeId,string displayName,Sprite sprite,string source="Đã thêm vào sổ công thức")
        {
            if(string.IsNullOrWhiteSpace(recipeId)||string.IsNullOrWhiteSpace(displayName)||!seen.Add(recipeId))return false;
            queue.Enqueue(new Notice{id=recipeId,name=PixelText.Normalize(displayName),icon=sprite,source=PixelText.Normalize(source)});
            total++;if(!IsShowing)StartNext();else UpdateCounter();return true;
        }
        void UpdateCounter(){if(counter)PixelText.Set(counter,total>1?$"{ordinal} / {total}":"");}
        void StartNext()
        {
            if(queue.Count==0){CurrentId=null;if(group)group.alpha=0;return;}
            var n=queue.Dequeue();CurrentId=n.id;ordinal++;age=0;
            if(icon){icon.sprite=n.icon;icon.enabled=n.icon;}
            if(recipeName)PixelText.Set(recipeName,n.name);
            if(detail)PixelText.Set(detail,n.source);
            UpdateCounter();Sample();Presented?.Invoke(n.id);
        }
        public void Advance(float seconds)
        {
            if(!IsShowing||!float.IsFinite(seconds)||seconds<=0)return;
            float remaining=seconds;
            while(IsShowing&&remaining>0)
            {
                float step=Mathf.Min(remaining,Duration-age);age+=step;remaining-=step;Sample();
                if(age+0.00001f<Duration)break;
                string finished=CurrentId;CurrentId=null;
                if(group)group.alpha=0;PresentationEnded?.Invoke(finished);if(!IsShowing)StartNext();
            }
        }
        void Sample()
        {
            float enter=Mathf.Clamp01(age/.25f),leave=Mathf.Clamp01((age-Duration+.3f)/.3f);
            if(group){group.alpha=enter*(1-leave);group.blocksRaycasts=false;group.interactable=false;}
            if(content)
            {
                float bounce=enter<.7f?Mathf.Lerp(.94f,1.025f,enter/.7f):Mathf.Lerp(1.025f,1,(enter-.7f)/.3f);
                content.localScale=Vector3.one*(Reduced?1:bounce);
                content.anchoredPosition=Reduced?Vector2.zero:new Vector2(0,Mathf.Round(18*(1-enter)+10*leave));
            }
            if(iconRoot)iconRoot.localScale=Vector3.one*(Reduced?1:1+.08f*Mathf.Sin(Mathf.Clamp01(age/.7f)*Mathf.PI));
            if(sweep){sweep.gameObject.SetActive(!Reduced&&age>.22f&&age<1.05f);sweep.anchoredPosition=new Vector2(Mathf.Round(Mathf.Lerp(-180,180,Mathf.Clamp01((age-.22f)/.83f))),compact?-44:-68);}
            float burst=Mathf.Clamp01((age-.15f)/.85f);
            if(sparkleGroup)sparkleGroup.alpha=Reduced?0:age<.15f?0:1-burst;
            if(sparks!=null)for(int i=0;i<sparks.Length;i++)
            {
                float angle=(i+.25f)*Mathf.PI*2/Mathf.Max(1,sparks.Length),radius=34+burst*22;
                sparks[i].anchoredPosition=new Vector2(Mathf.Round(Mathf.Cos(angle)*radius),Mathf.Round(Mathf.Sin(angle)*radius));
            }
            if(accent)accent.color=Color.Lerp(new Color32(112,150,90,255),new Color32(230,198,119,255),Reduced?0:Mathf.Sin(Mathf.Clamp01(age/.65f)*Mathf.PI));
        }
        public void Clear()
        {
            CurrentId=null;queue.Clear();seen.Clear();age=0;ordinal=total=0;
            if(group){group.alpha=0;group.blocksRaycasts=false;group.interactable=false;}
            if(sparkleGroup)sparkleGroup.alpha=0;
            if(content){content.localScale=Vector3.one;content.anchoredPosition=Vector2.zero;}
            if(iconRoot)iconRoot.localScale=Vector3.one;
        }
    }
}
