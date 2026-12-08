using System;
using System.Linq;
using MineDemo.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class ConfirmWindow : MonoBehaviour
    {
        public static ConfirmWindow Current { get; private set; }
        public static bool IsOpen => Current != null && Current.gameObject.activeInHierarchy;
        public SleepConfirmationDisplay View { get; private set; }
        public Button Confirm => View != null ? View.sleep : null;
        public Button Cancel => View != null ? View.later : null;
        public string Title { get; private set; }
        public TMP_Text Warning { get; private set; }
        Action yes, no;
        bool answered;

        public static ConfirmWindow Show(Transform parent, string title, string subtitle, string chip, string message, string warning, string confirmLabel, string cancelLabel, Action onYes, Action onNo = null)
        {
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.sleepConfirmation : null;
            if (prefab == null || parent == null) { onYes?.Invoke(); return null; }
            if (Current != null) Destroy(Current.gameObject);
            var go = Instantiate(prefab, parent, false);
            go.name = "Confirm Window";
            go.transform.SetAsLastSibling();
            var w = go.AddComponent<ConfirmWindow>();
            w.View = go.GetComponentInChildren<SleepConfirmationDisplay>(true);
            w.yes = onYes; w.no = onNo; w.Title = title;
            TMP_Text Named(string n) => go.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == n);
            if (Named("Title") is TMP_Text head) head.text = title;
            if (Named("Subtitle") is TMP_Text sub) sub.text = subtitle;
            if (w.View.wakeDay != null) w.View.wakeDay.text = chip;
            if (w.View.message != null) w.View.message.text = message;
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Item icon" || t.name == "Stamina restore").ToArray())
                t.gameObject.SetActive(false);
            var restore = go.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.text.StartsWith("Hồi đầy"));
            if (restore != null)
            {
                w.Warning = restore;
                restore.text = warning ?? "";
                restore.alignment = TextAlignmentOptions.Center;
                var r = restore.rectTransform; var host = (RectTransform)w.View.transform;
                var hc = new Vector3[4]; host.GetWorldCorners(hc);
                r.pivot = new Vector2(.5f, r.pivot.y);
                r.sizeDelta = new Vector2(host.rect.width * .8f, Mathf.Max(r.sizeDelta.y, 28));
                r.position = new Vector3((hc[0].x + hc[2].x) * .5f, r.position.y, r.position.z);
                restore.color = new Color(.91f, .63f, .44f);
                restore.textWrappingMode = TextWrappingModes.NoWrap; restore.overflowMode = TextOverflowModes.Overflow;
                restore.enableAutoSizing = false; restore.fontSize = 18;
            }
            var panel = (RectTransform)w.View.transform;
            Canvas.ForceUpdateCanvases();
            var c = new Vector3[4]; panel.GetWorldCorners(c);
            float shown = c[2].x - c[0].x, wanted = Screen.width * .48f;
            if (shown > 1 && shown < wanted * .9f) panel.localScale *= Mathf.Min(wanted / shown, (Screen.height * .8f) / Mathf.Max(1, c[2].y - c[0].y));
            void Label(Button b, string text)
            {
                var l = b != null ? b.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault() : null;
                if (l == null) return;
                l.text = text; l.rectTransform.anchoredPosition = new Vector2(0, l.rectTransform.anchoredPosition.y);
                l.enableAutoSizing = true; l.fontSizeMin = 12; l.fontSizeMax = Mathf.Max(l.fontSize, 18);
            }
            Label(w.View.sleep, confirmLabel); Label(w.View.later, cancelLabel);
            ButtonOrder.ConfirmRight(w.View.sleep, w.View.later);
            w.View.SleepRequested += () => w.Answer(true);
            w.View.CancelRequested += () => w.Answer(false);
            go.SetActive(true);
            Current = w;
            if (w.View.later != null && UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(w.View.later.gameObject);
            return w;
        }

        void Answer(bool accepted)
        {
            if (answered) return;
            answered = true;
            if (Current == this) Current = null;
            Destroy(gameObject);
            (accepted ? yes : no)?.Invoke();
        }

        void Update()
        {
            if (!answered && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && View != null && View.later != null) View.later.onClick.Invoke();
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }
}
