using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class MineEntryConfirmation : MonoBehaviour
    {
        [SerializeField] private PlayerInputController playerInput;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text equipmentText;
        private ScenePortal pending;
        private GameObject actor, previousSelection;
        private InputAction escape;
        private bool closing;
        public bool IsOpen { get; private set; }
        private void Awake() { panel.SetActive(false); }
        private void OnEnable()
        {
            confirmButton.onClick.AddListener(Confirm); cancelButton.onClick.AddListener(Cancel);
            escape=new InputAction("CancelMineEntry",InputActionType.Button,"<Keyboard>/escape");escape.Enable();
        }
        private void Update() { if (IsOpen && escape.WasPressedThisFrame()) Cancel(); }
        public bool TryShow(ScenePortal portal,GameObject interactor)
        {
            if (IsOpen || closing || portal == null || playerInput == null || playerInput.gameObject != interactor ||
                playerInput.GameplayBlocked || !portal.CanConfirmEntry(interactor)) return false;
            pending=portal; actor=interactor; IsOpen=true; playerInput.SetGameplayBlocked(this,true);
            var game=GameSession.EnsureInstance();var upgrades=game.Upgrades;var bag=game.Inventory;
            if (equipmentText != null) equipmentText.text=$"Cuốc: {(bag.IsEquipped(UpgradeKind.Pickaxe)?"Lv"+upgrades.GetLevel(UpgradeKind.Pickaxe):"chưa trang bị")}   ·   Hành trang {bag.UsedSlots}/{bag.Capacity} ô   ·   Đèn: {(bag.IsEquipped(UpgradeKind.Lamp)?"Lv"+upgrades.GetLevel(UpgradeKind.Lamp):"chưa trang bị")}";
            confirmButton.interactable=cancelButton.interactable=true;
            previousSelection=EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            transform.SetAsLastSibling();panel.SetActive(true); cancelButton.Select(); return true;
        }
        public void Cancel() => Hide(false);
        public void Confirm() => Hide(true);
        private void Hide(bool enter)
        {
            if (!IsOpen || closing) return;
            if (enter && (pending == null || !pending.CanConfirmEntry(actor))) enter=false;
            closing=true; confirmButton.interactable=cancelButton.interactable=false;
            void Done()
            {
                var portal=pending;var interactor=actor;
                if (!enter && portal != null) portal.CancelPending();
                Clear();
                if (enter && portal != null) portal.ConfirmEntry(interactor);
            }
            var motion=panel.GetComponent<PanelMotion>();
            if (motion != null) motion.Hide(Done); else Done();
        }
        private void Clear()
        {
            pending=null;actor=null;IsOpen=false;closing=false;panel.SetActive(false);
            if (playerInput != null) playerInput.SetGameplayBlocked(this,false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
            previousSelection=null;
        }
        private void OnDisable()
        {
            confirmButton.onClick.RemoveListener(Confirm);cancelButton.onClick.RemoveListener(Cancel);
            escape?.Disable();escape?.Dispose();escape=null;
            if (pending != null) pending.CancelPending();
            Clear();
        }
    }
}

