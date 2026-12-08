using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class GrandparentsReunionVisualDisplay : MonoBehaviour
    {
        public const float Duration = 3.6f;
        public event Action Completed;
        public bool Finished { get; private set; }
        Animator animator;

        void OnEnable() => Finished = false;

        public void Play()
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController) return;
            Finished = false;
            animator.Play("Reunion_Right", 0, 0);
        }

        public void AE_ActionEnd()
        {
            if (Finished) return;
            Finished = true;
            Completed?.Invoke();
        }
    }
}
