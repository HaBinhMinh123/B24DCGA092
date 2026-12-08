using UnityEngine;
using UnityEngine.EventSystems;

namespace MineDemo.VFX
{
    public sealed class WeaponWorkshopDropTarget : MonoBehaviour, IDropHandler
    {
        public WeaponWorkshopDisplay view;
        public void OnDrop(PointerEventData data)
        {
            if(!view||view.IsPending)return;
            if(data?.pointerDrag)foreach(var component in data.pointerDrag.GetComponents<MonoBehaviour>())
                if(component is IWorkshopWeaponPayload payload){view.SelectWeapon(payload.WeaponId);view.SetDropHighlight(false);return;}
            view.RejectDrop();view.SetDropHighlight(false);
        }
    }
}
