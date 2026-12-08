using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class CreatureHealthBar : MonoBehaviour
    {
        public const float HideAfter = 5f;
        [SerializeField] private float width = .9f, height = .1f, gap = .15f;
        private HuntableAnimal animal;
        private SpriteRenderer visual;
        private Transform bar;
        private SpriteRenderer frame, back, trail, fill;
        private float lastHit = -100, trailValue = 1;
        private static Sprite pixel;
        private TMPro.TextMeshPro requirement;

        public bool Shown => bar != null && bar.gameObject.activeSelf && fill.color.a > .05f;
        public float Fill01 => animal != null ? Mathf.Clamp01(animal.Health / Mathf.Max(1, animal.MaxHealth)) : 0;

        public static CreatureHealthBar For(HuntableAnimal animal)
        {
            if (animal == null) return null;
            if (!animal.TryGetComponent(out CreatureHealthBar bar)) bar = animal.gameObject.AddComponent<CreatureHealthBar>();
            return bar;
        }

        public void Hit() { lastHit = Time.time; if (bar == null) Build(); }

        private void Awake() => animal = GetComponent<HuntableAnimal>();

        private void Build()
        {
            if (pixel == null)
            {
                var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point }; tex.SetPixel(0, 0, Color.white); tex.Apply();
                pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            }
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
                if (r.sprite != null && (visual == null || r.bounds.size.y > visual.bounds.size.y)) visual = r;
            bar = new GameObject("Health Bar").transform; bar.SetParent(transform, false);
            SpriteRenderer Part(string name, Vector2 size)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>(); r.sprite = pixel;
                r.transform.SetParent(bar, false); r.transform.localScale = new Vector3(size.x, size.y, 1); return r;
            }
            frame = Part("Frame", new Vector2(width + .05f, height + .05f));
            back = Part("Back", new Vector2(width, height));
            trail = Part("Loss", new Vector2(width, height));
            fill = Part("Fill", new Vector2(width, height));
            if (animal != null && animal.RecommendedTier > 1)
            {
                requirement = new GameObject("Hunting requirements").AddComponent<TMPro.TextMeshPro>();
                requirement.transform.SetParent(bar, false); requirement.transform.localPosition = Vector3.up * .35f;
                requirement.rectTransform.sizeDelta = new Vector2(7, 1);
                requirement.fontSize = 2.5f; requirement.alignment = TMPro.TextAlignmentOptions.Center;
                requirement.color = new Color(1, .8f, .3f); requirement.GetComponent<MeshRenderer>().sortingOrder = 32000;
            }
        }

        private void LateUpdate()
        {
            if (bar == null) return;
            if (animal == null || animal.IsDead) { bar.gameObject.SetActive(false); return; }
            float since = Time.time - lastHit;
            float alpha = since < HideAfter ? 1 : Mathf.Clamp01(1 - (since - HideAfter) / .4f);
            bar.gameObject.SetActive(alpha > 0);
            if (alpha <= 0) return;
            if (requirement != null) requirement.text = animal.CombatRequirementHint;
            float head = HeadTop() - transform.position.y;
            headOffset = float.IsNaN(headOffset) ? head : Mathf.Lerp(headOffset, head, 1 - Mathf.Exp(-10 * Time.deltaTime));
            bar.position = new Vector3(transform.position.x, transform.position.y + headOffset + gap, transform.position.z);
            var s = transform.lossyScale; bar.localScale = new Vector3(1 / Mathf.Max(.01f, Mathf.Abs(s.x)) * Mathf.Sign(s.x), 1 / Mathf.Max(.01f, Mathf.Abs(s.y)), 1);
            float p = Fill01;
            trailValue = Mathf.MoveTowards(trailValue, p, Time.deltaTime * .6f);
            Place(fill, p); Place(trail, Mathf.Max(p, trailValue));
            Color hp = p > .5f ? new Color(.47f, .78f, .36f) : p > .25f ? new Color(.92f, .7f, .28f) : new Color(.86f, .3f, .24f);
            fill.color = WithAlpha(hp, alpha); trail.color = WithAlpha(new Color(.96f, .9f, .75f), alpha * .85f);
            frame.color = WithAlpha(new Color(.1f, .08f, .06f), alpha * .95f); back.color = WithAlpha(new Color(.28f, .2f, .15f), alpha * .95f);
            int order = (visual != null ? visual.sortingOrder : 0) + 30;
            foreach (var (r, k) in new[] { (frame, 0), (back, 1), (trail, 2), (fill, 3) })
            {
                if (visual != null) r.sortingLayerID = visual.sortingLayerID;
                r.sortingOrder = order + k;
            }
        }

        public float HeadTop()
        {
            if (visual == null || visual.sprite == null) return visual != null ? visual.bounds.max.y : transform.position.y + 1;
            float local = OpaqueTop(visual.sprite);
            if (float.IsNaN(local)) return visual.bounds.max.y;
            return visual.transform.TransformPoint(new Vector3(0, visual.flipY ? -local : local, 0)).y;
        }

        private float headOffset = float.NaN;
        private static readonly System.Collections.Generic.Dictionary<Sprite, float> tops = new();
        private static readonly System.Collections.Generic.Dictionary<Texture2D, byte[]> alphas = new();

        private static float OpaqueTop(Sprite sprite)
        {
            if (tops.TryGetValue(sprite, out float top)) return top;
            top = float.NaN;
            try
            {
                var tex = sprite.texture; var a = Alpha(tex);
                if (a != null)
                {
                    Rect r = sprite.textureRect;
                    int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
                    for (int y = h - 1; y >= 0 && float.IsNaN(top); y--)
                        for (int x = 0; x < w; x++)
                            if (a[(y0 + y) * tex.width + x0 + x] > 40) { top = (sprite.textureRectOffset.y + y + 1 - sprite.pivot.y) / sprite.pixelsPerUnit; break; }
                }
            }
            catch (System.Exception) { top = float.NaN; }
            tops[sprite] = top;
            return top;
        }

        private static byte[] Alpha(Texture2D tex)
        {
            if (tex == null) return null;
            if (alphas.TryGetValue(tex, out var a)) return a;
            Color32[] px = null;
            if (tex.isReadable) px = tex.GetPixels32();
            else if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
                var was = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0, false);
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                px = copy.GetPixels32();
                Destroy(copy);
            }
            if (px != null) { a = new byte[px.Length]; for (int i = 0; i < px.Length; i++) a[i] = px[i].a; }
            alphas[tex] = a;
            return a;
        }

        private void Place(SpriteRenderer part, float value)
        {
            part.transform.localScale = new Vector3(width * value, height, 1);
            part.transform.localPosition = new Vector3(-width * (1 - value) * .5f, 0, 0);
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
