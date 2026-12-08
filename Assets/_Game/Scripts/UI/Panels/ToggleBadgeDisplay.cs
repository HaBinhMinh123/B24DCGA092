using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ToggleBadgeDisplay : MonoBehaviour
    {
        public Toggle toggle;
        public RectTransform thumb;
        public TMP_Text label;
        void OnEnable(){toggle.onValueChanged.AddListener(Changed);Refresh();}
        void OnDisable(){toggle.onValueChanged.RemoveListener(Changed);}
        void Changed(bool value)=>Refresh();
        public void Refresh(){thumb.anchoredPosition=new Vector2(toggle.isOn?9:-9,0);label.text=toggle.isOn?"BẬT":"TẮT";label.color=toggle.isOn?new Color(.69f,.82f,.53f):new Color(.65f,.59f,.49f);}
    }
}
