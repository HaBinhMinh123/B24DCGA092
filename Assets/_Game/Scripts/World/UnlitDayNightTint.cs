using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class UnlitDayNightTint : MonoBehaviour
    {
        static readonly int Shade = Shader.PropertyToID("_Shade"), Tip = Shader.PropertyToID("_Tip");
        [Range(0, 1)] public float darkest = .22f;
        [Tooltip("Scene light (ambient + sun) at which the patches show their own colours.")]
        [Min(.1f)] public float fullLight = 1f;

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private HubTimeOfDay clock;
        private float applied = -1, nextCheck;

        public float Factor { get; private set; } = 1;

        private void OnEnable() { renderers = GetComponentsInChildren<Renderer>(true); block ??= new MaterialPropertyBlock(); applied = -1; nextCheck = 0; }

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .25f;
            Apply();
        }

        public void Apply()
        {
            renderers ??= GetComponentsInChildren<Renderer>(true); block ??= new MaterialPropertyBlock();
            if (clock == null) clock = FindAnyObjectByType<HubTimeOfDay>();
            Factor = clock != null ? Mathf.Clamp(clock.TotalEnvironmentIntensity / fullLight, darkest, 1) : 1;
            if (Mathf.Abs(Factor - applied) < .01f) return;
            applied = Factor;
            foreach (var r in renderers)
            {
                if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(Shade)) continue;
                var m = r.sharedMaterial;
                r.GetPropertyBlock(block);
                block.SetColor(Shade, m.GetColor(Shade) * Factor);
                block.SetColor(Tip, m.GetColor(Tip) * Factor);
                r.SetPropertyBlock(block);
            }
        }
    }
}
