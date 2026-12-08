using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public interface IWorkshopWeaponPayload { string WeaponId { get; } }
    public sealed class WeaponWorkshopDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IWorkshopWeaponPayload
    {
        public WeaponWorkshopDisplay owner;public string weaponId;public Image icon;
        public string WeaponId=>weaponId;
        RectTransform ghost,canvasRect;Canvas canvas;
        public void OnBeginDrag(PointerEventData data)
        {
            if(!owner||owner.IsPending||data.button!=PointerEventData.InputButton.Left||!icon||!icon.sprite)return;
            canvas=GetComponentInParent<Canvas>().rootCanvas;canvasRect=(RectTransform)canvas.transform;
            ghost=(RectTransform)new GameObject("Weapon drag preview",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(CanvasGroup)).transform;
            ghost.SetParent(canvasRect,false);ghost.sizeDelta=new Vector2(68,68);ghost.anchorMin=ghost.anchorMax=ghost.pivot=new Vector2(.5f,.5f);
            ghost.gameObject.layer=canvas.gameObject.layer;
            var image=ghost.GetComponent<Image>();image.sprite=icon.sprite;image.preserveAspect=true;image.raycastTarget=false;
            var group=ghost.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;group.alpha=.85f;
            owner.SetDropHighlight(true);OnDrag(data);
        }
        public void OnDrag(PointerEventData data)
        {
            if(!ghost)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,data.position,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var p);
            ghost.anchoredPosition=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
        }
        public void OnEndDrag(PointerEventData data)=>Clear();
        void OnDisable()=>Clear();
        void Clear(){if(owner)owner.SetDropHighlight(false);if(ghost){if(Application.isPlaying)Destroy(ghost.gameObject);else DestroyImmediate(ghost.gameObject);}ghost=null;}
    }
}
