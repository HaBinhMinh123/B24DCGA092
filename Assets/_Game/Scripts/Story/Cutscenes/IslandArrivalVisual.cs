using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class IslandArrivalVisual : MonoBehaviour
    {
        public Transform ship;
        public Transform island;
        public Transform traveler;
        public Transform wake;
        public SpriteRenderer[] islandSprites;
        [Tooltip("Optional visual preview. Gameplay should disable this and call Sample explicitly.")]
        public bool autoplay = true;
        [Range(0, 24)] public float previewSeconds;
        float elapsed;

        void OnEnable() { elapsed = 0; Sample(previewSeconds); }
        void Update()
        {
            if (!autoplay) return;
            elapsed = Mathf.Min(24, elapsed + Time.deltaTime);
            Sample(elapsed);
        }

        public void Sample(float seconds)
        {
            if (!ship || !island || !traveler || !wake) return;
            float t = Mathf.Clamp(seconds, 0, 24);
            float reveal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 8, t));
            float approach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8, 17, t));
            island.localPosition = Vector3.Lerp(new Vector3(8, 6, 0), new Vector3(5, 1, 0), approach);
            island.localScale = Vector3.one * Mathf.Lerp(.18f, 1, approach);
            foreach (var sr in islandSprites)
                if (sr) sr.color = new Color(Mathf.Lerp(.55f, 1, approach), Mathf.Lerp(.75f, 1, approach), 1, reveal);
            ship.localPosition = Vector3.Lerp(new Vector3(-7, -3, 0), new Vector3(-3, -1, 0), Mathf.SmoothStep(0, 1, t / 17));
            ship.localPosition += new Vector3(0, Mathf.Sin(t * 2) * .055f, 0);
            ship.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.5f) * .7f);
            wake.gameObject.SetActive(t < 17);
            wake.localPosition = ship.localPosition + new Vector3(0, -4, 0);
            wake.localScale = new Vector3(1 + .08f * Mathf.Sin(t * 4), 1, 1);
            traveler.gameObject.SetActive(t >= 18);
            traveler.localPosition = Vector3.Lerp(new Vector3(-1.5f, -.5f, 0), new Vector3(3, -.5f, 0), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(18, 22, t)));
        }
    }
}
