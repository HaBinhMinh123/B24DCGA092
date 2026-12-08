using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class HunterMove8Display : MonoBehaviour
    {
        public enum Pose { Idle, Walk, Run, Sneak, BowHeld, BowWalk, BowRun, SwordHeld, SwordWalk, SwordRun, BowCrouchIdle, BowSneak, Dash, BowDash, SwordDash }
        public Animator animator;
        int direction;
        Pose pose;
        bool initialized;
        public string CurrentDirection => HunterBow8Display.Directions[direction];
        public Pose CurrentPose => pose;

        void OnEnable() { initialized = false; }
        void OnDisable() { initialized = false; }
        static bool Valid(Vector2 value) => !float.IsNaN(value.x) && !float.IsNaN(value.y) &&
            !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && value.sqrMagnitude > .0001f;

        public bool SetMovement(Pose next, Vector2 facing)
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController || (int)next < 0 || (int)next > (int)Pose.SwordDash) return false;
            int wanted = direction;
            if (Valid(facing))
            {
                float angle = -direction * 45 * Mathf.Deg2Rad;
                var current = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                if (!initialized || Vector2.Dot(current, facing.normalized) < Mathf.Cos(26.5f * Mathf.Deg2Rad))
                    wanted = HunterBow8Display.DirectionIndex(facing);
            }
            string state = next + "_" + HunterBow8Display.Directions[wanted];
            if (!animator.HasState(0, Animator.StringToHash(state))) return false;
            if (initialized && pose == next && direction == wanted) return true;
            float at = initialized && pose == next ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0;
            bool dash = next == Pose.Dash || next == Pose.BowDash || next == Pose.SwordDash;
            float phase = dash ? Mathf.Clamp01(at) : Mathf.Repeat(at, 1);
            pose = next; direction = wanted; initialized = true;
            animator.speed = 1;
            animator.Play(state, 0, phase);
            return true;
        }

        public bool PlayDash(Vector2 facing, Pose kind = Pose.Dash)
        {
            if (kind != Pose.Dash && kind != Pose.BowDash && kind != Pose.SwordDash) return false;
            initialized = false;
            return SetMovement(kind, facing);
        }
    }
}
