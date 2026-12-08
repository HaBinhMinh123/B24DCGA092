using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-100)]
    public sealed class HunterUnarmedScene : MonoBehaviour
    {
        public RuntimeAnimatorController unarmed;
        private PlayerHeldItem held;

        public bool Active => unarmed != null;

        private void Awake()
        {
            if (unarmed == null) return;
            var driver = GetComponent<HunterCharacterAnimator>();
            if (driver != null && driver.animator != null) driver.animator.runtimeAnimatorController = unarmed;
            var pose = GetComponent<HunterEquipmentPose>();
            if (pose != null)
            {
                pose.enabled = false;
                if (pose.pose != null) pose.pose.enabled = false;
                if (pose.crouchPose != null) pose.crouchPose.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (unarmed == null) return;
            if (held == null && !TryGetComponent(out held)) return;
            held.HiddenByScene = true;
        }
    }
}
