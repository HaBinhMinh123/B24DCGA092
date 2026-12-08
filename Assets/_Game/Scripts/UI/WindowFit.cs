using UnityEngine;

namespace MineDemo.UI
{
    public static class WindowFit
    {
        public static float Fit(RectTransform window, float margin = 24f)
        {
            var canvas = window.GetComponentInParent<Canvas>();
            var area = canvas != null ? ((RectTransform)canvas.rootCanvas.transform).rect.size : new Vector2(1280, 720);
            var size = window.rect.size;
            if (size.x < 1 || size.y < 1 || area.x < 1 || area.y < 1) return float.MaxValue;
            float parents = canvas != null && window.parent != null ? window.parent.lossyScale.x / Mathf.Max(1e-5f, canvas.rootCanvas.transform.lossyScale.x) : 1;
            return Mathf.Min((area.x - margin * 2) / size.x, (area.y - margin * 2) / size.y) / Mathf.Max(1e-5f, parents);
        }

        public static void GrowVisible(RectTransform window, float factor, float margin = 24f)
        {
            if (window == null) return;
            var canvas = window.GetComponentInParent<Canvas>();
            if (canvas == null) { Grow(window, factor, margin); return; }
            Canvas.ForceUpdateCanvases();
            var root = (RectTransform)canvas.rootCanvas.transform;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            var corners = new Vector3[4];
            foreach (var g in window.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                if (!g.gameObject.activeInHierarchy && g.transform != window) continue;
                g.rectTransform.GetWorldCorners(corners);
                foreach (var c in corners) { Vector2 p = root.InverseTransformPoint(c); min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            }
            var shown = max - min; var area = root.rect.size;
            if (shown.x < 1 || shown.y < 1) { Grow(window, factor, margin); return; }
            float fit = Mathf.Min((area.x - margin * 2) / shown.x, (area.y - margin * 2) / shown.y);
            float now = window.localScale.x;
            window.localScale = Vector3.one * Mathf.Max(now, now * Mathf.Min(factor, fit));
        }

        public static void Grow(RectTransform window, float factor, float margin = 24f)
        {
            if (window == null) return;
            float now = window.localScale.x;
            window.localScale = Vector3.one * Mathf.Max(now, Mathf.Min(now * factor, Fit(window, margin)));
        }
    }
}
