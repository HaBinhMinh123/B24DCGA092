using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [RequireComponent(typeof(Toggle))]
    public sealed class SettingsSwitchVisual : MonoBehaviour
    {
        [SerializeField] private RectTransform thumb;
        [SerializeField] private Image track;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private Color onColor=new Color(.75f,.52f,.25f),offColor=new Color(.28f,.23f,.19f);
        private Toggle toggle;
        private Coroutine slideRoutine;
        private void Awake(){toggle=GetComponent<Toggle>();}
        private void OnEnable(){if(toggle==null)Awake();toggle.onValueChanged.AddListener(Changed);Refresh(false);}
        private void OnDisable(){toggle.onValueChanged.RemoveListener(Changed);if(slideRoutine!=null)StopCoroutine(slideRoutine);slideRoutine=null;}
        private void Changed(bool value)=>Refresh(true);
        public void Refresh(bool animate)
        {
            if(toggle==null)toggle=GetComponent<Toggle>();
            if(slideRoutine!=null)StopCoroutine(slideRoutine);
            if(stateText!=null)stateText.text=toggle.isOn?"BẬT":"TẮT";
            Vector2 target=new Vector2(toggle.isOn?28:-28,0);Color color=toggle.isOn?onColor:offColor;
            if(thumb.anchoredPosition==target&&track.color==color){slideRoutine=null;return;}
            if(animate&&isActiveAndEnabled&&!PanelMotion.ReduceMotion)slideRoutine=StartCoroutine(Slide(target,color));
            else {thumb.anchoredPosition=target;track.color=color;slideRoutine=null;}
        }
        private IEnumerator Slide(Vector2 target,Color color)
        {
            var start=thumb.anchoredPosition;var from=track.color;float elapsed=0;
            while(elapsed<.14f){elapsed+=Time.unscaledDeltaTime;float t=1-Mathf.Pow(1-Mathf.Clamp01(elapsed/.14f),3);thumb.anchoredPosition=Vector2.Lerp(start,target,t);track.color=Color.Lerp(from,color,t);yield return null;}
            thumb.anchoredPosition=target;track.color=color;slideRoutine=null;
        }
    }
}
