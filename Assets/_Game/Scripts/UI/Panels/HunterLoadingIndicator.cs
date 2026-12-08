using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class HunterLoadingIndicator : MonoBehaviour
    {
        public Image[] dots = Array.Empty<Image>();
        public RectTransform sweep;
        float elapsed;
        public const float Cycle = 1.8f;
        Vector2[] dotPositions;
        bool captured;

        void OnEnable() => Restart();

        public void Restart()
        {
            ResetView();
            elapsed = 0;
            CaptureDots();
            RefreshLayout();
            Sample(0);
        }

        void OnDisable() => ResetView();

        void CaptureDots()
        {
            if (captured) return;
            dotPositions = new Vector2[dots.Length];
            for (int i = 0; i < dots.Length; i++) if (dots[i]) dotPositions[i] = dots[i].rectTransform.anchoredPosition;
            captured = true;
        }

        public void ResetView()
        {
            if (captured) for (int i = 0; i < dots.Length; i++) if (dots[i])
            {
                dots[i].rectTransform.anchoredPosition = dotPositions[i];
                var color = dots[i].color; color.a = 1; dots[i].color = color;
            }
            if (sweep) { sweep.anchoredPosition = Vector2.zero; sweep.gameObject.SetActive(true); }
            captured = false;
        }

        void OnRectTransformDimensionsChange() => RefreshLayout();

        public void RefreshLayout()
        {
            if (!(transform.parent is RectTransform parent)) return;
            float scale = Mathf.Min(parent.rect.height / 1080, (parent.rect.width - 32) / Mathf.Max(1, ((RectTransform)transform).rect.width));
            if (scale <= 0) return;
            var rect = (RectTransform)transform;
            rect.localScale = new Vector3(scale, scale, 1);
            rect.anchoredPosition = new Vector2(-60, 44) * scale;
        }

        void Update() => Advance(Time.unscaledDeltaTime);

        public void Advance(float seconds)
        {
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            elapsed = Mathf.Repeat(elapsed + seconds, Cycle);
            Sample(elapsed);
        }

        public void Sample(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            CaptureDots();
            bool reduced = MineDemo.UI.PanelMotion.ReduceMotion;
            float phase = Mathf.Repeat(seconds, Cycle) / Cycle;
            for (int i = 0; i < dots.Length; i++)
            {
                if (!dots[i]) continue;
                float pulse = .5f + .5f * Mathf.Sin(phase * Mathf.PI * 2 - i * .8f);
                var color = dots[i].color;
                color.a = reduced ? 1 : Mathf.Lerp(.28f, 1, pulse * pulse);
                dots[i].color = color;
                dots[i].rectTransform.anchoredPosition = dotPositions[i] + (reduced ? Vector2.zero : Vector2.up * (pulse * 3));
            }
            if (sweep)
            {
                float travel = 114;
                if (sweep.parent is RectTransform track) travel = Mathf.Max(0, (track.rect.width - sweep.rect.width) * .5f);
                sweep.anchoredPosition = new Vector2(reduced ? 0 : -Mathf.Cos(phase * Mathf.PI * 2) * travel, 0);
                sweep.gameObject.SetActive(!reduced);
            }
        }
    }
}
