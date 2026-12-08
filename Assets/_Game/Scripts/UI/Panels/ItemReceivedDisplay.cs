using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ItemReceivedDisplay : MonoBehaviour
    {
        public Canvas canvas;
        public Camera worldCamera;
        public RectTransform template;
        public Vector3 headOffset=new Vector3(0,1.8f,0);
        public const float Lifetime=1.7f;
        sealed class Entry
        {
            public Sprite icon;public string name;public int count;public Transform target;public Vector3 position;
            public RectTransform rect;public CanvasGroup group;public float age;
        }
        readonly Queue<Entry> pending=new Queue<Entry>();
        readonly List<Entry> active=new List<Entry>();
        float cooldown;
        public int ActiveCount=>active.Count;
        public int PendingCount=>pending.Count;
        public void Show(Sprite icon,string itemName,int count,Transform player,Vector3 fallbackPosition)
        {
            if(count<=0)return;
            pending.Enqueue(new Entry{icon=icon,name=itemName??"Vật phẩm",count=count,target=player,position=player?player.position:fallbackPosition});
        }
        void LateUpdate()=>Advance(Time.unscaledDeltaTime);
        void OnDisable()=>Clear();
        public void Clear()
        {
            foreach(var e in active)if(e.rect){if(Application.isPlaying)Destroy(e.rect.gameObject);else DestroyImmediate(e.rect.gameObject);}
            active.Clear();pending.Clear();cooldown=0;
        }
        public void Advance(float delta)
        {
            if(delta<0 || float.IsNaN(delta) || float.IsInfinity(delta))return;
            cooldown-=delta;
            for(int i=active.Count-1;i>=0;i--)
            {
                var e=active[i];e.age+=delta;
                if(e.age>=Lifetime){if(Application.isPlaying)Destroy(e.rect.gameObject);else DestroyImmediate(e.rect.gameObject);active.RemoveAt(i);}
            }
            if(pending.Count>0 && active.Count<3 && cooldown<=0)
            {
                var e=pending.Dequeue();e.rect=Instantiate(template,template.parent);e.rect.gameObject.SetActive(true);e.group=e.rect.GetComponent<CanvasGroup>();
                var icon=e.rect.Find("Icon").GetComponent<Image>();icon.sprite=e.icon;icon.enabled=e.icon;
                e.rect.Find("Name").GetComponent<Text>().text=e.name;
                e.rect.Find("Count").GetComponent<Text>().text="+"+e.count;
                active.Add(e);cooldown=.24f;
            }
            var camera=worldCamera?worldCamera:Camera.main;
            for(int i=0;i<active.Count;i++)
            {
                var e=active[i];if(e.target)e.position=e.target.position;
                Vector3 screen=camera?camera.WorldToScreenPoint(e.position+headOffset):new Vector3(Screen.width*.5f,Screen.height*.5f,1);
                var parent=(RectTransform)template.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var point);
                float p=Mathf.Clamp01(e.age/.2f),outAlpha=1-Mathf.Clamp01((e.age-1.2f)/.5f);
                e.group.alpha=screen.z>0?p*outAlpha:0;
                e.rect.localScale=Vector3.one*Mathf.Lerp(.88f,1,Mathf.SmoothStep(0,1,p));
                point.y+=(active.Count-1-i)*48+e.age*18;
                point.x=Mathf.Clamp(point.x,parent.rect.xMin+130,parent.rect.xMax-130);
                point.y=Mathf.Clamp(point.y,parent.rect.yMin+24,parent.rect.yMax-24);
                e.rect.anchoredPosition=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
            }
        }
    }
}
