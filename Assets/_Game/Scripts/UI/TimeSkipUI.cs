using System.Collections;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class TimeSkipUI : MonoBehaviour
    {
        public static readonly float[] Stops = { 15, 19 };
        [SerializeField, Min(.05f)] private float fadeSeconds = .35f;
        private GameObject canvasGo, panel;
        private TextMeshProUGUI title, body;
        private Button confirmButton;
        private TextMeshProUGUI confirmLabel, cancelLabel;
        private Image fade;
        private PlayerInputController input;
        private MineDemo.VFX.TimeSkipConfirmationDisplay view;
        public bool UsesStyledWindow => view != null;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool Skipping { get; private set; }
        public float TargetHour { get; private set; } = -1;
        public string Message => view != null ? view.waitLabel.text + "\n" + view.message.text : body != null ? body.text : null;
        public int Skips { get; private set; }

        public static float NextStop(float hour)
        {
            if (hour >= 8 && hour < 15) return 15;
            if (hour >= 15 && hour < 19) return 19;
            return -1;
        }

        public static bool MoveClockTo(float hour)
        {
            var clock = FindAnyObjectByType<HubTimeOfDay>(); var game = GameSession.Instance;
            if (clock == null || game == null) return false;
            double offset = (((clock.Day - 1) * 24d + hour) - clock.StartingHour) / 24 * System.Math.Max(30, clock.DayDurationSeconds);
            if (offset > game.HubElapsedSeconds) game.SetHubTimeForTesting(offset);
            clock.ApplyHour(clock.Hour);
            return true;
        }

        public void Open()
        {
            if (IsOpen || Skipping) return;
            input = FindAnyObjectByType<PlayerInputController>();
            if (input != null && input.GameplayBlocked) return;
            var clock = FindAnyObjectByType<HubTimeOfDay>();
            if (clock == null) return;
            Build();
            float hour = clock.Hour; int minute = Mathf.FloorToInt(hour * 60);
            string now = $"{minute / 60:00}:{minute % 60:00}";
            var service = FindAnyObjectByType<MineDemo.Restaurant.RestaurantService>();
            bool serving = service != null && service.State != MineDemo.Restaurant.ServiceState.Closed;
            TargetHour = serving ? -1 : NextStop(hour);
            if (view != null)
            {
                panel.SetActive(true);
                view.SetState(minute, TargetHour > 0 ? Mathf.RoundToInt(TargetHour * 60) : -1, serving);
                PixelFontApplier.ApplyNow((RectTransform)panel.transform);
                if (input != null) input.SetGameplayBlocked(this, true);
                return;
            }
            if (serving) body.text = $"Bây giờ {now}.\nĐang trong ca phục vụ, chưa thể bỏ qua thời gian.";
            else if (TargetHour > 0) body.text = $"Bây giờ {now}.\nBỏ qua tới <b>{TargetHour:00}:00</b>?";
            else body.text = $"Bây giờ {now}.\nĐã hết các mốc trong ngày. Về nhà <b>ngủ</b> để sang ngày mới.";
            confirmButton.gameObject.SetActive(TargetHour > 0);
            cancelLabel.text = TargetHour > 0 ? "ĐỂ SAU" : "ĐÓNG";
            ((RectTransform)cancelLabel.transform.parent).anchoredPosition = new Vector2(TargetHour > 0 ? 95 : 0, -66);
            panel.SetActive(true);
            if (input != null) input.SetGameplayBlocked(this, true);
        }

        public void Cancel()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            if (input != null) input.SetGameplayBlocked(this, false);
        }

        public void Confirm()
        {
            if (!IsOpen || TargetHour <= 0 || Skipping) return;
            panel.SetActive(false);
            StartCoroutine(Skip(TargetHour));
        }

        private IEnumerator Skip(float target)
        {
            Skipping = true;
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, t / fadeSeconds); yield return null; }
            fade.color = Color.black;
            if (MoveClockTo(target)) Skips++;
            yield return new WaitForSecondsRealtime(.15f);
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, 1 - t / fadeSeconds); yield return null; }
            fade.color = Color.clear;
            if (input != null) input.SetGameplayBlocked(this, false);
            Skipping = false;
        }

        private void Update()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys == null) return;
            if (IsOpen && keys.escapeKey.wasPressedThisFrame) { if (view != null) view.Cancel(); else Cancel(); }
        }

        private void OnDestroy()
        {
            if (input != null) input.SetGameplayBlocked(this, false);
            if (canvasGo != null) Destroy(canvasGo);
        }

        private void Build()
        {
            if (canvasGo != null) return;
            canvasGo = new GameObject("Time Skip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasGo, gameObject.scene);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 190;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            var font = FindAnyObjectByType<CharacterHud>(FindObjectsInactive.Include)?.GetComponentInChildren<TMP_Text>(true)?.font;

            var black = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            black.SetParent(canvasGo.transform, false); black.anchorMin = Vector2.zero; black.anchorMax = Vector2.one; black.offsetMin = black.offsetMax = Vector2.zero;
            fade = black.GetComponent<Image>(); fade.color = Color.clear; fade.raycastTarget = false;

            var styled = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.timeSkip : null;
            if (styled != null)
            {
                var go = Instantiate(styled, canvasGo.transform, false);
                view = go.GetComponent<MineDemo.VFX.TimeSkipConfirmationDisplay>();
                view.ConfirmRequested += _ => Confirm();
                view.CancelRequested += Cancel;
                black.SetAsLastSibling();
                panel = go; panel.SetActive(false);
                return;
            }

            RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
            {
                var rt = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform; rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = pos; rt.sizeDelta = size; rt.GetComponent<Image>().color = color;
                return rt;
            }
            TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 pos, Vector2 box)
            {
                var rt = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform; rt.SetParent(parent, false); rt.sizeDelta = box; rt.anchoredPosition = pos;
                var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
                t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1, .93f, .8f); t.raycastTarget = false;
                return t;
            }
            var p = Box(canvasGo.transform, "Time Skip Panel", new Vector2(0, 20), new Vector2(460, 230), new Color(.17f, .11f, .08f, .97f));
            var outline = p.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.78f, .58f, .3f); outline.effectDistance = new Vector2(2, -2);
            title = Label(p, "BỎ QUA THỜI GIAN", 26, new Vector2(0, 78), new Vector2(420, 40)); title.fontStyle = FontStyles.Bold; title.color = new Color(1, .84f, .35f);
            body = Label(p, "", 18, new Vector2(0, 16), new Vector2(410, 78));
            Button MakeButton(string text, float x, Color color, UnityEngine.Events.UnityAction action, out TextMeshProUGUI label)
            {
                var b = Box(p, "Button " + text, new Vector2(x, -66), new Vector2(170, 46), color);
                var button = b.gameObject.AddComponent<Button>(); button.onClick.AddListener(action);
                label = Label(b, text, 19, Vector2.zero, new Vector2(170, 46)); label.fontStyle = FontStyles.Bold;
                return button;
            }
            confirmButton = MakeButton("BỎ QUA", -95, new Color(.25f, .5f, .22f), Confirm, out confirmLabel);
            MakeButton("ĐỂ SAU", 95, new Color(.4f, .28f, .2f), Cancel, out cancelLabel);
            panel = p.gameObject; panel.SetActive(false);
        }
    }
}
