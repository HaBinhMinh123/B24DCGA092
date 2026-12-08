using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HuntingHUDButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        public Button button;
        public RectTransform icon;
        Vector3 restScale = Vector3.one;
        bool hovered, pressed;
        float scale = 1;

        void OnEnable()
        {
            if (icon) restScale = icon.localScale;
        }

        void OnDisable()
        {
            hovered = pressed = false;
            scale = 1;
            if (icon) icon.localScale = restScale;
        }

        public void OnPointerEnter(PointerEventData data) => hovered = true;
        public void OnPointerExit(PointerEventData data) => hovered = pressed = false;
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) pressed = true;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) pressed = false;
        }

        void Update()
        {
            if (!icon || !button) return;
            bool reduced = MineDemo.UI.PanelMotion.ReduceMotion;
            float target = button.IsInteractable() && !reduced ? pressed ? .93f : hovered ? 1.05f : 1 : 1;
            scale = reduced ? 1 : Mathf.MoveTowards(scale, target, Time.unscaledDeltaTime * 1.6f);
            icon.localScale = restScale * scale;
        }
    }
}
