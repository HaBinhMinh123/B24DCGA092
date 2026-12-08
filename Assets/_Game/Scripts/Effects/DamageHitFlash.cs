using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class DamageHitFlash : MonoBehaviour
    {
        [Tooltip("Body renderers only. Empty uses SpriteRenderers on this GameObject, never child shadows.")]
        [SerializeField] SpriteRenderer[] targets;
        [SerializeField] Color hitColor = new Color(1f, .08f, .08f, 1f);
        [SerializeField, Range(0f, 1f)] float strength = .9f;
        [SerializeField, Min(0f)] float holdSeconds = .06f;
        [SerializeField, Min(.01f)] float fadeSeconds = .12f;
        Color[] originalColors;
        bool flashing;
        float elapsed;

        public bool IsFlashing => flashing;

        public void PlayHitFlash()
        {
            if (!isActiveAndEnabled) return;
            if (targets == null || targets.Length == 0) targets = GetComponents<SpriteRenderer>();
            if (targets.Length == 0) return;
            if (!flashing)
            {
                originalColors = new Color[targets.Length];
                for (int i = 0; i < targets.Length; i++)
                    if (targets[i]) originalColors[i] = targets[i].color;
            }
            elapsed = 0f;
            flashing = true;
            Apply(strength);
        }

        void Update() => Advance(Time.deltaTime);

        void Advance(float delta)
        {
            if (!flashing) return;
            elapsed += Mathf.Max(0f, delta);
            float fade = Mathf.Max(.01f, fadeSeconds);
            float hold = Mathf.Max(0f, holdSeconds);
            if (elapsed >= hold + fade) { StopHitFlash(); return; }
            Apply(strength * (1f - Mathf.Clamp01((elapsed - hold) / fade)));
        }

        void Apply(float amount)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i]) continue;
                Color tint = Color.Lerp(originalColors[i], hitColor, amount);
                tint.a = originalColors[i].a;
                targets[i].color = tint;
            }
        }

        public void StopHitFlash()
        {
            if (!flashing) return;
            for (int i = 0; i < targets.Length; i++)
                if (targets[i]) targets[i].color = originalColors[i];
            flashing = false;
            elapsed = 0f;
        }

        void OnDisable() => StopHitFlash();
        void OnDestroy() => StopHitFlash();
    }
}
