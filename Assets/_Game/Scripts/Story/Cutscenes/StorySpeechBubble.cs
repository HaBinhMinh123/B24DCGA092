using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public sealed class StorySpeechBubble : MaskableGraphic
    {
        [Range(.1f, .9f)] public float tailPosition = .5f;
        public Color fill = new Color32(244, 226, 188, 255);
        public Color border = new Color32(91, 62, 37, 255);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float tail = Mathf.Lerp(rect.xMin, rect.xMax, tailPosition);
            Bevel(vh, rect, 9, border);
            Polygon(vh, border, new[] { new Vector2(tail - 13, rect.yMin + 1), new Vector2(tail + 13, rect.yMin + 1), new Vector2(tail, rect.yMin - 18) });
            Rect inner = new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6);
            Bevel(vh, inner, 7, fill);
            Polygon(vh, fill, new[] { new Vector2(tail - 9, inner.yMin + 1), new Vector2(tail + 9, inner.yMin + 1), new Vector2(tail, rect.yMin - 13) });
        }

        static void Bevel(VertexHelper vh, Rect r, float c, Color tint)
        {
            Polygon(vh, tint, new[] { new Vector2(r.xMin + c, r.yMax), new Vector2(r.xMax - c, r.yMax),
                new Vector2(r.xMax, r.yMax - c), new Vector2(r.xMax, r.yMin + c),
                new Vector2(r.xMax - c, r.yMin), new Vector2(r.xMin + c, r.yMin),
                new Vector2(r.xMin, r.yMin + c), new Vector2(r.xMin, r.yMax - c) });
        }

        static void Polygon(VertexHelper vh, Color tint, Vector2[] points)
        {
            int start = vh.currentVertCount;
            Vector2 center = Vector2.zero;
            foreach (var p in points) center += p;
            center /= points.Length;
            vh.AddVert(center, tint, Vector2.zero);
            foreach (var p in points) vh.AddVert(p, tint, Vector2.zero);
            for (int i = 0; i < points.Length; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
        }
    }
}
