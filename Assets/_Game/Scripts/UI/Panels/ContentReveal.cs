using System;
using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class ContentReveal : MonoBehaviour
    {
        [Serializable]
        public sealed class Part
        {
            public RectTransform target;
            public CanvasGroup opacity;
            public float delay, rise = 4;
            public bool replayOnChange;
            [NonSerialized] internal Vector2 rest;
        }
        public Part[] parts = Array.Empty<Part>();
        public TMP_Text observedTitle, observedBody;
        public float duration = .22f;
        string lastTitle, lastBody;
        float elapsed;
        bool captured, pending, all;

        void OnEnable() { pending = true; }
        void LateUpdate() => Advance(Time.unscaledDeltaTime);
        void OnDisable() => ResetView();

        public void Replay(bool entireWindow = true)
        {
            if (!captured)
            {
                foreach (var part in parts) if (part.target) part.rest = part.target.anchoredPosition;
                captured = true;
            }
            pending = false;
            elapsed = 0;
            all = entireWindow;
            lastTitle = observedTitle ? observedTitle.text : null;
            lastBody = observedBody ? observedBody.text : null;
            Sample();
        }

        public void Advance(float seconds)
        {
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            if (pending || !captured) Replay();
            else if ((observedTitle && observedTitle.text != lastTitle) || (observedBody && observedBody.text != lastBody)) Replay(false);
            elapsed = Mathf.Min(2, elapsed + seconds);
            Sample();
        }

        void Sample()
        {
            bool reduced = MineDemo.UI.PanelMotion.ReduceMotion;
            foreach (var part in parts)
            {
                if (!part.target || !part.opacity) continue;
                float p = !all && !part.replayOnChange ? 1 : Mathf.Clamp01((elapsed - (reduced ? 0 : part.delay)) / (reduced ? .08f : Mathf.Max(.01f, duration)));
                float eased = 1 - Mathf.Pow(1 - p, 3);
                part.opacity.alpha = eased;
                part.target.anchoredPosition = part.rest + (reduced ? Vector2.zero : Vector2.down * Mathf.Round(part.rise * (1 - eased)));
            }
        }

        public void ResetView()
        {
            if (captured) foreach (var part in parts)
            {
                if (part.target) part.target.anchoredPosition = part.rest;
                if (part.opacity) part.opacity.alpha = 1;
            }
            captured = false;
            pending = false;
        }
    }
}
