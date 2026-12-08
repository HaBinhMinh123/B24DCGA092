using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class MenuCampBackgroundMotion : MonoBehaviour
    {
        public Image picture,hunterHead,dogHead;
        public Material materialTemplate;
        public Sprite[] hunterFrames,dogFrames;
        public float loopSeconds=8;
        public int HunterPose { get; private set; }
        public int DogPose { get; private set; }
        public Material RuntimeMaterial=>live;
        Material live,previous;
        float clock;
        static readonly int Phase=Shader.PropertyToID("_Phase"),Reduced=Shader.PropertyToID("_Reduced");
        void OnEnable(){clock=0;SampleNormalized(0,MineDemo.UI.PanelMotion.ReduceMotion);}
        void Update()=>Advance(Time.unscaledDeltaTime);
        void Ensure()
        {
            if(live||!picture||!materialTemplate)return;
            previous=picture.material;live=new Material(materialTemplate){name="Menu camp living (instance)",hideFlags=HideFlags.HideAndDontSave};picture.material=live;
        }
        public void Advance(float delta)
        {
            if(delta<0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            clock=Mathf.Repeat(clock+delta,Mathf.Max(.1f,loopSeconds));
            SampleNormalized(clock/Mathf.Max(.1f,loopSeconds),MineDemo.UI.PanelMotion.ReduceMotion);
        }
        public void SampleNormalized(float phase,bool reduced=false)
        {
            if(!picture||!hunterHead||!dogHead||hunterFrames==null||hunterFrames.Length!=8||dogFrames==null||dogFrames.Length!=8)return;
            Ensure();if(!live)return;
            phase=reduced?0:Mathf.Repeat(phase,1);float t=phase*8;
            live.SetFloat(Phase,phase);live.SetFloat(Reduced,reduced?1:0);
            HunterPose=t<1.35f?0:t<1.46f?1:t<2?0:t<2.7f?2:t<3?3:t<4.5f?4:t<4.62f?5:t<5.4f?4:t<5.7f?6:t<6.8f?7:0;
            DogPose=t<.8f?0:t<1.2f?1:t<1.5f?2:t<2.6f?3:t<2.72f?4:t<3.3f?3:t<3.65f?5:t<4?6:t<7.5f?7:0;
            hunterHead.sprite=hunterFrames[HunterPose];dogHead.sprite=dogFrames[DogPose];
            var size=picture.rectTransform.rect.size;
            hunterHead.rectTransform.sizeDelta=dogHead.rectTransform.sizeDelta=new Vector2(size.x/10,size.y*64/360);
            float breath=reduced?0:Mathf.Round((.5f+.5f*Mathf.Sin(phase*Mathf.PI*4))*.7f);
            hunterHead.rectTransform.anchoredPosition=new Vector2(0,breath*size.y/360);
            dogHead.rectTransform.anchoredPosition=Vector2.zero;
            float light=reduced?1:.96f+.025f*Mathf.Sin(phase*Mathf.PI*18);
            hunterHead.color=dogHead.color=new Color(light,light,light,1);
        }
        public void Release()
        {
            if(!live)return;if(picture&&picture.material==live)picture.material=previous;
            if(Application.isPlaying)Destroy(live);else DestroyImmediate(live);live=null;
        }
        void OnDisable()=>Release();
    }
}
