using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform face;
        public Image focus;
        public bool selectedState;
        [SerializeField] private GameObject tooltip;
        [SerializeField] private RectTransform rotatingIcon;
        private Button button;
        private bool hovered, selected, pressed;
        private void Awake() { button = GetComponent<Button>(); }
        private void Update() { Refresh(); }
        private void OnDisable() { hovered = selected = pressed = false; Refresh(); }
        private void Refresh()
        {
            bool enabled = button != null && button.IsInteractable();
            if (face != null) face.anchoredPosition = enabled && pressed ? Vector2.down * 4 : Vector2.zero;
            if (focus != null) focus.enabled = selectedState || enabled && (hovered || selected);
            bool active=enabled&&(hovered||selected);
            if(tooltip!=null&&tooltip.activeSelf!=active)tooltip.SetActive(active);
            if(rotatingIcon!=null)
            {
                float angle=active&&!PanelMotion.ReduceMotion?18f:0;
                rotatingIcon.localRotation=Quaternion.Slerp(rotatingIcon.localRotation,Quaternion.Euler(0,0,angle),1-Mathf.Exp(-16*Time.unscaledDeltaTime));
            }
        }
        public void OnPointerEnter(PointerEventData e) { hovered = true; }
        public void OnPointerExit(PointerEventData e) { hovered = pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        public void OnSelect(BaseEventData e) { selected = true; }
        public void OnDeselect(BaseEventData e) { selected = pressed = false; }
    }
}
