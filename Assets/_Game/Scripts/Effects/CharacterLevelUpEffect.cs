using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class CharacterLevelUpEffect : MonoBehaviour
    {
        public LineRenderer outerRing, innerRing;
        public SpriteRenderer[] sparks;
        public SpriteRenderer flash;
        public TextMeshPro levelText;
        public const float Lifetime = 1.8f;
        float age;
        SpriteRenderer subject;
        Transform feet;
        public bool IsPlaying { get; private set; }

        public void PlayOn(Transform anchor, SpriteRenderer visual, int level, int gainedPoints)
        {
            PlayAt(anchor.position, visual.sortingLayerID, visual.sortingOrder);
            subject = visual;
            feet = anchor;
            levelText.text = $"LÊN CẤP {level}\n<size=66%>+{gainedPoints} điểm chỉ số</size>";
            levelText.gameObject.SetActive(true);
            Advance(0);
        }

        public void PlayAt(Vector3 feet, int sortingLayerId = 0, int order = 0)
        {
            Stop();
            transform.position = feet;
            gameObject.SetActive(true);
            outerRing.sortingLayerID = innerRing.sortingLayerID = sortingLayerId;
            outerRing.sortingOrder = order;
            innerRing.sortingOrder = order + 1;
            foreach (var spark in sparks) { spark.sortingLayerID = sortingLayerId; spark.sortingOrder = order + 2; }
            age = 0;
            IsPlaying = true;
            Advance(0);
        }

        void LateUpdate() => Advance(Time.unscaledDeltaTime);

        public void Advance(float delta)
        {
            if (!IsPlaying || delta < 0 || float.IsNaN(delta) || float.IsInfinity(delta)) return;
            age += delta;
            if (age >= Lifetime) { Stop(); return; }
            bool reduced = MineDemo.UI.PanelMotion.ReduceMotion;
            if (subject && feet)
            {
                transform.position = feet.position;
                UpdatePlayerFlash(reduced);
                int order = subject.sortingOrder;
                outerRing.sortingOrder = order - 1;
                innerRing.sortingOrder = order;
                foreach (var spark in sparks) spark.sortingOrder = order + 2;
            }
            float grow = reduced ? .8f : 1 - Mathf.Pow(1 - Mathf.Clamp01(age / .48f), 3);
            float fade = Mathf.Clamp01(age / .045f) * (1 - Mathf.Clamp01((age - .25f) / .82f));
            DrawRing(outerRing, Mathf.Lerp(.16f, 1.16f, grow), new Color(1, .73f, .32f, fade * .96f));
            DrawRing(innerRing, Mathf.Lerp(.1f, .82f, grow), new Color(1f, .93f, .62f, fade * .9f));
            for (int i = 0; i < sparks.Length; i++)
            {
                float t = Mathf.Clamp01((age - i * .025f) / 1.05f);
                float arc = i * 2.399963f;
                var spark = sparks[i];
                spark.enabled = !reduced && age >= i * .025f && t < 1;
                if (!spark.enabled) continue;
                float radius = .21f + 1.05f * (1 - Mathf.Pow(1 - t, 2));
                float y = .26f + Mathf.Sin(arc) * radius * .32f + t * (1.2f + (i % 3) * .29f);
                spark.transform.localPosition = new Vector3(Mathf.Round(Mathf.Cos(arc) * radius * 32) / 32,
                    Mathf.Round(y * 32) / 32, 0);
                float size = Mathf.Lerp(.86f, .24f, t) * (i % 3 == 0 ? 1.35f : 1);
                spark.transform.localScale = Vector3.one * size;
                spark.color = new Color(1, .86f, .48f, Mathf.Sin(t * Mathf.PI));
            }
        }

        void UpdatePlayerFlash(bool reduced)
        {
            float glow = Mathf.Clamp01(age / .055f) * Mathf.Clamp01((.38f - age) / .325f);
            flash.enabled = !reduced && glow > 0 && subject.enabled && subject.sprite;
            if (flash.enabled)
            {
                flash.sprite = subject.sprite;
                flash.flipX = subject.flipX;
                flash.flipY = subject.flipY;
                flash.transform.SetPositionAndRotation(subject.transform.position, subject.transform.rotation);
                flash.transform.localScale = subject.transform.lossyScale;
                flash.sortingLayerID = subject.sortingLayerID;
                flash.sortingOrder = subject.sortingOrder + 1;
                flash.color = new Color(1, .78f, .35f, glow * .64f * subject.color.a);
            }
            var textRenderer = levelText.GetComponent<MeshRenderer>();
            textRenderer.sortingLayerID = subject.sortingLayerID;
            textRenderer.sortingOrder = subject.sortingOrder + 3;
            levelText.color = new Color(1, .91f, .64f, Mathf.Clamp01(age / .08f) *
                (1 - Mathf.Clamp01((age - 1.4f) / .4f)));
        }

        static void DrawRing(LineRenderer ring, float radius, Color color)
        {
            ring.enabled = true;
            ring.startColor = ring.endColor = color;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * .38f, 0));
            }
        }

        void OnDisable() => Stop();
        public void Stop()
        {
            IsPlaying = false;
            if (outerRing) outerRing.enabled = false;
            if (innerRing) innerRing.enabled = false;
            if (sparks != null) foreach (var spark in sparks) if (spark) spark.enabled = false;
            if (flash) flash.enabled = false;
            if (levelText) levelText.gameObject.SetActive(false);
            subject = null;
            feet = null;
        }
    }
}
