using MineDemo.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using MineDemo.VFX;
namespace MineDemo.UI
{
    public sealed class GameplaySettingsMenu : MonoBehaviour
    {
        public PlayerInputController input;
        public GameObject panel;
        public Button openButton, closeButton;
        private bool wasBlocked, open, closing;
        public bool IsOpen => open;
        private float previousScale=1;
        private SettingsDisplay styled;
        public bool UsesStyledSettings => styled != null;
        public GameObject Panel => panel;
        public static float SettingsScale, SettingsFit;
        private void Awake()
        {
            panel.SetActive(false);
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.settings : null;
            if (prefab == null) return;
            var view = Instantiate(prefab, panel.transform.parent, false);
            view.name = "Woodland Settings"; view.transform.SetAsLastSibling();
            styled = view.GetComponentInChildren<SettingsDisplay>(true);
            view.AddComponent<SettingsMenu>();
            styled.CloseRequested += FinishClose;
            AddMainMenuButton();
            view.SetActive(false);
            panel = view;
        }
        public const string MainMenuScene = "Assets/Scenes/MainMenuScene.unity";
        private Button mainMenu;
        public Button MainMenuButton => mainMenu;
        public bool LeavingToMenu { get; private set; }
        private void AddMainMenuButton()
        {
            if (styled == null || styled.close == null) return;
            var go = Instantiate(styled.close.gameObject, styled.close.transform.parent, false);
            go.name = "Main Menu";
            var rt = (RectTransform)go.transform; var closeRt = (RectTransform)styled.close.transform;
            rt.anchoredPosition = closeRt.anchoredPosition - new Vector2(closeRt.sizeDelta.x + 14, 0);
            mainMenu = go.GetComponent<Button>();
            var label = go.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null) label.text = "Menu chính";
            mainMenu.onClick.AddListener(RequestMainMenu);
            var footer = styled.transform.Find("Footer")?.GetComponent<TMPro.TMP_Text>();
            if (footer != null)
            {
                var f = footer.rectTransform; float right = rt.anchoredPosition.x - rt.sizeDelta.x * .5f - 10, left = f.anchoredPosition.x - f.sizeDelta.x * .5f;
                f.sizeDelta = new Vector2(right - left, f.sizeDelta.y); f.anchoredPosition = new Vector2((left + right) * .5f, f.anchoredPosition.y);
                footer.enableAutoSizing = true; footer.fontSizeMin = 10; footer.fontSizeMax = Mathf.Max(footer.fontSize, 15);
            }
        }

        public void RequestMainMenu()
        {
            if (!open || LeavingToMenu || ConfirmWindow.IsOpen) return;
            bool saved = MineDemo.Progression.SaveGame.TryRead(out var data);
            ConfirmWindow.Show(panel.transform.parent, "VỀ MENU CHÍNH", "Rời chuyến đi hiện tại",
                saved ? "BẢN LƯU: NGÀY " + data.day : "CHƯA CÓ BẢN LƯU",
                "Trở về menu chính?\nGame tự lưu sau chuyến săn, khi đóng nhà hàng và khi ngủ.",
                "Tiến trình từ lần lưu gần nhất sẽ mất.",
                "Về menu chính", "Ở lại / ESC", LeaveToMenu);
        }

        private void LeaveToMenu()
        {
            if (LeavingToMenu) return;
            LeavingToMenu = true;
            Time.timeScale = 1;
            if (!MineDemo.World.SceneTransition.TryLoad(MainMenuScene, ok => { if (ok) MineDemo.Progression.GameSession.StartOver(); }))
            { LeavingToMenu = false; Time.timeScale = 0; }
        }

        private void OnEnable(){openButton.onClick.AddListener(Open);closeButton.onClick.AddListener(Close);}
        private bool grown;
        private void GrowOnce()
        {
            if (grown || styled == null) return;
            grown = true;
            Canvas.ForceUpdateCanvases();
            WindowFit.Grow((RectTransform)styled.transform, 1.85f);
            foreach (var m in panel.GetComponentsInChildren<MineDemo.VFX.WindowMotion>(true)) m.RefreshLayout();
            SettingsScale = styled.transform.localScale.x; SettingsFit = WindowFit.Fit((RectTransform)styled.transform);
        }

        public void Open()
        {
            if(open||closing||input==null||input.GameplayBlocked||MineDemo.World.SceneTransition.IsLoading)return;
            GrowOnce();
            previousScale=Time.timeScale;open=true;input.SetGameplayBlocked(this,true);Time.timeScale=0;panel.SetActive(true);
            if(styled!=null)styled.close.Select();else closeButton.Select();
        }
        public void Close()
        {
            if(!open||closing)return;
            closing=true;
            if(styled!=null){WindowMotion.CloseView(panel,FinishClose);return;}
            var motion=panel.GetComponent<PanelMotion>();
            if(motion!=null)motion.Hide(FinishClose);else FinishClose();
        }
        private void FinishClose()
        {
            if(!open)return;
            if(panel!=null)panel.SetActive(false);Time.timeScale=LeavingToMenu?1:previousScale;
            if(input!=null)input.SetGameplayBlocked(this,false);
            open=closing=false;
        }
        private void Update()
        {
            if(LeavingToMenu||ConfirmWindow.IsOpen)return;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {if(open)Close();else if(!wasBlocked&&input!=null&&!input.GameplayBlocked)Open();}
            openButton.interactable=open||input!=null&&!input.GameplayBlocked;
        }
        private void LateUpdate(){wasBlocked=input!=null&&input.GameplayBlocked;}
        private void OnDisable()
        {
            if(open)FinishClose();if(openButton!=null)openButton.onClick.RemoveListener(Open);
        }
    }
}
