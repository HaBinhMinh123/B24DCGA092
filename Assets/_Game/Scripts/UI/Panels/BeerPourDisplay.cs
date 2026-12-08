using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class BeerPourDisplay : MonoBehaviour
    {
        public RectTransform beerFill,foamFill,stream,streamHighlight;
        public RectTransform[] bubbles,droplets;
        public Text beerLabel,foamLabel,status,result;
        public CanvasGroup streamGroup;
        public GradeResultDisplay gradeResult;
        string lastResult;
        public const float CapacityHeight=132;
        float beer,foam,visualTime;bool pouring;
        public void Show(){gameObject.SetActive(true);result.text="";lastResult=null;if(gradeResult)gradeResult.Clear();SetFill(0,0,false);var motion=GetComponent<WindowMotion>();if(motion)motion.Show();}
        public void Hide(){WindowMotion.CloseView(gameObject,()=>gameObject.SetActive(false));}
        public void SetFill(float beerAmount,float foamAmount,bool holding)
        {
            if(float.IsNaN(beerAmount)||float.IsInfinity(beerAmount)||float.IsNaN(foamAmount)||float.IsInfinity(foamAmount))return;
            beer=Mathf.Clamp01(beerAmount);foam=Mathf.Clamp(foamAmount,0,1-beer);pouring=holding && beer+foam<.999f;
            beerFill.sizeDelta=new Vector2(104,beer*CapacityHeight);
            foamFill.anchoredPosition=new Vector2(0,beer*CapacityHeight);foamFill.sizeDelta=new Vector2(104,foam*CapacityHeight);
            beerFill.gameObject.SetActive(beer>0);foamFill.gameObject.SetActive(foam>0);
            beerLabel.text="Bia  "+Mathf.RoundToInt(beer*100)+"%";
            foamLabel.text="Bọt  "+Mathf.RoundToInt((beer+foam>0?foam/(beer+foam):0)*100)+"%";
            status.text=beer+foam>=.999f?"CỐC ĐÃ ĐẦY":pouring?"ĐANG RÓT…":"THẢ NÚT · Bọt đang lắng";
            float height=214-(beer+foam)*CapacityHeight;
            stream.sizeDelta=new Vector2(9,height);streamHighlight.sizeDelta=new Vector2(2,height);
            streamGroup.alpha=pouring?1:0;Sample(visualTime);
        }
        public void ShowResult(string label)
        {
            if(lastResult==label)return;lastResult=label;
            if(!gradeResult){result.text=label;return;}
            result.text="";string key=(label??"").ToUpperInvariant();
            gradeResult.Play(key.Contains("PERFECT")||key.Contains("HOÀN HẢO")?GradeResultDisplay.Grade.Perfect:key.Contains("GOOD")||key=="TỐT"?GradeResultDisplay.Grade.Good:key.Contains("BAD")||key.Contains("BỌT QUÁ")?GradeResultDisplay.Grade.Bad:GradeResultDisplay.Grade.Normal);
        }
        void Update(){visualTime+=Time.unscaledDeltaTime;Sample(visualTime);}
        public void Sample(float time)
        {
            visualTime=time;
            for(int i=0;i<bubbles.Length;i++)
            {
                float p=Mathf.Repeat(time*.4f+i*.173f,1);var bubble=bubbles[i];bubble.gameObject.SetActive(beer>.04f);
                bubble.anchoredPosition=new Vector2(-40+i*13+Mathf.Sin(time*2+i)*2,p*beer*CapacityHeight);
                bubble.localScale=Vector3.one*(.5f+Mathf.Sin(p*Mathf.PI)*.5f);
            }
            for(int i=0;i<droplets.Length;i++)
            {
                var drop=droplets[i];drop.gameObject.SetActive(pouring);float p=Mathf.Repeat(time*2+i*.2f,1);
                drop.anchoredPosition=new Vector2((i%2==0?-1:1)*(8+p*20),-214+(beer+foam)*CapacityHeight+Mathf.Sin(p*Mathf.PI)*14);
                drop.localScale=Vector3.one*(1-p);
            }
            stream.localScale=new Vector3(1+Mathf.Sin(time*28)*.09f,1,1);
        }
    }
}
