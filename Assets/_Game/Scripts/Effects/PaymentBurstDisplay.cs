using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class PaymentBurstDisplay : MonoBehaviour
    {
        public Sprite[] spin;
        public SpriteRenderer[] coins=System.Array.Empty<SpriteRenderer>(),glints=System.Array.Empty<SpriteRenderer>();
        public TextMeshPro amountLabel,tipLabel;
        public const float Lifetime=1.4f;
        public bool IsPlaying{get;private set;}
        public int VisibleCoinCount{get;private set;}
        public Vector3 originOffset=new Vector3(0,.1f,0);
        float age;
        int total,tip;
        bool Reduced=>MineDemo.UI.PanelMotion.ReduceMotion;
        public void Play(int totalGold,int tipGold,Transform anchor)
        {PlayAt(totalGold,tipGold,anchor?anchor.position:transform.position-originOffset);}
        public void PlayAt(int totalGold,int tipGold,Vector3 position)
        {
            if(totalGold<=0||spin==null||spin.Length==0)return;
            gameObject.SetActive(true);transform.position=position+originOffset;age=0;total=totalGold;tip=Mathf.Clamp(tipGold,0,totalGold);VisibleCoinCount=tip>0?coins.Length:Mathf.Min(5,coins.Length);IsPlaying=true;
            amountLabel.text="+"+total;tipLabel.text=tip>0?"TIP +"+tip:"";Sample();
        }
        public void SetSorting(int layerID,int order)
        {
            foreach(var sr in coins){sr.sortingLayerID=layerID;sr.sortingOrder=order;}
            foreach(var sr in glints){sr.sortingLayerID=layerID;sr.sortingOrder=order+1;}
            foreach(var text in new[]{amountLabel,tipLabel}){var sr=text.GetComponent<MeshRenderer>();sr.sortingLayerID=layerID;sr.sortingOrder=order+2;}
        }
        void LateUpdate()=>Advance(Time.unscaledDeltaTime);
        void OnDisable()=>Clear();
        public void Clear()
        {
            IsPlaying=false;VisibleCoinCount=0;foreach(var sr in coins)sr.enabled=false;foreach(var sr in glints)sr.enabled=false;
            if(amountLabel)amountLabel.gameObject.SetActive(false);if(tipLabel)tipLabel.gameObject.SetActive(false);
        }
        public void Advance(float delta)
        {
            if(!IsPlaying||delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            age+=delta;if(age>=Lifetime){Clear();return;}Sample();
        }
        static Vector3 Snap(Vector3 p)=>new Vector3(Mathf.Round(p.x*32)/32,Mathf.Round(p.y*32)/32,p.z);
        void Sample()
        {
            for(int i=0;i<coins.Length;i++)
            {
                var sr=coins[i];float t=age-i*.025f;bool active=i<VisibleCoinCount&&t>=0&&t<1.05f&&!Reduced;sr.enabled=active;if(!active)continue;
                float u=VisibleCoinCount>1?i/(float)(VisibleCoinCount-1):.5f;float vx=Mathf.Lerp(-1.3f,1.3f,u),vy=2.25f+(i%3)*.26f;
                sr.transform.localPosition=Snap(new Vector3(vx*t,vy*t-2.8f*t*t,0));sr.transform.localScale=Vector3.one*(tip>0?.65f:.55f);
                sr.sprite=spin[(Mathf.FloorToInt(t*12)+i)%spin.Length];sr.color=new Color(1,1,1,Mathf.Clamp01(t/.06f)*(1-Mathf.Clamp01((t-.72f)/.33f)));
            }
            for(int i=0;i<glints.Length;i++)
            {
                var sr=glints[i];float t=age-(.1f+i*.09f);sr.enabled=!Reduced&&t>=0&&t<.38f;if(!sr.enabled)continue;
                float a=(i*137.5f+15)*Mathf.Deg2Rad;sr.transform.localPosition=Snap(new Vector3(Mathf.Cos(a)*(.25f+t*.7f),.4f+Mathf.Sin(a)*.25f+t*.35f,0));
                sr.transform.localScale=Vector3.one*(.65f+Mathf.Sin(t/.38f*Mathf.PI)*.55f);sr.color=new Color(1,.94f,.67f,Mathf.Sin(t/.38f*Mathf.PI));
            }
            float alpha=Mathf.Clamp01(age/.12f)*(1-Mathf.Clamp01((age-1.03f)/.37f));
            amountLabel.gameObject.SetActive(true);tipLabel.gameObject.SetActive(tip>0);
            amountLabel.transform.localPosition=Snap(new Vector3(0,1f+(Reduced?0:age*.35f),-.02f));
            tipLabel.transform.localPosition=amountLabel.transform.localPosition+new Vector3(0,-.28f,0);
            float enter=Mathf.Clamp01(age/.2f),q=enter-1,pop=1+2.70158f*q*q*q+1.70158f*q*q;
            amountLabel.transform.localScale=Vector3.one*(Reduced?1:Mathf.LerpUnclamped(.75f,1,pop));tipLabel.transform.localScale=Vector3.one;
            amountLabel.color=new Color(1,.87f,.45f,alpha);tipLabel.color=new Color(.78f,.91f,.58f,alpha);
        }
    }
}
