using MineDemo.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public abstract class ShopPanelUI : MonoBehaviour
    {
        [SerializeField] protected PlayerInputController playerInput;
        [SerializeField] protected GameObject panel;
        [SerializeField] private Button closeButton;
        protected Button CloseButton { set => closeButton = value; }
        public Button CloseButtonView => closeButton;
        [SerializeField] private string closeBinding = "<Keyboard>/escape";
        [SerializeField] private bool animateClose;
        private bool closing;
        private InputAction closeAction;
        public bool IsOpen { get; private set; }
        public PlayerInputController PlayerInput => playerInput;
        protected virtual void Awake() { if (panel != null) panel.SetActive(false); }
        protected virtual void OnEnable()
        {
            if (playerInput == null || panel == null || closeButton == null)
            {
                Debug.LogError("Assign Player Input, Panel and Close Button on Shop UI.", this);
                enabled = false; return;
            }
            panel.SetActive(false); IsOpen = closing = false;
            closeAction = new InputAction("CloseShopPanel", InputActionType.Button, closeBinding);
            closeAction.Enable(); closeButton.onClick.AddListener(Close);
        }
        private void Update() { if (IsOpen && closeAction != null && closeAction.WasPressedThisFrame()) Close(); }
        protected virtual bool CanOpen => true;
        public bool TryOpen()
        {
            if (!isActiveAndEnabled || closing || playerInput == null || panel == null || !CanOpen) return false;
            if (IsOpen) return true;
            if (playerInput.GameplayBlocked) return false;
            IsOpen = true; playerInput.SetGameplayBlocked(this, true); panel.SetActive(true); Refresh();
            return true;
        }
        public void Close()
        {
            if(closing)return;
            if (IsOpen)
            {
                OnClosing();
                var wood=panel != null ? panel.GetComponent<MineDemo.VFX.WindowMotion>() : null;
                if(wood!=null&&isActiveAndEnabled&&panel.activeInHierarchy){closing=true;wood.Hide(FinishClose);return;}
                var motion=panel != null ? panel.GetComponent<PanelMotion>() : null;
                if(animateClose&&motion!=null&&isActiveAndEnabled&&panel.activeInHierarchy)
                {closing=true;motion.Hide(FinishClose);return;}
            }
            FinishClose();
        }
        private void FinishClose()
        {
            IsOpen = false;
            closing=false;
            if (panel != null) panel.SetActive(false);
            if (playerInput != null) playerInput.SetGameplayBlocked(this, false);
        }
        protected void CloseImmediately() { if (IsOpen && !closing) OnClosing(); FinishClose(); }
        protected virtual void OnClosing() { }
        protected abstract void Refresh();
        protected virtual void OnDisable()
        {
            if(IsOpen&&!closing)OnClosing();
            FinishClose();
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            closeAction?.Disable(); closeAction?.Dispose(); closeAction = null;
        }
    }
}
