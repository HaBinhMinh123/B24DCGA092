using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private InputActionReference interactAction;

        private InputAction runtimeMoveAction;
        private InputAction runtimeJumpAction;
        private InputAction runtimeInteractAction;
        private InputAction runtimeDashAction;
        private PlayerStamina stamina;
        public bool GameplayBlocked { get; private set; }
        public bool DashEnabled { get; set; } = true;
        public static bool ActionsHeld { get; set; }
        public System.Action JumpOverride { get; set; }
        private readonly HashSet<Object> gameplayLocks = new HashSet<Object>();
        private Rigidbody2D body;

        public void SetGameplayBlocked(Object owner, bool blocked)
        {
            if (owner == null) return;
            bool changed = blocked ? gameplayLocks.Add(owner) : gameplayLocks.Remove(owner);
            if (!changed) return;
            bool wasBlocked = GameplayBlocked;
            GameplayBlocked = gameplayLocks.Count > 0;
            if (!GameplayBlocked || wasBlocked) return;
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement != null) movement.ClearInput();
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = movement != null && movement.TopDownMode
                ? Vector2.zero : new Vector2(0, body.linearVelocity.y);
        }

        private void Reset()
        {
            movement = GetComponent<PlayerMovement>();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (movement == null)
            {
                movement = GetComponent<PlayerMovement>();
            }
            stamina = GetComponent<PlayerStamina>();
            if (stamina == null) stamina = gameObject.AddComponent<PlayerStamina>();
            if (GetComponent<PlayerHeldItem>() == null) gameObject.AddComponent<PlayerHeldItem>();
            if (GetComponent<GearBonus>() == null) gameObject.AddComponent<GearBonus>();
            if (GetComponent<PlayerSprint>() == null) gameObject.AddComponent<PlayerSprint>();
        }

        private void OnEnable()
        {
            if (movement == null || moveAction == null || moveAction.action == null ||
                jumpAction == null || jumpAction.action == null)
            {
                Debug.LogError("Assign Movement, Move Action and Jump Action on PlayerInputController.", this);
                enabled = false;
                return;
            }

            runtimeMoveAction = moveAction.action.Clone();
            runtimeJumpAction = jumpAction.action.Clone();
            runtimeMoveAction.Enable();
            runtimeJumpAction.Enable();
            if (interaction != null && interactAction != null && interactAction.action != null)
            {
                runtimeInteractAction = interactAction.action.Clone();
                runtimeInteractAction.ApplyBindingOverride(new InputBinding { path = "<Keyboard>/e", overridePath = "<Keyboard>/f" });
                runtimeInteractAction.Enable();
            }
            runtimeDashAction = new InputAction("Dash", InputActionType.Button);
            runtimeDashAction.AddBinding("<Keyboard>/leftShift");
            runtimeDashAction.AddBinding("<Gamepad>/buttonEast");
            runtimeDashAction.Enable();
        }

        private void Update()
        {
            if (GameplayBlocked)
            {
                movement.ClearInput();
                return;
            }
            Vector2 input = runtimeMoveAction.ReadValue<Vector2>();
            if (movement.TopDownMode) movement.SetMoveInput(input);
            else movement.SetMoveInput(input.x);

            if (runtimeJumpAction.WasPressedThisFrame() && JumpOverride != null) JumpOverride();
            if (runtimeInteractAction != null && runtimeInteractAction.WasPressedThisFrame() && interaction != null && !ActionsHeld)
            {
                interaction.TryInteract();
            }
            if (DashEnabled && runtimeDashAction != null && runtimeDashAction.WasPressedThisFrame() && stamina != null)
                stamina.TryDash();
            var keys = Keyboard.current; var game = MineDemo.Progression.GameSession.Instance;
            if (keys != null && game != null && !ActionsHeld)
            {
                if (keys.qKey.wasPressedThisFrame) game.Inventory.CycleHand(-1);
                if (keys.eKey.wasPressedThisFrame) game.Inventory.CycleHand(1);
                for (int i = 0; i < MineDemo.Progression.CarriedInventory.BackpackSlot; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame) game.Inventory.SelectHand(game.Inventory.HeldSlot == i ? -1 : i);
            }
        }

        private void OnDisable()
        {
            runtimeMoveAction?.Disable();
            runtimeJumpAction?.Disable();
            runtimeInteractAction?.Disable();
            runtimeDashAction?.Disable();
            runtimeDashAction?.Dispose();
            runtimeDashAction = null;
            runtimeMoveAction?.Dispose();
            runtimeJumpAction?.Dispose();
            runtimeInteractAction?.Dispose();
            runtimeMoveAction = null;
            runtimeJumpAction = null;
            runtimeInteractAction = null;

            if (movement != null)
            {
                movement.ClearInput();
            }
        }
    }
}
