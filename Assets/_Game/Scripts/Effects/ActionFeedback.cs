using UnityEngine;
using TMPro;

namespace MineDemo.VFX
{
    public sealed class ActionFeedback : MonoBehaviour
    {
        static int live;
        static Sprite pixel;
        TMP_Text label;
        float age, duration;
        Vector3 origin;
        bool reduced;
        SpriteRenderer warning;
        Transform warningTarget;
        MineDemo.Hunting.HuntableAnimal warningOwner;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset()=>live=0;
        public static void Pop(string text,Vector3 at,Color color,float seconds=.7f)
        {
            if(live>=24||string.IsNullOrEmpty(text))return;
            var go=new GameObject("Action feedback");go.transform.position=at;
            var effect=go.AddComponent<ActionFeedback>();effect.duration=Mathf.Max(.1f,seconds);effect.origin=at;
            effect.reduced=MineDemo.UI.GamePreferences.ReducedMotion;
            var t=go.AddComponent<TextMeshPro>();effect.label=t;t.text=text;t.fontSize=3;t.color=color;
            t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(5,1);
            t.GetComponent<MeshRenderer>().sortingOrder=32010;live++;
        }
        public static void Telegraph(Vector3 feet,Vector2 direction,float seconds,Transform target=null,MineDemo.Hunting.HuntableAnimal owner=null)
        {
            if(pixel==null){var tex=new Texture2D(1,1){filterMode=FilterMode.Point};tex.SetPixel(0,0,Color.white);tex.Apply();pixel=Sprite.Create(tex,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);}
            var sr=new GameObject("Attack direction warning").AddComponent<SpriteRenderer>();sr.sprite=pixel;
            var d=direction.sqrMagnitude>.001f?direction.normalized:Vector2.right;
            sr.transform.position=feet+(Vector3)(d*.65f);sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            sr.transform.localScale=new Vector3(1.1f,.06f,1);sr.color=new Color(1,.65f,.12f,.85f);
            sr.sortingOrder=MineDemo.Hunting.HuntingVfx.OrderAt(feet,3);
            var effect=sr.gameObject.AddComponent<ActionFeedback>();effect.warning=sr;effect.origin=feet;effect.duration=Mathf.Max(.1f,seconds);
            effect.warningTarget=target;effect.warningOwner=owner;
        }
        void Update()
        {
            if(warning!=null)
            {
                age+=Time.deltaTime;
                if(warningOwner!=null ? warningOwner.Current!=MineDemo.Hunting.HuntableAnimal.State.Alert : age>=duration){Destroy(gameObject);return;}
                if(warningTarget!=null){Vector2 d=((Vector2)(warningTarget.position-origin)).normalized;transform.position=origin+(Vector3)(d*.65f);transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);}
                return;
            }
            age+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(age/duration);
            if(label!=null){var c=label.color;c.a=1-p;label.color=c;}
            if(!reduced){transform.position=origin+Vector3.up*(p*.55f);transform.localScale=Vector3.one*(1+Mathf.Sin(Mathf.Min(1,p*5)*Mathf.PI)*.12f);}
            if(age>=duration)Destroy(gameObject);
        }
        void OnDestroy(){if(label!=null)live=Mathf.Max(0,live-1);}
    }
}
