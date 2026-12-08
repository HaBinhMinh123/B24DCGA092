using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class GearBonus : MonoBehaviour
    {
        private PlayerMovement movement;
        private float applied = -1;

        public float SpeedBonus => applied < 0 ? 0 : applied;

        private void Awake() => movement = GetComponent<PlayerMovement>();

        private void Update()
        {
            var game = GameSession.Instance;
            if (movement == null || game == null) return;
            float bonus = GearStats.SpeedBonus(game.Inventory);
            if (Mathf.Approximately(bonus, applied)) return;
            applied = bonus;
            movement.SetSpeedFactor(this, 1 + bonus);
        }

        private void OnDisable() { if (movement != null) movement.SetSpeedFactor(this, 1); applied = -1; }
    }
}
