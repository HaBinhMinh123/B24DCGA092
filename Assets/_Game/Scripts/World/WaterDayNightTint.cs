using UnityEngine;

namespace MineDemo.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WaterDayNightTint : MonoBehaviour
    {
        [SerializeField] private HubTimeOfDay timeOfDay;
        [SerializeField] private Color nightTint = new Color(.28f, .34f, .52f, 1);
        [SerializeField] private Vector2 ambientRange = new Vector2(.2f, .85f);
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private Renderer[] renderers;
        private MaterialPropertyBlock block;

        private void OnEnable() { renderers = GetComponentsInChildren<MeshRenderer>(true); block ??= new MaterialPropertyBlock(); }

        private void LateUpdate()
        {
            if (timeOfDay == null || renderers == null) return;
            float t = Mathf.InverseLerp(ambientRange.x, ambientRange.y, timeOfDay.AmbientIntensity);
            var tint = Color.Lerp(nightTint, Color.white, t);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(Tint, tint);
                r.SetPropertyBlock(block);
            }
        }
    }
}
