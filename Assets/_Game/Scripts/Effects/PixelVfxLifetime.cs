using UnityEngine;

namespace MineDemo.VFX
{
    [RequireComponent(typeof(Animator))]
    public sealed class PixelVfxLifetime : MonoBehaviour
    {
        [SerializeField] string initialState = "Play";
        [SerializeField, Min(.01f)] float duration = .5f;
        Animator animator;
        float elapsed;
        float activeDuration;

        void OnEnable() => Play(initialState, duration);

        public void Play(string state, float seconds)
        {
            if (!animator) animator = GetComponent<Animator>();
            elapsed = 0;
            activeDuration = Mathf.Max(.01f, seconds);
            if (animator.runtimeAnimatorController)
            {
                animator.Play(state, 0, 0);
                animator.Update(0);
            }
        }

        void Update() => Advance(Time.deltaTime);

        public void Advance(float seconds)
        {
            elapsed += Mathf.Max(0, seconds);
            if (elapsed >= activeDuration) gameObject.SetActive(false);
        }
    }
}

