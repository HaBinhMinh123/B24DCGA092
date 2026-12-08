using System.Collections;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class HomeBed : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubTimeOfDay clock;
        [SerializeField, Min(.1f)] private float fadeSeconds = .7f;
        [SerializeField, Min(0)] private float darkSeconds = .6f;
        private Image fade;
        private TextMeshProUGUI caption;
        public bool Sleeping { get; private set; }
        public int LastWakeDay { get; private set; }

        private float DayLength => clock != null ? Mathf.Max(30, clock.DayDurationSeconds) : 600;
        private float StartHour => clock != null ? clock.StartingHour : 8;
        public int Day
        {
            get
            {
                var game = GameSession.Instance;
                double hours = StartHour + (game != null ? game.HubElapsedSeconds : 0) / DayLength * 24;
                return Mathf.Max(1, (int)System.Math.Floor(hours / 24) + 1);
            }
        }

        public string InteractionPrompt => Sleeping ? null : $"[F] Ngủ · sang ngày {Day + 1}";

        public void Interact(GameObject interactor) { if (!Sleeping && !ConfirmOpen && (SleepGate == null || SleepGate())) AskToSleep(interactor != null ? interactor.GetComponent<PlayerInputController>() : null); }

        public static System.Func<bool> SleepGate;

        private GameObject confirm;
        private TextMeshProUGUI confirmText;
        private PlayerInputController asking;
        private MineDemo.VFX.SleepConfirmationDisplay styledConfirm;
        private bool answered;
        public bool UsesStyledConfirm => styledConfirm != null;
        public bool ConfirmOpen => confirm != null && confirm.activeSelf && !answered;

        public void AskToSleep(PlayerInputController input)
        {
            BuildFade();
            asking = input;
            if (input != null) input.SetGameplayBlocked(this, true);
            answered = false;
            if (styledConfirm != null) styledConfirm.SetWakeDay(Day + 1);
            else confirmText.text = $"Đi ngủ bây giờ?\nBạn sẽ thức dậy vào sáng <b>ngày {Day + 1}</b>, máu và thể lực hồi đầy.";
            confirm.SetActive(true);
        }

        public void ConfirmSleep() { if (!ConfirmOpen) return; answered = true; HideConfirm(); StartCoroutine(Sleep(asking)); }
        public void CancelSleep() { if (!ConfirmOpen) return; answered = true; HideConfirm(); if (asking != null) asking.SetGameplayBlocked(this, false); asking = null; }
        private void HideConfirm()
        {
            if (styledConfirm != null) MineDemo.VFX.WindowMotion.CloseView(confirm, () => confirm.SetActive(false));
            else confirm.SetActive(false);
        }

        [Tooltip("new-day card (Visual_NewDayTransition): calendar roll from the old day to the new one.")]
        [SerializeField] private GameObject newDayPrefab;
        private MineDemo.VFX.NewDayTransition newDay;
        public bool PlayedNewDayCard { get; private set; }
        public string NewDayShown => newDay != null ? newDay.newWeekday.text + " " + newDay.newDate.text : null;

        static int DateOf(int day) => (day - 1) % 30 + 1;
        static int MonthOf(int day) => (day - 1) / 30 + 1;

        public IEnumerator Sleep(PlayerInputController input)
        {
            Sleeping = true;
            if (input != null) input.SetGameplayBlocked(this, true);
            int wake = Day + 1;
            if (newDayPrefab != null)
            {
                if (newDay == null) { newDay = Instantiate(newDayPrefab, transform).GetComponentInChildren<MineDemo.VFX.NewDayTransition>(true); newDay.gameObject.SetActive(true); }
                bool covered = false, done = false;
                void OnCovered() { covered = true; WakeUp(wake); }
                void OnDone() => done = true;
                newDay.Covered += OnCovered; newDay.Completed += OnDone;
                int from = wake - 1;
                newDay.PlayCalendar(MineDemo.UI.HudController.Weekday(from), DateOf(from), MonthOf(from), MineDemo.UI.HudController.Weekday(wake), DateOf(wake), MonthOf(wake));
                PlayedNewDayCard = true;
                for (float t = 0; !done && t < MineDemo.VFX.NewDayTransition.Duration + 2; t += Time.unscaledDeltaTime) yield return null;
                newDay.Covered -= OnCovered; newDay.Completed -= OnDone;
                if (!covered) WakeUp(wake);
                if (!done) newDay.Cancel();
                if (input != null) input.SetGameplayBlocked(this, false);
                Sleeping = false;
                yield break;
            }
            BuildFade();
            caption.text = "";
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, t / fadeSeconds); yield return null; }
            fade.color = Color.black;
            WakeUp(wake);
            caption.text = $"NGÀY {wake:00}\nChào buổi sáng!";
            yield return new WaitForSecondsRealtime(darkSeconds + .6f);
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, 1 - t / fadeSeconds); caption.alpha = 1 - t / fadeSeconds; yield return null; }
            fade.color = Color.clear; caption.text = ""; caption.alpha = 1;
            if (input != null) input.SetGameplayBlocked(this, false);
            Sleeping = false;
        }

        public void WakeUp(int day)
        {
            var game = GameSession.EnsureInstance();
            game.SetHubTimeForTesting((day - 1) * (double)DayLength);
            game.Character.SetHealth(game.Character.MaxHealth);
            game.Character.SetStamina(game.Character.MaxStamina);
            game.MarkSlept();
            LastWakeDay = day;
            if (game.TutorialActive)
            {
                game.TutorialMorningGreeting = true;
                game.TutorialFinishedFully = game.TutorialStep >= GameSession.IslandLesson.Sleep;
                game.TutorialStep = GameSession.IslandLesson.Complete;
            }
            SaveGame.Save();
        }

        private void BuildFade()
        {
            if (fade != null) return;
            var canvasGo = new GameObject("Sleep Fade", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720);
            var image = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            image.SetParent(canvasGo.transform, false); image.anchorMin = Vector2.zero; image.anchorMax = Vector2.one; image.offsetMin = image.offsetMax = Vector2.zero;
            fade = image.GetComponent<Image>(); fade.color = Color.clear; fade.raycastTarget = false;
            var text = new GameObject("Caption", typeof(RectTransform)).GetComponent<RectTransform>();
            text.SetParent(canvasGo.transform, false); text.anchorMin = text.anchorMax = new Vector2(.5f, .5f); text.sizeDelta = new Vector2(600, 140);
            caption = text.gameObject.AddComponent<TextMeshProUGUI>();
            var font = FindAnyObjectByType<MineDemo.UI.CharacterHud>(FindObjectsInactive.Include)?.GetComponentInChildren<TMP_Text>(true)?.font;
            if (font != null) caption.font = font;
            caption.fontSize = 40; caption.alignment = TextAlignmentOptions.Center; caption.color = new Color(1, .9f, .7f); caption.raycastTarget = false;
            BuildConfirm(canvasGo.transform, font);
        }

        private void BuildConfirm(Transform canvas, TMP_FontAsset font)
        {
            var styled = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.sleepConfirmation : null;
            if (styled != null)
            {
                confirm = Instantiate(styled, canvas, false);
                confirm.name = "Sleep Confirm";
                styledConfirm = confirm.GetComponentInChildren<MineDemo.VFX.SleepConfirmationDisplay>(true);
                MineDemo.UI.ButtonOrder.ConfirmRight(styledConfirm.sleep, styledConfirm.later);
                styledConfirm.SleepRequested += () => { confirm.SetActive(false); if (answered) return; answered = true; StartCoroutine(Sleep(asking)); };
                styledConfirm.CancelRequested += () => { confirm.SetActive(false); if (answered) return; answered = true; if (asking != null) asking.SetGameplayBlocked(this, false); asking = null; };
                confirm.SetActive(false);
                return;
            }
            RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
            {
                var rt = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform; rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size; rt.GetComponent<Image>().color = color;
                return rt;
            }
            TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 box)
            {
                var rt = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform; rt.SetParent(parent, false); rt.sizeDelta = box;
                var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
                t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1, .93f, .8f); t.raycastTarget = false;
                return t;
            }
            var panel = Box(canvas, "Sleep Confirm", new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(460, 230), new Color(.17f, .11f, .08f, .97f));
            var outline = panel.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.78f, .58f, .3f); outline.effectDistance = new Vector2(2, -2);
            var head = Label(panel, "ĐI NGỦ", 28, new Vector2(420, 40)); head.fontStyle = FontStyles.Bold; head.color = new Color(1, .84f, .35f);
            head.rectTransform.anchoredPosition = new Vector2(0, 78);
            confirmText = Label(panel, "", 18, new Vector2(410, 70)); confirmText.rectTransform.anchoredPosition = new Vector2(0, 18);
            void MakeButton(string text, float x, Color color, UnityEngine.Events.UnityAction action)
            {
                var b = Box(panel, "Button " + text, new Vector2(.5f, .5f), new Vector2(x, -66), new Vector2(170, 46), color);
                b.gameObject.AddComponent<Button>().onClick.AddListener(action);
                var t = Label(b, text, 19, new Vector2(170, 46)); t.fontStyle = FontStyles.Bold;
            }
            MakeButton("NGỦ", 95, new Color(.25f, .5f, .22f), ConfirmSleep);
            MakeButton("ĐỂ SAU", -95, new Color(.4f, .28f, .2f), CancelSleep);
            confirm = panel.gameObject;
            confirm.SetActive(false);
        }

        private void Update()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (ConfirmOpen && keys != null && keys.escapeKey.wasPressedThisFrame) CancelSleep();
        }
    }
}
