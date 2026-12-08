using UnityEngine;
using UnityEngine.EventSystems;

namespace MineDemo.VFX
{
    public sealed class QuestAcceptHint : MonoBehaviour,IPointerDownHandler,ISubmitHandler
    {
        public QuestBoardDisplay view;
        void Hint(){if(view&&!view.accept.interactable&&!view.IsPending)view.RequestAccept();}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Hint();}
        public void OnSubmit(BaseEventData e)=>Hint();
    }
}
