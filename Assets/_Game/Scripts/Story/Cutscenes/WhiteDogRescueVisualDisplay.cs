using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class WhiteDogRescueVisualDisplay : MonoBehaviour
    {
        public enum Pose { Wounded, Recover, Walk, Idle }
        public event Action Recovered;
        public event Action Footstep;
        public Pose CurrentPose { get; private set; } = Pose.Wounded;
        public bool FaceLeft { get; private set; } = true;
        public bool RecoveryFinished { get; private set; }
        Animator animator;
        bool initialized;

        void OnEnable() { initialized = false; RecoveryFinished = false; }
        void OnDisable() => initialized = false;

        public void SetPose(Pose pose, bool faceLeft = true, bool restart = false)
        {
            if ((uint)pose > (uint)Pose.Idle) return;
            if (!animator) animator = GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController) return;
            if (initialized && !restart && pose == CurrentPose && faceLeft == FaceLeft) return;
            int hash = Animator.StringToHash(pose + (faceLeft ? "_Left" : "_Right"));
            if (!animator.HasState(0, hash)) return;
            float phase = initialized && !restart && pose == CurrentPose
                ? (pose == Pose.Recover ? Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime)
                    : Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1)) : 0;
            animator.Play(hash, 0, phase);
            if (pose == Pose.Recover && (!initialized || restart || CurrentPose != Pose.Recover)) RecoveryFinished = false;
            CurrentPose = pose; FaceLeft = faceLeft; initialized = true;
        }

        public void AE_ActionEnd()
        {
            if (CurrentPose != Pose.Recover || RecoveryFinished) return;
            RecoveryFinished = true; Recovered?.Invoke();
        }
        public void AE_Footstep() => Footstep?.Invoke();
    }
}
