using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HarvestProgressDisplay : MonoBehaviour
    {
        public RectTransform fillWindow;
        public Text actionLabel,percentLabel;
        public CanvasGroup visibility;
        public float fillWidth=268;
        public void Show(string action){actionLabel.text=action;visibility.alpha=1;SetProgress(0);var motion=GetComponent<WindowMotion>();if(motion)motion.Show();}
        public void SetProgress(float progress)
        {
            if(float.IsNaN(progress) || float.IsInfinity(progress))return;
            float p=Mathf.Clamp01(progress);
            fillWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,fillWidth*p);
            percentLabel.text=Mathf.FloorToInt(p*100)+"%";
        }
        public void Hide(){WindowMotion.CloseView(gameObject,()=>visibility.alpha=0);}
        void Awake(){visibility.blocksRaycasts=false;visibility.interactable=false;}
    }
}
