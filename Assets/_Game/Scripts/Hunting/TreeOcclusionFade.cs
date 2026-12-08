using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class TreeOcclusionFade : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private SpriteRenderer playerVisual;
        [SerializeField] private SpriteRenderer[] trees = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private Rect[] crowns = System.Array.Empty<Rect>();
        [SerializeField] private float[] bases = System.Array.Empty<float>();
        [SerializeField, Range(0, 1)] private float hiddenAlpha = .38f;
        [SerializeField, Min(.01f)] private float fadeSeconds = .2f;
        private float[] alpha;

        public int Count => trees.Length;
        public int Faded { get; private set; }

        public void Configure(Transform playerFeet, SpriteRenderer visual, SpriteRenderer[] renderers, Rect[] crownRects, float[] baseY)
        {
            player = playerFeet; playerVisual = visual; trees = renderers; crowns = crownRects; bases = baseY;
        }

        private void LateUpdate()
        {
            if (player == null) return;
            if (alpha == null || alpha.Length != trees.Length) { alpha = new float[trees.Length]; for (int i = 0; i < alpha.Length; i++) alpha[i] = 1; }
            var b = playerVisual != null ? playerVisual.bounds : new Bounds(player.position + Vector3.up * .7f, new Vector3(.6f, 1.4f));
            var body = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
            float feet = player.position.y, step = Time.unscaledDeltaTime / fadeSeconds;
            int faded = 0;
            for (int i = 0; i < trees.Length; i++)
            {
                bool behind = feet > bases[i] - .05f && crowns[i].Overlaps(body);
                float want = behind ? hiddenAlpha : 1;
                if (behind) faded++;
                if (Mathf.Approximately(alpha[i], want) || trees[i] == null) continue;
                alpha[i] = Mathf.MoveTowards(alpha[i], want, step);
                var c = trees[i].color; c.a = alpha[i]; trees[i].color = c;
            }
            Faded = faded;
        }
    }
}
