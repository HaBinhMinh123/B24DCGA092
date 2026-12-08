using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class BlacksmithVisualDisplay : MonoBehaviour
    {
        public enum Pose { Idle, Walk, Forge, SitDown, Sit, StandUp }
        public enum Direction { Down, Left, Right, Up }
        public Direction Facing { get; private set; } = Direction.Down;
        public Pose CurrentPose { get; private set; } = Pose.Idle;
        public event Action HammerImpact;
        public event Action Footstep;
        public event Action ActionEnd;
        Animator animator;
        bool initialized;

        void OnEnable() { initialized = false; }
        void OnDisable() { initialized = false; }

        public void SetPose(Pose pose, Vector2 facing, bool restart = false)
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController || (int)pose < 0 || (int)pose > (int)Pose.StandUp) return;
            if (!float.IsFinite(facing.x) || !float.IsFinite(facing.y)) facing = Vector2.zero;
            var direction = Facing;
            if (facing.sqrMagnitude > .0001f)
                direction = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                    ? (facing.x < 0 ? Direction.Left : Direction.Right)
                    : (facing.y < 0 ? Direction.Down : Direction.Up);
            if (initialized && !restart && pose == CurrentPose && direction == Facing) return;
            int hash = Animator.StringToHash(pose + "_" + direction);
            if (!animator.HasState(0, hash)) return;
            float phase = 0;
            if (initialized && !restart && pose == CurrentPose)
            {
                float time = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                phase = pose == Pose.SitDown || pose == Pose.StandUp ? Mathf.Clamp01(time) : Mathf.Repeat(time, 1);
            }
            animator.Play(hash, 0, phase);
            Facing = direction; CurrentPose = pose; initialized = true;
        }

        public void AE_Vfx(string id) { if (id == "smith.hammer") HammerImpact?.Invoke(); }
        public void AE_Footstep() => Footstep?.Invoke();
        public void AE_ActionEnd() => ActionEnd?.Invoke();
    }
}
