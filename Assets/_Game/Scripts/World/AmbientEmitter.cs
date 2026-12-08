using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class AmbientEmitter : MonoBehaviour
    {
        public enum Hours { Always, Night, Day }
        public Hours hours = Hours.Always;
        [Min(1)] public float cullDistance = 22;

        private ParticleSystem[] systems;
        private HubTimeOfDay clock;
        private Camera cam;
        private float nextCheck;
        public bool Running { get; private set; }

        [Header("Codex defaults read faint in the game view: bigger, more opaque, a little denser")]
        [Min(.1f)] public float sizeBoost = 1.6f;
        [Min(.1f)] public float alphaBoost = 1.8f;
        [Min(.1f)] public float rateBoost = 1.4f;

        private void Awake()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            foreach (var s in systems)
            {
                var main = s.main; main.playOnAwake = false;
                main.startSizeMultiplier *= sizeBoost;
                main.startColor = Boost(main.startColor, alphaBoost);
                var emission = s.emission; emission.rateOverTimeMultiplier *= rateBoost;
                main.maxParticles = Mathf.CeilToInt(main.maxParticles * rateBoost);
                s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        static ParticleSystem.MinMaxGradient Boost(ParticleSystem.MinMaxGradient g, float k)
        {
            Color Up(Color c) { c.a = Mathf.Min(1, c.a * k); return c; }
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color: g.color = Up(g.color); break;
                case ParticleSystemGradientMode.TwoColors: g.colorMin = Up(g.colorMin); g.colorMax = Up(g.colorMax); break;
            }
            return g;
        }

        private void OnEnable() { Running = false; nextCheck = 0; }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .5f + Random.value * .2f;
            if (cam == null) cam = Camera.main;
            if (clock == null) clock = FindAnyObjectByType<HubTimeOfDay>();
            bool near = cam == null || ((Vector2)(cam.transform.position - transform.position)).sqrMagnitude < cullDistance * cullDistance;
            float hour = clock != null ? clock.Hour : 12;
            bool night = hour >= 19 || hour < 5.5f;
            bool want = near && (hours == Hours.Always || (hours == Hours.Night) == night);
            if (want == Running) return;
            Running = want;
            foreach (var s in systems)
                if (want) s.Play(true); else s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
