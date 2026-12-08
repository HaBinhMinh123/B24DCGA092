using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerStamina : MonoBehaviour
    {
        public enum Action { Dash, Shoot, Swing, Harvest, Butcher }

        [Header("Energy cost per action")]
        [SerializeField, Min(0)] private float dashCost = 6;
        [SerializeField, Min(0)] private float shootCost = 2;
        [SerializeField, Min(0)] private float swingCost = 2;
        [SerializeField, Min(0)] private float harvestCost = 4;
        [SerializeField, Min(0)] private float butcherCost = 6;
        [Header("Overweight")]
        [SerializeField, Range(0, 1)] private float overweightSpeed = .2f;
        [SerializeField, Min(0)] private float overweightDrainPerSecond = 1;
        [Header("Exhausted (energy 0): walk slowly, no actions until sleep")]
        [SerializeField, Range(0, 1)] private float exhaustedSpeed = .6f;
        private PlayerMovement movement;
        private PlayerInputController input;

        public float DashCost => dashCost;
        public bool Exhausted => GameSession.Instance != null && GameSession.Instance.Character != null && GameSession.Instance.Character.Stamina <= 0;
        public bool Overweight { get; private set; }
        public bool EnergyCounts { get; private set; }
        public float RefusedAt { get; private set; } = -10;

        public static PlayerStamina Current { get; private set; }

        private void Awake() { movement = GetComponent<PlayerMovement>(); input = GetComponent<PlayerInputController>(); }
        private void OnEnable() => Current = this;
        private void Start() => EnergyCounts = FindAnyObjectByType<MineDemo.Hunting.HuntExhaustion>(FindObjectsInactive.Include) != null;

        public float Cost(Action action) => action switch
        {
            Action.Dash => dashCost, Action.Shoot => shootCost, Action.Swing => swingCost, Action.Harvest => harvestCost, _ => butcherCost,
        };

        private void Update()
        {
            var game = GameSession.Instance;
            if (game == null || game.Character == null || movement == null) return;
            var c = game.Character;
            Overweight = game.Inventory.Overweight;
            if (EnergyCounts && Overweight && c.Stamina > 0) c.SetStamina(c.Stamina - overweightDrainPerSecond * Time.deltaTime);
            movement.SetSpeedFactor(this, (Overweight ? overweightSpeed : 1) * (EnergyCounts && Exhausted ? exhaustedSpeed : 1));
        }

        public static bool TrySpend(Action action)
        {
            var game = GameSession.Instance;
            if (game == null || game.Character == null) return true;
            if (Current != null && !Current.EnergyCounts) return true;
            float cost = Current != null ? Current.Cost(action) : 0;
            if (cost <= 0) return true;
            if (game.Character.Stamina < cost) { if (Current != null) Current.RefusedAt = Time.time; return false; }
            game.Character.SetStamina(game.Character.Stamina - cost);
            return true;
        }

        public static bool CanAfford(Action action)
        {
            var game = GameSession.Instance;
            return game == null || game.Character == null || Current == null || !Current.EnergyCounts || game.Character.Stamina >= Current.Cost(action);
        }

        public bool TryDash()
        {
            if (input != null && input.GameplayBlocked || movement == null || !movement.CanDash) return false;
            if (!TrySpend(Action.Dash)) return false;
            movement.TryDash();
            return true;
        }

        public void RestoreFully()
        {
            var c = GameSession.Instance?.Character;
            if (c != null) c.SetStamina(c.MaxStamina);
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (movement != null) movement.SetSpeedFactor(this, 1);
        }
    }
}
