using MineDemo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HunterMainMenuDisplay : MonoBehaviour
    {
        public Button play, settingsButton, quitButton, confirmQuit, cancelQuit, closeQuit;
        public CanvasGroup menu;
        public CanvasGroup sceneFade;
        public GameObject settingsOverlay, quitOverlay;
        public SettingsDisplay settings;
        public WindowMotion menuMotion, settingsMotion, quitMotion;
        public TMP_Text playLabel;
        public Button continueButton;
        public RectTransform continueSlot;
        public TMP_Text continueSummary, continueLabel;
        bool bound, hasSave, explicitLoading;

        public void SetContinueState(bool available, string summary = "")
        {
            hasSave = available;
            if (!continueButton || !continueSlot) return;
            var feedback = continueButton.GetComponent<HunterMenuButtonFocus>();
            if (feedback) feedback.ResetFeedback();
            continueSlot.gameObject.SetActive(available);
            if (continueSummary)
            {
                continueSummary.richText = false;
                continueSummary.text = (summary ?? "").Replace('\n', ' ').Replace('\r', ' ');
                continueSummary.gameObject.SetActive(available && !string.IsNullOrWhiteSpace(summary));
                var label = continueButton.transform.Find("Label") as RectTransform;
                if (label) label.anchoredPosition = new Vector2(label.anchoredPosition.x,
                    continueSummary.gameObject.activeSelf ? 9 : 0);
            }
            PositionButton(play, available ? -25 : 43);
            PositionButton(settingsButton, available ? -102 : -44);
            PositionButton(quitButton, available ? -179 : -131);
            play.targetGraphic.color = available ? new Color32(73, 55, 42, 255) : new Color32(82, 98, 60, 255);
            var buttons = available ? new[] { continueButton, play, settingsButton, quitButton } : new[] { play, settingsButton, quitButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                var nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length];
                nav.selectOnDown = buttons[(i + 1) % buttons.Length];
                buttons[i].navigation = nav;
            }
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (menu.gameObject.activeInHierarchy && !settingsOverlay.activeSelf && !quitOverlay.activeSelf &&
                (!selected || selected == play.gameObject || selected == continueButton.gameObject))
                Select(available ? continueButton : play);
            RefreshBusy();
        }

        static void PositionButton(Button button, float y)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            var shadow = button.transform.parent.Find(button.name + " shadow") as RectTransform;
            if (shadow) shadow.anchoredPosition = new Vector2(shadow.anchoredPosition.x, y - 4);
        }

        public void SetLoading(bool value) { explicitLoading = value; RefreshBusy(); }
        void RefreshBusy()
        {
            bool loading = explicitLoading || !play.interactable;
            settingsButton.interactable = quitButton.interactable = !loading;
            if (continueButton) continueButton.interactable = hasSave && !loading;
            menu.interactable = !loading && !quitOverlay.activeSelf && !(menuMotion && menuMotion.IsRunning);
            playLabel.text = !play.interactable ? "Đang vào game…" : "Chơi mới";
            if (continueLabel) continueLabel.text = explicitLoading ? "Đang tải…" : "Tiếp tục";
        }

        void OnEnable() => Bind();

        public void Bind()
        {
            if (bound || !play || !settings || !settingsButton || !quitButton) return;
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(OpenQuit);
            cancelQuit.onClick.AddListener(CloseQuit);
            closeQuit.onClick.AddListener(CloseQuit);
            foreach (var button in new[] { play, continueButton, settingsButton, quitButton, confirmQuit, cancelQuit, closeQuit })
                if (button && !button.GetComponent<MenuButtonSounds>()) button.gameObject.AddComponent<MenuButtonSounds>();
            settings.CloseRequested += FinishSettingsClose;
            GamePreferences.Changed += RefreshSettings;
            bound = true;
            settingsOverlay.SetActive(false);
            quitOverlay.SetActive(false);
            SetContinueState(hasSave, continueSummary ? continueSummary.text : "");
            Select(hasSave && continueButton ? continueButton : play);
        }

        void OnDisable()
        {
            if (!bound) return;
            settingsButton.onClick.RemoveListener(OpenSettings);
            quitButton.onClick.RemoveListener(OpenQuit);
            cancelQuit.onClick.RemoveListener(CloseQuit);
            closeQuit.onClick.RemoveListener(CloseQuit);
            settings.CloseRequested -= FinishSettingsClose;
            GamePreferences.Changed -= RefreshSettings;
            bound = false;
        }

        void Update()
        {
            RefreshBusy();
            bool loading = explicitLoading || !play.interactable;
            if (loading || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (settingsOverlay.activeSelf)
            {
                if (!settingsMotion.IsClosing) settingsMotion.Hide(FinishSettingsClose);
            }
            else if (quitOverlay.activeSelf) CloseQuit();
        }

        void OpenSettings()
        {
            if (explicitLoading || !play.interactable || settingsOverlay.activeSelf || quitOverlay.activeSelf) return;
            menu.gameObject.SetActive(false);
            settingsOverlay.SetActive(true);
            settings.SelectSection(0);
            RefreshSettings();
            Select(settings.volume);
        }

        void RefreshSettings()
        {
            if (settingsOverlay.activeSelf)
                settings.SetValues(GamePreferences.Volume, GamePreferences.Muted, GamePreferences.Fullscreen,
                    GamePreferences.ShowHubMap, GamePreferences.ReducedMotion);
        }

        void FinishSettingsClose()
        {
            settingsOverlay.SetActive(false);
            menu.gameObject.SetActive(true);
            Select(settingsButton);
        }

        void OpenQuit()
        {
            if (explicitLoading || !play.interactable || settingsOverlay.activeSelf || quitOverlay.activeSelf) return;
            menu.interactable = menu.blocksRaycasts = false;
            quitOverlay.SetActive(true);
            Select(cancelQuit);
        }

        void CloseQuit()
        {
            if (!quitOverlay.activeSelf || quitMotion.IsClosing) return;
            quitMotion.Hide(() =>
            {
                quitOverlay.SetActive(false);
                menu.interactable = menu.blocksRaycasts = true;
                Select(quitButton);
            });
        }

        static void Select(Selectable selectable)
        {
            if (EventSystem.current && selectable) EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }
}
