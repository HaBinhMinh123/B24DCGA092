using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class FieldReportReveal : MonoBehaviour
    {
        [Serializable]
        public struct Section
        {
            public CanvasGroup group;
            public float delay;
            public float rise;
        }

        public Section[] sections = Array.Empty<Section>();
        public RectTransform[] chartBars = Array.Empty<RectTransform>();

        const float SectionDuration = .18f;
        const float ChartDelay = .30f;
        const float ChartDuration = .25f;
        const float DayInterval = .027f;

        Vector2[] restPositions;
        Vector3[] barScales;
        float elapsed;
        float duration;
        bool playing;

        public void Play()
        {
            Restore();
            var panel = GetComponent<WindowMotion>();
            if (panel) panel.Show();
            if (MineDemo.UI.PanelMotion.ReduceMotion) return;

            restPositions ??= new Vector2[sections.Length];
            barScales ??= new Vector3[chartBars.Length];
            duration = 0;
            for (int i = 0; i < sections.Length; i++)
            {
                restPositions[i] = ((RectTransform)sections[i].group.transform).anchoredPosition;
                duration = Mathf.Max(duration, sections[i].delay + SectionDuration);
            }
            for (int i = 0; i < chartBars.Length; i++)
                barScales[i] = chartBars[i].localScale;
            if (chartBars.Length > 0)
                duration = Mathf.Max(duration, ChartDelay + ChartDuration + DayInterval * ((chartBars.Length - 1) / 2));

            elapsed = 0;
            playing = true;
            Sample();
        }

        void LateUpdate() => Advance(Time.unscaledDeltaTime);
        void OnDisable() => Restore();

        public void Advance(float delta)
        {
            if (!playing) return;
            if (MineDemo.UI.PanelMotion.ReduceMotion)
            {
                Restore();
                return;
            }

            elapsed += delta;
            if (elapsed >= duration) Restore();
            else Sample();
        }

        void Sample()
        {
            for (int i = 0; i < sections.Length; i++)
            {
                var section = sections[i];
                float progress = EaseOut((elapsed - section.delay) / SectionDuration);
                section.group.alpha = progress;
                var rect = (RectTransform)section.group.transform;
                rect.anchoredPosition = restPositions[i] + Vector2.down * Mathf.Round(section.rise * (1 - progress));
            }
            for (int i = 0; i < chartBars.Length; i++)
            {
                float progress = EaseOut((elapsed - ChartDelay - (i / 2) * DayInterval) / ChartDuration);
                var scale = barScales[i];
                scale.y *= progress;
                chartBars[i].localScale = scale;
            }
        }

        void Restore()
        {
            if (!playing) return;
            playing = false;
            for (int i = 0; i < sections.Length; i++)
            {
                var group = sections[i].group;
                group.alpha = 1;
                ((RectTransform)group.transform).anchoredPosition = restPositions[i];
            }
            for (int i = 0; i < chartBars.Length; i++)
                chartBars[i].localScale = barScales[i];
        }

        static float EaseOut(float progress)
        {
            float remaining = 1 - Mathf.Clamp01(progress);
            return 1 - remaining * remaining * remaining;
        }
    }
}
