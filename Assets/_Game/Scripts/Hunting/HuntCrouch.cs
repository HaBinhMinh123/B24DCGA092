using MineDemo.Player;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class HuntCrouch : MonoBehaviour
    {
        [SerializeField] private PlayerInputController input;
        [SerializeField] private Transform visual;
        [Tooltip("Share of the animals' detection range removed while crouching.")]
        [SerializeField, Range(0, 1)] private float alertReduction = .25f;
        [SerializeField, Range(.3f, 1)] private float crouchHeight = .72f;
        [Tooltip("Walking speed while crouching (share of normal).")]
        [SerializeField, Range(0, 1)] private float crouchSpeed = .25f;
        private PlayerMovement movement;
        private Vector3 lastWritten;
        private float lastFactor = 1;

        public static HuntCrouch Active { get; private set; }
        public bool Crouching { get; private set; }
        public float AlertMultiplier => Crouching ? 1 - alertReduction : 1;
        public static float Alertness => Active != null ? Active.AlertMultiplier : 1;

        private void OnEnable()
        {
            Active = this;
            if (input != null) input.JumpOverride = Toggle;
        }

        private void OnDisable()
        {
            if (input != null && input.JumpOverride == (System.Action)Toggle) input.JumpOverride = null;
            if (Active == this) Active = null;
            SetCrouching(false);
            Unsquash();
        }

        public void Toggle() => SetCrouching(!Crouching);
        public void SetCrouching(bool crouch)
        {
            Crouching = crouch;
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement != null) movement.SetSpeedFactor(this, crouch ? crouchSpeed : 1);
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            var scale = visual.localScale;
            if (scale == lastWritten) scale.y /= lastFactor;
            lastFactor = Crouching ? crouchHeight : 1;
            lastWritten = new Vector3(scale.x, scale.y * lastFactor, scale.z);
            visual.localScale = lastWritten;
        }

        private void Unsquash()
        {
            if (visual != null && visual.localScale == lastWritten) visual.localScale = new Vector3(lastWritten.x, lastWritten.y / lastFactor, lastWritten.z);
            lastFactor = 1; lastWritten = Vector3.zero;
        }
    }
}
