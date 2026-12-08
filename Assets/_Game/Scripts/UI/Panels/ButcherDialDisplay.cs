using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ButcherDialDisplay : MonoBehaviour
    {
        public enum Grade { Normal, Good, Perfect }
        public RectTransform needle,resultRoot,slash,secondSlash;
        public Image goodZone,perfectZone,flash;
        public Text result,title,hint;
        public Text resultEcho;
        public CanvasGroup echoVisibility;
        public RectTransform echoRoot;
        public Image[] resultAccents;
        public ButcherResultLettering lettering;
        public RectTransform[] zoneDividers,resultRays;
        public CanvasGroup results;
        public RectTransform[] sparks;
        float stoppedAngle,resultTime;
        Grade grade;
        Color gradeColor;
        bool resolving;
        public void Begin(string heading,float good=.3f,float perfect=.1f)
        {
            gameObject.SetActive(true);title.text=heading;resolving=false;results.alpha=0;flash.color=Color.clear;
            var motion=GetComponent<WindowMotion>();if(motion)motion.Show();
            Zone(goodZone,Mathf.Clamp01(good));Zone(perfectZone,Mathf.Clamp(perfect,0,Mathf.Clamp01(good)));
            if(zoneDividers!=null && zoneDividers.Length==4)
            {
                float[] edges={.5f-goodZone.fillAmount/2,.5f-perfectZone.fillAmount/2,.5f+perfectZone.fillAmount/2,.5f+goodZone.fillAmount/2};
                for(int i=0;i<4;i++){float a=edges[i]*Mathf.PI*2;zoneDividers[i].anchoredPosition=new Vector2(Mathf.Sin(a)*85,15+Mathf.Cos(a)*85);zoneDividers[i].localRotation=Quaternion.Euler(0,0,-edges[i]*360);}
            }
            hint.text="SPACE · Chốt dao";SetNeedle(0);slash.gameObject.SetActive(false);secondSlash.gameObject.SetActive(false);
            needle.localScale=Vector3.one;foreach(var spark in sparks)spark.gameObject.SetActive(false);
            if(echoVisibility)echoVisibility.alpha=0;
            if(resultRays!=null)foreach(var ray in resultRays)ray.gameObject.SetActive(false);
        }
        static void Zone(Image image,float size){image.fillAmount=size;image.rectTransform.localRotation=Quaternion.Euler(0,0,-360*(.5f-size*.5f));}
        public void SetNeedle(float progress){if(!resolving)needle.localRotation=Quaternion.Euler(0,0,90-360*Mathf.Repeat(progress,1));}
        public void Resolve(Grade outcome)
        {
            if(resolving)return;
            grade=outcome;resolving=true;resultTime=0;stoppedAngle=needle.localEulerAngles.z;
            result.text=grade.ToString().ToUpperInvariant();result.color=grade==Grade.Perfect?new Color(1,.83f,.32f):grade==Grade.Good?new Color(1,.55f,.49f):new Color(.91f,.83f,.68f);
            gradeColor=result.color;
            if(resultEcho){resultEcho.text=result.text;resultEcho.color=result.color;}
            if(resultAccents!=null)foreach(var accent in resultAccents)accent.color=result.color;
            if(lettering){lettering.bottom=result.color;lettering.top=Color.Lerp(result.color,Color.white,.8f);result.color=Color.white;lettering.sweep=-2;lettering.Refresh();}
            hint.text="";SampleResult(0);
        }
        void Update(){if(resolving){resultTime+=Time.unscaledDeltaTime;SampleResult(resultTime);}}
        public void Hide(){resolving=false;WindowMotion.CloseView(gameObject,()=>gameObject.SetActive(false));}
        public void SampleResult(float time)
        {
            float t=Mathf.Max(0,time),wind=Mathf.SmoothStep(0,1,t/.1f),cut=Mathf.SmoothStep(0,1,(t-.1f)/.13f),recover=Mathf.SmoothStep(0,1,(t-.23f)/.2f);
            needle.localRotation=Quaternion.Euler(0,0,stoppedAngle+wind*24-cut*78+recover*54);
            needle.localScale=Vector3.one*(1+cut*.13f-recover*.13f);
            float slashAlpha=Mathf.Clamp01((t-.12f)/.04f)*(1-Mathf.Clamp01((t-.22f)/.18f));
            slash.gameObject.SetActive(slashAlpha>0);slash.GetComponent<Image>().color=new Color(gradeColor.r,gradeColor.g,gradeColor.b,slashAlpha);
            slash.localScale=new Vector3(Mathf.Lerp(.3f,1,cut),1,1);
            secondSlash.gameObject.SetActive(grade==Grade.Perfect && t>.2f && t<.42f);
            float p=Mathf.Clamp01((t-.17f)/.32f),appear=Mathf.SmoothStep(0,1,p);
            results.alpha=Mathf.Clamp01((t-.17f)/.07f)*(1-Mathf.Clamp01((t-1.15f)/.35f));
            float q=p-1,pop=1+2.70158f*q*q*q+1.70158f*q*q;
            float impact=grade==Grade.Perfect?1.32f:grade==Grade.Good?1.17f:1.08f;
            float scale=p<.62f?Mathf.Lerp(.18f,impact,Mathf.SmoothStep(0,1,p/.62f)):Mathf.Lerp(impact,1,Mathf.SmoothStep(0,1,(p-.62f)/.38f));
            resultRoot.anchoredPosition=new Vector2(0,Mathf.Lerp(12,-119,pop)+Mathf.Max(0,t-1.15f)*25);
            resultRoot.localScale=new Vector3(scale,scale,1);
            resultRoot.localRotation=Quaternion.Euler(0,0,Mathf.Sin(p*Mathf.PI*2)*(1-p)*(grade==Grade.Perfect?9:4));
            if(echoVisibility)
            {
                float ep=Mathf.Clamp01((t-.22f)/.35f);echoVisibility.alpha=(1-ep)*.22f*(t>.22f?1:0);
                echoRoot.localScale=Vector3.one*Mathf.Lerp(1,grade==Grade.Perfect?1.65f:1.35f,ep);
            }
            if(lettering){lettering.sweep=Mathf.Lerp(-.25f,1.25f,Mathf.Clamp01((t-.45f)/.65f));lettering.Refresh();}
            if(resultRays!=null)for(int i=0;i<resultRays.Length;i++)
            {
                float rp=Mathf.Clamp01((t-.24f)/.7f);bool show=t>.24f && t<.94f && (grade==Grade.Perfect || grade==Grade.Good && i%2==0 || i%4==0);
                var ray=resultRays[i];ray.gameObject.SetActive(show);float a=i*Mathf.PI*2/resultRays.Length;
                ray.anchoredPosition=new Vector2(Mathf.Cos(a)*(95+rp*55),Mathf.Sin(a)*(28+rp*30));ray.localRotation=Quaternion.Euler(0,0,i*360f/resultRays.Length-90);
                ray.localScale=new Vector3(1,(1-rp)*(grade==Grade.Perfect?1.4f:.85f),1);var color=lettering?lettering.bottom:result.color;color.a=1-rp;ray.GetComponent<Image>().color=color;
            }
            flash.color=new Color(gradeColor.r,gradeColor.g,gradeColor.b,(1-Mathf.Clamp01((t-.16f)/.3f))*(t>=.16f?1:0)*(grade==Grade.Perfect?.55f:grade==Grade.Good?.3f:.12f));
            for(int i=0;i<sparks.Length;i++)
            {
                bool visible=grade!=Grade.Normal && (grade==Grade.Perfect || i%2==0) && t>.18f && t<.65f;
                sparks[i].gameObject.SetActive(visible);float particleProgress=Mathf.Clamp01((t-.18f)/.47f),a=i*Mathf.PI/4;
                sparks[i].anchoredPosition=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(35+particleProgress*(grade==Grade.Perfect?90:55));
                sparks[i].localScale=Vector3.one*(1-particleProgress);sparks[i].GetComponent<Image>().color=gradeColor;
            }
        }
    }
}
