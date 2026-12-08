using System.Collections;
using MineDemo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private SceneFlowDefinition sceneFlow;
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject quitConfirmationPanel;
        [SerializeField] private Button confirmQuitButton;
        [SerializeField] private Button cancelQuitButton;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private CanvasGroup sceneFade;
        private bool loading;
        private bool closingSettings;
        private void OnEnable()
        {
            playButton.onClick.AddListener(Play);
            quitButton.onClick.AddListener(OpenQuitConfirmation);
            if (confirmQuitButton != null) confirmQuitButton.onClick.AddListener(Quit);
            if (cancelQuitButton != null) cancelQuitButton.onClick.AddListener(CloseQuitConfirmation);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (sceneFade != null) { sceneFade.alpha = 0f; sceneFade.blocksRaycasts = false; }
            CloseQuitConfirmation();
        }
        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play);
            quitButton.onClick.RemoveListener(OpenQuitConfirmation);
            if (confirmQuitButton != null) confirmQuitButton.onClick.RemoveListener(Quit);
            if (cancelQuitButton != null) cancelQuitButton.onClick.RemoveListener(CloseQuitConfirmation);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(CloseSettings);
        }
        private void Update()
        {
            if (loading || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
            else if (quitConfirmationPanel != null && quitConfirmationPanel.activeSelf) CloseQuitConfirmation();
        }
        private void OpenQuitConfirmation()
        {
            if (!loading && quitConfirmationPanel != null)
            {
                quitConfirmationPanel.SetActive(true);
                if (mainMenuPanel != null) mainMenuPanel.GetComponent<CanvasGroup>().interactable = false;
            }
            else if (!loading) Quit();
        }
        private void CloseQuitConfirmation()
        {
            if (quitConfirmationPanel == null) return;
            if (!quitConfirmationPanel.activeSelf) return;
            var motion = quitConfirmationPanel.GetComponent<PanelMotion>();
            if (motion != null) motion.Hide(() => FinishCloseQuit());
            else FinishCloseQuit();
        }
        private void FinishCloseQuit()
        {
            if (quitConfirmationPanel != null) quitConfirmationPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.GetComponent<CanvasGroup>().interactable = true;
        }
        private void OpenSettings()
        {
            if (loading || closingSettings || settingsPanel == null) return;
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            settingsPanel.SetActive(true);
        }
        private void CloseSettings()
        {
            if (closingSettings || settingsPanel == null || !settingsPanel.activeSelf) return;
            closingSettings = true;
            var motion = settingsPanel.GetComponent<PanelMotion>();
            if (motion != null) motion.Hide(FinishCloseSettings);
            else FinishCloseSettings();
        }
        private void FinishCloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            closingSettings = false;
        }
        private bool newGameConfirmed;
        public bool AskingNewGame => ConfirmWindow.IsOpen;
        private void Play()
        {
            if (loading || sceneFlow == null) return;
            if (!newGameConfirmed && MineDemo.Progression.SaveGame.TryRead(out var save))
            {
                if (ConfirmWindow.IsOpen) return;
                ConfirmWindow.Show(playButton.GetComponentInParent<Canvas>().rootCanvas.transform, "CHƠI MỚI", "Bắt đầu một chuyến đi mới",
                    "BẢN LƯU: NGÀY " + save.day,
                    "Bắt đầu lại từ đầu?\nBản lưu cũ: " + MineDemo.Progression.SaveGame.Summary(save) + ".",
                    "Bản lưu cũ sẽ bị xóa và không lấy lại được.",
                    "Chơi mới", "Quay lại / ESC",
                    () => { MineDemo.Progression.SaveGame.Delete(); newGameConfirmed = true; Play(); });
                return;
            }
            loading = true;
            playButton.interactable = quitButton.interactable = false;
            StartCoroutine(PlayTransition());
        }
        private IEnumerator PlayTransition()
        {
            if (sceneFade != null && !PanelMotion.ReduceMotion)
            {
                sceneFade.blocksRaycasts = true;
                float elapsed = 0f;
                while (elapsed < 0.28f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    sceneFade.alpha = Mathf.Clamp01(elapsed / 0.28f);
                    yield return null;
                }
                sceneFade.alpha = 1f;
            }
            MineDemo.Progression.GameSession.EnsureInstance().RequestIslandTutorial();
            if (!SceneTransition.TryEnterHub(sceneFlow, HubEntryMode.Default))
            {
                loading = false;
                playButton.interactable = quitButton.interactable = true;
                if (sceneFade != null) { sceneFade.alpha = 0f; sceneFade.blocksRaycasts = false; }
            }
        }
        private void Quit()
        {
#if UNITY_EDITOR
            Debug.Log("Quit Game");
#else
            Application.Quit();
#endif
        }
    }
}
