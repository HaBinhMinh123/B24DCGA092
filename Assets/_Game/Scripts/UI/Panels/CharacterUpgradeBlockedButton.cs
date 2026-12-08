using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class CharacterUpgradeBlockedButton : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        public Button button;
        public CharacterUpgradeDisplay view;
        public void OnPointerDown(PointerEventData data)
        {
            if(data!=null&&data.button==PointerEventData.InputButton.Left&&button&&!button.IsInteractable()&&view)view.NotifyUnavailable();
        }
        public void OnSubmit(BaseEventData data)
        {
            if(button&&!button.IsInteractable()&&view)view.NotifyUnavailable();
        }
    }
}
