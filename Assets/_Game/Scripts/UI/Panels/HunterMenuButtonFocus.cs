using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HunterMenuButtonFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        public Button button;
        public CanvasGroup highlight;
        public RectTransform caption, sheen;
        public CanvasGroup sheenOpacity;
        bool hovered, selected, pressed, captured, wasFocused;
        float submitTime, sweepTime;
        Vector2 restCaption;

        public void OnPointerEnter(PointerEventData data) => hovered = true;
        public void OnPointerExit(PointerEventData data) { hovered = pressed = false; }
        public void OnSelect(BaseEventData data) => selected = true;
        public void OnDeselect(BaseEventData data) => selected = false;
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && button && button.IsInteractable()) pressed = true;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) pressed = false;
        }
        public void OnSubmit(BaseEventData data) { if (button && button.IsInteractable()) submitTime = .12f; }
        void Update() => Advance(Time.unscaledDeltaTime);

        public void Advance(float seconds)
        {
            if (!button || !highlight || seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            if (!captured && caption) { restCaption = caption.anchoredPosition; captured = true; }
            bool enabled = button.IsInteractable();
            bool focused = enabled && (selected || hovered);
            bool reduced = MineDemo.UI.PanelMotion.ReduceMotion;
            float target = focused ? 1 : 0;
            highlight.alpha = reduced
                ? target : Mathf.MoveTowards(highlight.alpha, target, seconds * 10);
            if (focused && !wasFocused) sweepTime = 0;
            sweepTime = Mathf.Min(.42f, sweepTime + seconds);
            wasFocused = focused;
            submitTime = Mathf.Max(0, submitTime - seconds);
            if (!enabled) { pressed = false; submitTime = 0; }
            if (caption) caption.anchoredPosition = restCaption + (reduced ? Vector2.zero :
                new Vector2(focused ? 2 : 0, enabled && (pressed || submitTime > 0) ? -2 : 0));
            if (sheen && sheenOpacity)
            {
                float p = sweepTime / .42f;
                float travel = Mathf.Max(0, ((RectTransform)button.transform).rect.width * .5f - 20);
                sheen.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(-travel, travel, p)), sheen.anchoredPosition.y);
                sheenOpacity.alpha = focused && !reduced ? Mathf.Sin(p * Mathf.PI) * .65f : 0;
            }
        }

        void OnDisable()
        {
            ResetFeedback();
        }

        public void ResetFeedback()
        {
            hovered = selected = pressed = wasFocused = false;
            submitTime = sweepTime = 0;
            if (highlight) highlight.alpha = 0;
            if (sheenOpacity) sheenOpacity.alpha = 0;
            if (caption && captured) caption.anchoredPosition = restCaption;
            captured = false;
        }
    }
}
