using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ContextPromptDisplay : MonoBehaviour
    {
        public TMP_Text keyText,labelText,detailText;
        public Image itemIcon;
        public void SetContent(string key,string action,string detail,Sprite icon=null)
        {
            keyText.text=key;labelText.text=action;detailText.text=detail;itemIcon.sprite=icon;itemIcon.enabled=icon;
        }
    }
}
