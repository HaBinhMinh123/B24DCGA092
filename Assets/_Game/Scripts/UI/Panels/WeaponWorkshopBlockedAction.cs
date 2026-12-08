using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class WeaponWorkshopBlockedAction : MonoBehaviour,IPointerDownHandler,ISubmitHandler
    {
        public WeaponWorkshopDisplay view;
        public WeaponWorkshopDisplay.Operation operation;
        void Hint(){var button=GetComponent<Button>();if(view&&button&&!button.interactable&&!view.IsPending)view.RequestOperation(operation);}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Hint();}
        public void OnSubmit(BaseEventData e)=>Hint();
    }
}
